namespace FellowshipSim.Core.Heroes.Xavian.Abilities;

public partial class SkyCrash : XavianAbility
{
    public event Action<SimulationContext>? Crashed;

    public SkyCrash(Xavian owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        BaseCoefficient = tuned.AoeDamageStrengthCoefficient;
        SetCooldown(AbilityCooldown, AbilityCharges);
        IgnoresGcd = true;
        AoeTargetThreshold = tuned.AoeDamageScalingTargetCountThreshold;
    }

    private double LandingSeconds =>
        Math.Ceiling(Tuned.LeapDuration / PeriodicEffect.ServerFrameSeconds - Tolerance.Rounding) * PeriodicEffect.ServerFrameSeconds;

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        ctx.Schedule(SimTime.FromSeconds(LandingSeconds), c =>
        {
            if (c.ActiveEnemies.Count > 0) DealAoeDamage(c, c.ActiveEnemies);
            Crashed?.Invoke(c);
        }, AbilityName);
    }
}
