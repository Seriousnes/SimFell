namespace FellowshipSim.Core.Heroes.Aeona.Abilities;

public partial class TimeShard : AeonaAbility
{
    public event Action<SimulationContext, EnemyTarget>? Cast;

    public event Action<SimulationContext, EnemyTarget, bool>? Landed;

    public Func<SimTime, bool> Enhanced { get; set; } = _ => false;

    public Func<SimulationContext, double> ExtraCritChance { get; set; } = _ => 0.0;

    public event Action<SimulationContext>? EnhancedCast;

    public static readonly ProcKey ChronaCritKey = ProcKey.Of("aeona_time_shard_chrona_crit");

    private bool _landingCrit;

    public TimeShard(Aeona owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        TargetedOffensive = true;
        BaseCoefficient = tuned.IntellectCoefficient;
        CastTime = SimTime.FromSeconds(AbilityCastTime);
        ManaCost = tuned.AbilityCost;
        Hit += (in DamageContext hit) => _landingCrit = hit.IsCrit;
    }

    public override SimTime GetAdjustedCastTime(SimTime now = default)
    {
        var cast = base.GetAdjustedCastTime(now);
        return Enhanced(now) ? SimTime.FromSeconds(cast.TotalSeconds * Tuned.DamageAbilityBuffCastedSingleTargetProjectileDurationMultiplier) : cast;
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        PayCosts(ctx);
        if (target is not { IsSleeping: false }) return;
        var enhanced = Enhanced(ctx.CurrentTime);
        if (enhanced) EnhancedCast?.Invoke(ctx);
        var chrona = enhanced ? Tuned.DamageAbilityBuffCastedSingleTargetProjectileResourceMultiplier : 1.0;
        GainChronaRollingCrit(ctx, ChronaCritKey, Tuned.ResourceGain * chrona, Tuned.ResourceGainCrit * chrona, target);
        Cast?.Invoke(ctx, target);
        DealDamage(ctx, target, enhanced ? Tuned.DamageAbilityBuffCastedSingleTargetProjectileDamageMultiplier : 1.0,
            onLanded: (c, dealt) => OnLanded(c, target, dealt, enhanced), extraCritChance: ExtraCritChance(ctx));
    }

    private void OnLanded(SimulationContext ctx, EnemyTarget target, double dealt, bool enhanced)
    {
        if (dealt <= 0) return;
        if (enhanced) Aeona.MassRelay(ctx, this, dealt, 1.0);
        else Aeona.Relay(ctx, this, dealt);
        Landed?.Invoke(ctx, target, _landingCrit);
    }
}
