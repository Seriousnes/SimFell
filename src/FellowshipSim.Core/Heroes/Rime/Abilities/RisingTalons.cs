using FellowshipSim.Core.Heroes.Rime.Talents;

namespace FellowshipSim.Core.Heroes.Rime.Abilities;

public partial class RisingTalons : IceComet
{
    public const double Coefficient = 2.114;

    public const double TargetThreshold = 12;

    public const double FirstWaveDelaySeconds = 0.30;
    public const double WaveIntervalSeconds = 4.0 / 30.0;

    public event Action<SimulationContext, EnemyTarget>? Cast;

    public RisingTalons(Rime owner) : base(owner, AbilityId, AbilityName)
    {
        BaseCoefficient = Coefficient;
        AoeTargetThreshold = Tunings.Of<Tuning>().TargetThreshold;
    }

    protected override bool MeetsRequirements(bool explain, out CastRefusal refusal)
    {
        if (!Rime.HasIcyTalons)
        {
            refusal = new(CastRefusalKind.Requirement, explain ? $"{Name} needs Icy Talons" : null);
            return false;
        }
        if (Rime.WinterOrbs < 1)
        {
            refusal = new(CastRefusalKind.Requirement, explain ? $"{Name} needs a Winter Orb" : null);
            return false;
        }
        refusal = default;
        return true;
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        var spikes = Math.Max(1, Rime.WinterOrbs);
        Rime.SpendWinterOrbs(spikes, ctx);

        var now = ctx.CurrentTime;
        var critChance = Owner.CritChance(now) + CritChanceBonus + (CurrentCast?.CritChance ?? 0.0);
        var strike = new CometStrike(target, BaseDamage(ctx, null) * CastDamageMultiplier, critChance, CritMultiplierAt(now), ctx.ActiveEnemies);
        for (var i = 0; i < spikes; i++)
            ctx.Schedule(SimTime.FromSeconds(Tuned.FirstWaveDelaySeconds + i * Tuned.WaveIntervalSeconds), c => Land(c, strike), Name);
        Cast?.Invoke(ctx, target);
    }
}
