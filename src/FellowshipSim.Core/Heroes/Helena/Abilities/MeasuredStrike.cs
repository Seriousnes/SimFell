namespace FellowshipSim.Core.Heroes.Helena.Abilities;

public partial class MeasuredStrike : HelenaAbility
{
    public const double ReductionSeconds = 2.0;

    public double PunishingStrikesDamage { get; set; } = 1.0;

    public MeasuredStrike(Helena owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        TargetedOffensive = true;
        AddsMartialCommand = true;
        var tuned = Tunings.Of<Tuning>();
        BaseCoefficient = tuned.StrengthCoefficient;
        VeteranOfWarReductions.Add(new VeteranOfWarReduction(typeof(ShieldSlam), tuned.ReductionSeconds));
        VeteranOfWarReductions.Add(new VeteranOfWarReduction(typeof(ShieldThrow), tuned.ReductionSeconds));
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        var targets = ctx.Outcomes.SelectTargets(DamageLogId, Enemies(ctx, target), ctx);
        var threshold = Tuned.DamageScalingTargetCountThreshold;
        var falloff = targets.Count > threshold ? Math.Sqrt((double)threshold / targets.Count) : 1.0;
        var damageScale = WithMartialCommand(falloff + PunishingStrikesDamage - 1.0, ctx.CurrentTime);
        for (var i = 0; i < targets.Count; i++) DealDamage(ctx, targets[i], damageMultiplier: damageScale);
        ApplyVeteranOfWar(ctx);
    }
}
