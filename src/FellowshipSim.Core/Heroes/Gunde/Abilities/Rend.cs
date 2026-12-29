namespace FellowshipSim.Core.Heroes.Gunde.Abilities;

public sealed partial class Rend : GundeAbility
{
    public const int DebuffEffectId = 3231;

    public static readonly AuraDef Debuff = AuraDef.Effect(AbilityName, DebuffEffectId, maxStacks: 9999) with { Duration = SimTime.Infinite };

    private static readonly ulong HasteStats = AuraDef.MaskOf(StatType.Haste);

    private readonly Dictionary<EnemyTarget, Bleed> _bleeds = new();
    private SimulationContext? _fight;
    private SimTime _delayedAt;

    public Rend(Gunde owner) : base(owner, AbilityId, AbilityName)
    {
        owner.Auras.OnGained += (aura, before, now) =>
        {
            if (aura.Stacks > before && aura.Def.Changes(HasteStats)) DelayTicks(now);
        };
    }

    public double TickRate { get; set; } = 1.0;

    private double TickSeconds => Tuned.AbilityPeriod;

    private int TicksPerApplication => (int)Math.Floor((Tuned.AbilityDuration + Tolerance.Rounding) / Tuned.AbilityPeriod);

    private int Ticks => (int)Math.Round(TicksPerApplication * TickRate);

    private double TickPeriodSeconds => TickSeconds / TickRate;

    public event Action<SimulationContext, EnemyTarget, int>? Ticked;

    public void Apply(SimulationContext ctx, EnemyTarget target, double damage)
    {
        if (damage <= 0.0 || target == null || target.IsSleeping) return;
        var ticks = Ticks;
        if (ticks <= 0) return;
        NewFight(ctx);
        if (!_bleeds.TryGetValue(target, out var bleed))
        {
            bleed = new Bleed();
            _bleeds[target] = bleed;
        }
        bleed.Applications.Add(new Application(damage / TicksPerApplication, ticks));
        if (bleed.NextTick == null) bleed.NextTick = ctx.Schedule(SimTime.FromSeconds(TickPeriodSeconds), c => Tick(c, target), AbilityName);
        UpdateDebuff(target, ctx.CurrentTime);
    }

    public double Remaining(EnemyTarget target)
    {
        if (!_bleeds.TryGetValue(target, out var bleed)) return 0.0;
        var left = 0.0;
        foreach (var application in bleed.Applications) left += application.PerTick * application.TicksLeft;
        return left;
    }

    public double RawTotal(EnemyTarget target) => Remaining(target) / TickRate;

    public bool IsOn(EnemyTarget target) => _bleeds.ContainsKey(target);

    private void DelayTicks(SimTime now)
    {
        if (_bleeds.Count == 0 || _fight is not { } ctx || now == _delayedAt) return;
        _delayedAt = now;
        foreach (var (target, bleed) in _bleeds)
        {
            if (bleed.NextTick is not { IsPending: true } next) continue;
            next.Cancel();
            bleed.NextTick = ctx.ScheduleAt(next.Time + SimTime.FromSeconds(PeriodicEffect.ServerFrameSeconds), c => Tick(c, target), AbilityName);
        }
    }

    public double Consume(SimulationContext ctx, EnemyTarget target)
    {
        var left = Remaining(target);
        if (_bleeds.Remove(target, out var bleed)) bleed.NextTick?.Cancel();
        target.Auras.Remove(Debuff, ctx.CurrentTime);
        return left;
    }

    public void Reset()
    {
        _bleeds.Clear();
        _fight = null;
        _delayedAt = SimTime.Zero;
    }

    private void NewFight(SimulationContext ctx)
    {
        if (_fight == ctx) return;
        _bleeds.Clear();
        _fight = ctx;
        _delayedAt = SimTime.Zero;
        ctx.EnemyDemising += (_, enemy) =>
        {
            if (_bleeds.Remove(enemy, out var bleed)) bleed.NextTick?.Cancel();
        };
    }

    private void Tick(SimulationContext ctx, EnemyTarget target)
    {
        if (!_bleeds.TryGetValue(target, out var bleed)) return;
        bleed.NextTick = null;
        var enemiesWithRend = _bleeds.Count;
        var damage = 0.0;
        var applications = bleed.Applications;
        for (var i = 0; i < applications.Count; i++)
        {
            var application = applications[i];
            damage += application.PerTick;
            applications[i] = application with { TicksLeft = application.TicksLeft - 1 };
        }
        applications.RemoveAll(a => a.TicksLeft <= 0);
        if (applications.Count > 0) bleed.NextTick = ctx.Schedule(SimTime.FromSeconds(TickPeriodSeconds), c => Tick(c, target), AbilityName);
        else
        {
            _bleeds.Remove(target);
            target.Auras.Remove(Debuff, ctx.CurrentTime);
        }

        ctx.ApplyDamage(Gunde, target, damage * Gunde.DamageMultiplierAgainst(target, ctx.CurrentTime), AbilityId, TallyName, canCrit: false, 0.0, 1.0,
            forcedCrit: false);
        UpdateDebuff(target, ctx.CurrentTime);
        Ticked?.Invoke(ctx, target, enemiesWithRend);
        Gunde.CheckSunderedFlesh(ctx, target, RawTotal(target));
    }

    private void UpdateDebuff(EnemyTarget target, SimTime now)
    {
        if (!_bleeds.ContainsKey(target)) return;
        var strength = Math.Max(1.0, Gunde.PrimaryAttribute(now));
        var stacks = Math.Max(1, (int)Math.Round(RawTotal(target) / strength, MidpointRounding.AwayFromZero));
        target.Auras.Apply(Debuff, now, setStacks: Math.Min(stacks, Debuff.MaxStacks));
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target) { }

    private sealed class Bleed
    {
        public List<Application> Applications { get; } = new();
        public ScheduledEvent? NextTick { get; set; }
    }

    private readonly record struct Application(double PerTick, int TicksLeft);
}
