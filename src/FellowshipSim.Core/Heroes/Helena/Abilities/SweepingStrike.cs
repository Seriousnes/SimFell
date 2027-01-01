namespace FellowshipSim.Core.Heroes.Helena.Abilities;

public partial class SweepingStrike : HelenaAbility
{
    public const double Coefficient = 3.756;
    public const int BloodRallyEffectId = 3098;
    public const double BloodRallySeconds = 6.0;

    public static readonly AuraDef BloodRally = AuraDef.Tuned(t => AuraDef.Effect("Sweeping Strike: Blood Rally", BloodRallyEffectId,
        t.Of<Tuning>().BloodRallySeconds));

    public AuraDef BloodRallyBuff { get; set; }

    public double BloodRallyHealShare { get; set; }

    private BloodRallyHeal? _bloodRallyHeal;
    private PeriodicEffect? _bloodRallyTicks;

    private SweepingStrikeBleed? _bleed;

    public SweepingStrike(Helena owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        AddsMartialCommand = true;
        BaseCoefficient = Coefficient;
        SetCooldown(AbilityCooldown);
        AoeTargetThreshold = tuned.DamageDamageScalingTargetCountThreshold;
        BloodRallyBuff = Tunings.Aura(BloodRally);
        BloodRallyHealShare = tuned.HealthRegenPercentOfMaxHealth;
    }

    public override void Connect()
    {
        _bleed = Helena.GetAbility<SweepingStrikeBleed>();
        Helena.FightBegun += _ => _bloodRallyTicks = null;
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        var targets = ctx.Outcomes.SelectTargets(DamageLogId, Enemies(ctx, target), ctx);
        var falloff = targets.Count > Tuned.DamageDamageScalingTargetCountThreshold
            ? Math.Sqrt((double)Tuned.DamageDamageScalingTargetCountThreshold / targets.Count)
            : 1.0;
        var damageScale = WithMartialCommand(falloff, ctx.CurrentTime);
        for (var i = 0; i < targets.Count; i++)
        {
            DealDamage(ctx, targets[i], damageMultiplier: damageScale);
            _bleed?.ApplyTo(ctx, targets[i]);
        }
        Helena.Auras.Apply(BloodRallyBuff, ctx.CurrentTime);
        BeginBloodRally(ctx);
    }

    private void BeginBloodRally(SimulationContext ctx)
    {
        if (_bloodRallyTicks is { IsActive: true }) _bloodRallyTicks.Stop(ctx);
        var heal = _bloodRallyHeal ??= new BloodRallyHeal(Helena);
        _bloodRallyTicks = PeriodicEffect.Begin(ctx, BloodRally.Name, BloodRallyBuff.Duration.TotalSeconds, Tuned.HealthRegenPeriod,
            tickOnStart: false, partialFinalTick: false, onTick: (c, _) => heal.HealHealthShare(c, c.HeroMember, BloodRallyHealShare));
    }

    private sealed class BloodRallyHeal(Helena owner) : Ability(owner, LogIds.Effect(BloodRallyEffectId), BloodRally.Name, AbilityCategory)
    {
        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
