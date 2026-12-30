namespace FellowshipSim.Core.Engine;

public sealed class HastedTimer
{
    private readonly SimulationContext _ctx;
    private readonly Hero _hero;
    private readonly Action<SimulationContext> _onFire;
    private readonly string _label;
    private double _baseSeconds;
    private readonly bool _period;
    private double _remainingBase;
    private double _haste;
    private double _heroHaste;
    private readonly TickHaste _tickHaste;
    private readonly RerateDelay _delay;
    private SimTime _lastUpdate;
    private ScheduledEvent? _event;
    private ScheduledEvent? _repeatEvent;
    private SimTime? _movedTo;
    private SimTime? _movedRepeatTo;
    private Action<SimulationContext>? _afterTick;
    private bool _updating;
    private bool _executing;
    private bool _rearmedInTick;
    private readonly Action<SimulationContext> _due;
    private readonly Action<SimulationContext>? _repeat;

    private HastedTimer(SimulationContext ctx, Hero hero, double baseSeconds, Action<SimulationContext> onFire, string label, bool period,
        TickHaste tickHaste)
    {
        _ctx = ctx;
        _hero = hero;
        _onFire = onFire;
        _label = label;
        _baseSeconds = baseSeconds;
        _period = period;
        _remainingBase = baseSeconds;
        _lastUpdate = ctx.EffectStart;
        _tickHaste = tickHaste;
        _delay = new RerateDelay(ctx, tickHaste);
        _heroHaste = hero.GetHaste(ctx.CurrentTime);
        _haste = RateOf(_heroHaste);
        if (period)
        {
            _due = c =>
            {
                if (!IsActive) return;
                _event = null;
                _movedTo = null;
                Execute(c, regular: true);
            };
            _repeat = c =>
            {
                _repeatEvent = null;
                _movedRepeatTo = null;
                if (!IsActive) return;
                Execute(c, regular: false);
            };
        }
        else
        {
            _due = c =>
            {
                if (!IsActive) return;
                Finish();
                _onFire(c);
            };
        }
    }

    public bool IsActive { get; private set; } = true;

    public SimTime LastTick { get; private set; } = SimTime.FromSeconds(-1.0);

    public int DamageLogId { get; private init; }

    public SimTime DueTime => RepeatPending ? _repeatEvent!.Value.Time : _event?.Time ?? _ctx.CurrentTime;

    public bool RepeatPending => _repeatEvent is { IsPending: true };

    public double ElapsedBaseSeconds =>
        _baseSeconds - (_remainingBase - (_ctx.CurrentTime - _lastUpdate).TotalSeconds * (1.0 + _haste));

    public static HastedTimer Start(SimulationContext ctx, Hero hero, double baseSeconds, Action<SimulationContext> onFire, string label,
        TickHaste tickHaste = TickHaste.Rate)
    {
        var timer = new HastedTimer(ctx, hero, baseSeconds, onFire, label, period: false, tickHaste);
        hero.Auras.AddTimer(timer);
        timer.Reschedule();
        return timer;
    }

    public static HastedTimer StartPeriod(SimulationContext ctx, Hero hero, double basePeriodSeconds, Action<SimulationContext> onTick, string label,
        int damageLogId, TickHaste tickHaste, Action<SimulationContext>? afterTick = null)
    {
        var timer = new HastedTimer(ctx, hero, basePeriodSeconds, onTick, label, period: true, tickHaste) { DamageLogId = damageLogId };
        timer._afterTick = afterTick;
        hero.Auras.AddTimer(timer);
        timer.Reschedule();
        return timer;
    }

    public void MoveNextTick(SimTime at)
    {
        if (!_period || !IsActive) return;
        if (RepeatPending)
        {
            _movedRepeatTo = at;
            _repeatEvent!.Value.Cancel();
            _repeatEvent = _ctx.ScheduleAt(at, _repeat!, _label);
            return;
        }
        _movedTo = at;
        Reschedule();
    }

    public void Cancel()
    {
        if (!IsActive) return;
        Finish();
    }

    public void ChangeBaseSeconds(double baseSeconds, bool delayed = false)
    {
        if (!IsActive) return;
        var now = _ctx.CurrentTime;
        _remainingBase -= (now - _lastUpdate).TotalSeconds * (1.0 + _haste);
        _lastUpdate = now;
        if (delayed && !_executing) _remainingBase += _delay.SecondsAt(_ctx) * (1.0 + _haste);
        _remainingBase *= baseSeconds / _baseSeconds;
        _baseSeconds = baseSeconds;
        Reschedule();
    }

    public void RunInLastTick(Action action)
    {
        if (!_period || !IsActive || _executing)
        {
            action();
            return;
        }
        var outer = _ctx.ExecutingTick;
        var outerTimers = _ctx.InFrameTimers;
        _ctx.ExecutingTick = this;
        _ctx.InFrameTimers = true;
        _executing = true;
        _rearmedInTick = false;
        try { action(); }
        finally
        {
            _executing = false;
            _ctx.ExecutingTick = outer;
            _ctx.InFrameTimers = outerTimers;
        }
        if (IsActive && _rearmedInTick) Rearm(LastTick, keepMove: true);
    }

    internal void Update()
    {
        if (!IsActive || _updating) return;
        _updating = true;
        try
        {
            var now = _ctx.CurrentTime;
            var heroHaste = _hero.GetHaste(now);
            var changed = _tickHaste != TickHaste.None && Math.Abs(heroHaste - _heroHaste) >= Tolerance.Change;
            _heroHaste = heroHaste;
            if (_executing)
            {
                if (changed) _rearmedInTick = true;
                _haste = RateOf(heroHaste);
                return;
            }
            _remainingBase -= (now - _lastUpdate).TotalSeconds * (1.0 + _haste);
            _lastUpdate = now;
            if (!changed && _event is { IsPending: true }) return;
            if (changed) _remainingBase += _delay.SecondsAt(_ctx) * (1.0 + _haste);
            _haste = RateOf(heroHaste);
            Reschedule();
        }
        finally { _updating = false; }
    }

    private void Execute(SimulationContext ctx, bool regular)
    {
        var now = ctx.CurrentTime;
        LastTick = now;
        var outer = ctx.ExecutingTick;
        var outerTimers = ctx.InFrameTimers;
        ctx.ExecutingTick = this;
        ctx.InFrameTimers = true;
        _executing = true;
        _rearmedInTick = false;
        try { _onFire(ctx); }
        finally
        {
            _executing = false;
            ctx.ExecutingTick = outer;
            ctx.InFrameTimers = outerTimers;
        }
        if (!IsActive) return;
        if (_rearmedInTick) Rearm(now, keepMove: false);
        else if (regular)
        {
            _remainingBase = _baseSeconds;
            _lastUpdate = now;
            Reschedule();
        }
        if (IsActive) _afterTick?.Invoke(ctx);
    }

    private void Rearm(SimTime tick, bool keepMove)
    {
        var moved = keepMove ? _movedRepeatTo ?? _movedTo : null;
        _movedTo = null;
        _movedRepeatTo = moved;
        _heroHaste = _hero.GetHaste(_ctx.CurrentTime);
        _haste = RateOf(_heroHaste);
        _remainingBase = _baseSeconds;
        _lastUpdate = tick;
        Reschedule();
        _repeatEvent?.Cancel();
        _repeatEvent = _ctx.ScheduleAt(moved ?? tick + SimTime.FromSeconds(PeriodicEffect.ServerFrameSeconds), _repeat!, _label);
    }

    private double RateOf(double haste) => _tickHaste.HasFlag(TickHaste.Rate) ? haste : 0.0;

    private void Reschedule()
    {
        _event?.Cancel();
        var due = _movedTo ?? _lastUpdate + SimTime.FromSeconds(Math.Max(0.0, _remainingBase) / (1.0 + _haste));
        _event = _ctx.ScheduleAt(due, _due, _label);
    }

    private void Finish()
    {
        IsActive = false;
        _event?.Cancel();
        _repeatEvent?.Cancel();
        _hero.Auras.RemoveTimer(this);
    }
}
