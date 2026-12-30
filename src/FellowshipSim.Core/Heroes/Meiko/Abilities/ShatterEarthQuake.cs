using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Core.Heroes.Meiko.Abilities;

public partial class ShatterEarthQuake : MeikoAbility
{
    public const int EffectId = 1556;
    public const string QuakeName = "Shatter Earth (quake)";
    public const double Coefficient = 1.42;
    public const double DurationSeconds = 5.3;
    public const double PeriodSeconds = 1.0;

    public sealed partial class Tuning : RecordTuning;

    public Tuning Tuned => field ??= Tunings.Of<Tuning>();

    public ShatterEarthQuake(Meiko owner) : base(owner, LogIds.Effect(EffectId), QuakeName)
    {
        BaseCoefficient = Coefficient;
        DamageLogId = LogIds.Effect(EffectId);
        owner.OnDied += End;
    }

    private readonly Dictionary<EnemyTarget, QuakeRun> _running = [];

    public void Reset() => _running.Clear();

    public void Begin(SimulationContext ctx, IReadOnlyList<EnemyTarget> struck)
    {
        var now = ctx.CurrentTime;
        var end = now + SimTime.FromSeconds(Tuned.DurationSeconds);
        foreach (var enemy in struck)
        {
            var period = Tuned.PeriodSeconds / (1.0 + Owner.GetHaste(now));
            var firstTick = period;
            if (_running.TryGetValue(enemy, out var run) && run.End > now)
            {
                period = run.Ticks.Period;
                firstTick = Math.Max(0.0, (run.NextTick - now).TotalSeconds);
                run.Ticks.Stop(ctx);
            }
            _running[enemy] = new QuakeRun(StartTicks(ctx, enemy, period, firstTick), firstTick, end);
        }
    }

    private PeriodicEffect StartTicks(SimulationContext ctx, EnemyTarget enemy, double period, double firstTick)
    {
        var isWholePeriod = firstTick >= period;
        var periodsAfterFirst = Math.Floor((Tuned.DurationSeconds - firstTick + Tolerance.Rounding) / period);
        return PeriodicEffect.Begin(ctx, Name, isWholePeriod ? Tuned.DurationSeconds : periodsAfterFirst * period + firstTick, period,
            tickOnStart: !isWholePeriod, partialFinalTick: false,
            onTick: (c, _) =>
            {
                if (enemy is { IsSleeping: false } && c.ActiveEnemies.Contains(enemy)) DealDamage(c, enemy);
            },
            tickDelaySeconds: isWholePeriod ? 0.0 : firstTick, damageLogId: DamageLogId, target: enemy);
    }

    private void End(SimulationContext ctx)
    {
        foreach (var run in _running.Values) run.Ticks.Stop(ctx);
        _running.Clear();
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target) { }
}
