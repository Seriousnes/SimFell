namespace FellowshipSim.Core.Heroes.Rime.Abilities;

public partial class IceComet : RimeAbility
{
    public const int DamageId = 2227;

    public const double ImpactDelayFixedSeconds = 0.30;
    public const double ImpactDelayHastedSeconds = 1.0;
    public const double FallSeconds = 0.5;
    public double FreeImpactDelaySeconds => Tuned.FallSeconds - Tuned.AoePeriod + PeriodicEffect.ServerFrameSeconds;

    public event Action<SimulationContext, CometStrike>? Struck;

    public IceComet(Rime owner) : this(owner, AbilityId, AbilityName)
    {
        var tuned = Tunings.Of<Tuning>();
        BaseCoefficient = tuned.DamageIntellectCoefficient;
        AoeTargetThreshold = tuned.TargetCountThreshold;
        DamageLogId = DamageId;
    }

    protected IceComet(Rime owner, int id, string name) : base(owner, id, name, AbilityCategory)
    {
        TargetedOffensive = true;
    }

    protected override bool CanCast(SimulationContext ctx, bool explain, out CastRefusal refusal) =>
        MeetsRequirements(explain, out refusal) && base.CanCast(ctx, explain, out refusal);

    protected virtual bool MeetsRequirements(bool explain, out CastRefusal refusal)
    {
        if (Rime.HasIcyTalons)
        {
            refusal = new(CastRefusalKind.Requirement, explain ? $"{Name} is replaced by Rising Talons (Icy Talons)" : null);
            return false;
        }
        if (!Rime.HasWinterOrbs(Tuned.AbilityCost))
        {
            refusal = new(CastRefusalKind.Requirement, explain ? $"{Name} needs {Tuned.AbilityCost} Winter Orbs (have {Rime.WinterOrbs})" : null);
            return false;
        }
        refusal = default;
        return true;
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        Rime.SpendWinterOrbs(Tuned.AbilityCost, ctx);
        Launch(ctx, target, ImpactDelay(ctx), raisesStruck: true);
    }

    public void FreeCast(SimulationContext ctx, EnemyTarget target, object source, bool countsAsCast, double impactDelaySeconds, int pulses = 1) =>
        ResolveCast(ctx, target, source, () => Launch(ctx, target, HasReducedDelay ? ImpactDelay(ctx) : impactDelaySeconds, countsAsCast, pulses));

    private bool HasReducedDelay => CurrentCast is { DelayReductionSeconds: > 0.0 };

    private double ImpactDelay(SimulationContext ctx)
    {
        var hasted = Math.Max(0.0, Tuned.ImpactDelayHastedSeconds - (CurrentCast?.DelayReductionSeconds ?? 0.0));
        return Tuned.ImpactDelayFixedSeconds + hasted / (1.0 + Owner.GetHaste(ctx.CurrentTime));
    }

    private void Launch(SimulationContext ctx, EnemyTarget target, double delaySeconds, bool raisesStruck, int pulses = 1)
    {
        var now = ctx.CurrentTime;
        var damage = BaseDamage(ctx, null) * CastDamageMultiplier;
        var critChance = Owner.CritChance(now) + CritChanceBonus + (CurrentCast?.CritChance ?? 0.0);
        var strike = new CometStrike(target, damage, critChance, CritMultiplierAt(now), ctx.ActiveEnemies);
        ctx.Schedule(SimTime.FromSeconds(delaySeconds), c =>
        {
            Land(c, strike);
            for (var pulse = 1; pulse < pulses; pulse++) Repeat(c, strike, pulse);
            if (raisesStruck) RaiseStruck(c, strike);
        }, Name);
    }

    public void Repeat(SimulationContext ctx, CometStrike strike, int pulse) =>
        ctx.Schedule(SimTime.FromSeconds(PulseDelaySeconds(pulse)), c => Land(c, strike), Name);

    public double PulseDelaySeconds(int pulse) => pulse * Tuned.AoePeriod - PeriodicEffect.ServerFrameSeconds;

    protected void Land(SimulationContext ctx, CometStrike strike)
    {
        var impactCrit = 0.0;
        foreach (var bonus in ImpactCritChanceBonuses) impactCrit += bonus(ctx);
        var enemies = ctx.ActiveEnemies.Count == 0 && strike.Target is { IsSleeping: false } ? [strike.Target] : ctx.ActiveEnemies;
        var struck = ctx.Outcomes.SelectTargets(DamageLogId, enemies, ctx);
        var damage = strike.Damage * FalloffAtCast(strike.EnemiesAtCast, struck);
        foreach (var enemy in struck)
        {
            var now = ctx.CurrentTime;
            ctx.ApplyDamage(Owner, enemy, damage * Owner.DamageMultiplierAgainst(enemy, now), DamageLogId, TallyName, canCrit: true,
                strike.CritChance + impactCrit + Owner.CritChanceAgainst(enemy, now) - Owner.CritChance(now), strike.CritMultiplier, snapshot: true);
        }
    }

    private double FalloffAtCast(IReadOnlyList<EnemyTarget> enemiesAtCast, IReadOnlyList<EnemyTarget> struck)
    {
        if (enemiesAtCast.Count <= AoeTargetThreshold) return 1.0;
        var inAreaAtCast = enemiesAtCast.Count(enemy => enemy.IsSleeping || struck.Contains(enemy));
        return inAreaAtCast > AoeTargetThreshold ? Math.Sqrt(AoeTargetThreshold / inAreaAtCast) : 1.0;
    }

    public List<Func<SimulationContext, double>> ImpactCritChanceBonuses { get; } = new();

    private void RaiseStruck(SimulationContext ctx, CometStrike strike)
    {
        if (strike.Target != null) Struck?.Invoke(ctx, strike);
    }
}
