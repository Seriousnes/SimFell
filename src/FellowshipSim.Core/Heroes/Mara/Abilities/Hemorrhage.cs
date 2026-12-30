using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Core.Heroes.Mara.Abilities;

public partial class Hemorrhage : MaraDot
{
    public const int EffectId = 1724;
    public const string EffectName = "Hemorrhage";
    public const double Coefficient = 0.9841;
    public const double TickSeconds = 3.0;
    public const double EnergyPerTick = 2.0;
    public const double RefreshCarryover = 0.3;

    public sealed partial class Tuning : RecordTuning;

    public Tuning Tuned => field ??= Tunings.Of<Tuning>();

    public Hemorrhage(Mara owner) : base(owner, EffectId, EffectName, Coefficient,
        owner.Tunings.Of<Tuning>().TickSeconds, owner.Tunings.Of<HemorrhagingStrike.Tuning>().BaseDuration)
    {
        HasCreepingDeath = true;
        RefreshCarryoverFraction = Tunings.Of<Tuning>().RefreshCarryover;
        DamageOverTime = true;
    }

    public List<double> ApplicationPeriodMultipliers { get; } = new();

    public List<double> AbilityPeriodMultipliers { get; } = new();

    public List<Action<SimulationContext, BleedApplication>> ApplicationListeners { get; } = new();

    private void LastListenerFirst(SimulationContext ctx, BleedApplication application)
    {
        for (var i = ApplicationListeners.Count - 1; i >= 0; i--) ApplicationListeners[i](ctx, application);
    }

    public void ApplyFromStrike(SimulationContext ctx, EnemyTarget target, double durationSeconds)
    {
        var seconds = AppliedSeconds(ctx, target, durationSeconds);
        var scaler = RunningPeriodScaler(ctx, target);
        var bleed = Apply(ctx, target, durationSeconds, ApplicationPeriodScaler());
        LastListenerFirst(ctx, new BleedApplication(target, bleed.Effect!, seconds, scaler, IsCopy: false));
    }

    private double RunningPeriodScaler(SimulationContext ctx, EnemyTarget target) =>
        ApplicationPeriodMultipliers.Count == 0 && IsOn(target, ctx) ? Get(target)!.PeriodScaler : ListenerPeriodScaler();

    private double ApplicationPeriodScaler()
    {
        var scaler = ListenerPeriodScaler();
        foreach (var periodMultiplier in AbilityPeriodMultipliers) scaler *= periodMultiplier;
        return scaler;
    }

    private double ListenerPeriodScaler()
    {
        var scaler = 1.0;
        foreach (var periodMultiplier in ApplicationPeriodMultipliers) scaler *= periodMultiplier;
        return scaler;
    }

    public void Spread(SimulationContext ctx, BleedApplication original, IReadOnlyList<EnemyTarget> others)
    {
        var scaler = ListenerPeriodScaler() * ApplicationPeriodScaler();
        var burstScaler = ListenerPeriodScaler() * ListenerPeriodScaler();
        Remove(ctx, original.Target);
        foreach (var enemy in others.Append(original.Target))
        {
            Remove(ctx, enemy);
            var copy = Apply(ctx, enemy, original.DurationSeconds, scaler);
            LastListenerFirst(ctx, new BleedApplication(enemy, copy.Effect!, original.DurationSeconds, burstScaler, IsCopy: true));
        }
    }

    protected override void DealTick(SimulationContext ctx, Instance dot, double fraction)
    {
        Mara.GainEnergyWithMaiden(Tuned.EnergyPerTick, ctx);
        base.DealTick(ctx, dot, fraction);
    }

    public double TickDamage(SimulationContext ctx, EnemyTarget target) => BaseDamage(ctx, target);

    public double TicksOf(BleedApplication application, SimTime now) =>
        application.DurationSeconds * (1.0 + Owner.GetHaste(now)) / (PeriodSeconds * application.PeriodScaler);
}
