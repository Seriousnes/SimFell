namespace FellowshipSim.Core.Heroes.Ardeos.Abilities;

public partial class FireBall : ArdeosAbility
{
    public const double DotFractionOfHit = 0.20;
    public const double ImpactDelaySeconds = 0.97;

    public FireBallDot Dot { get; }

    public double DotFraction { get; set; }

    public FireBall(Ardeos owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        BaseCoefficient = tuned.AoeDamageIntellectCoefficient;
        DotFraction = tuned.DotFractionOfHit;
        SetCooldown(AbilityCooldown, AbilityCharges, scalesWithHaste: true);
        AoeTargetThreshold = tuned.DamageScalingTargetCountThreshold;
        Dot = new FireBallDot(owner);
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        var castCrit = CurrentCast?.CritChance ?? 0.0;
        var castDamage = CastDamageMultiplier;
        var targeted = ctx.ActiveEnemies.Count;
        var falloff = targeted > Tuned.DamageScalingTargetCountThreshold ? Math.Sqrt((double)Tuned.DamageScalingTargetCountThreshold / targeted) : 1.0;
        ctx.Schedule(SimTime.FromSeconds(Tuned.ImpactDelaySeconds), c => Strike(c, target, castCrit, castDamage * falloff), Name);
    }

    private void Strike(SimulationContext ctx, EnemyTarget target, double castCrit, double castDamage)
    {
        var enemies = ctx.ActiveEnemies.Count == 0 && target is { IsSleeping: false } ? [target] : ctx.ActiveEnemies;
        var struck = ctx.Outcomes.SelectTargets(DamageLogId, enemies, ctx);
        foreach (var enemy in struck)
        {
            DealDamage(ctx, enemy, damageMultiplier: castDamage, extraCritChance: castCrit, onLanded: (c, dealt) =>
            {
                if (dealt > 0) Ardeos.Dots.Apply(c, Dot, enemy, pool: dealt * DotFraction);
            });
        }
    }
}
