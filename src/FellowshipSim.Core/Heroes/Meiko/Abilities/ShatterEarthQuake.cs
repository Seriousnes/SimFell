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
    }

    public void Begin(SimulationContext ctx, IReadOnlyList<EnemyTarget> struck)
    {
        var period = Tuned.PeriodSeconds / (1.0 + Owner.GetHaste(ctx.CurrentTime));
        foreach (var enemy in struck)
        {
            PeriodicEffect.Begin(ctx, Name, Tuned.DurationSeconds, period, tickOnStart: false, partialFinalTick: false,
                onTick: (c, _) =>
                {
                    if (enemy is { IsSleeping: false } && c.ActiveEnemies.Contains(enemy)) DealDamage(c, enemy);
                },
                damageLogId: DamageLogId, target: enemy);
        }
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target) { }
}
