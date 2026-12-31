namespace FellowshipSim.Core.Heroes.Tariq.Abilities;

public partial class ChainLightning : TariqAbility
{
    public const double FuryPerHit = 1.2;
    public const int DamageEffectId = 1774;

    public const double FirstHitSeconds = 0.30;

    public int ExtraHits { get; internal set; }

    public double FuryMultiplier { get; internal set; } = 1.0;

    public double DamagePerOtherEnemy { get; internal set; }

    public ChainLightning(Tariq owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        TargetedOffensive = true;
        BaseCoefficient = Tunings.Of<Tuning>().StrengthCoefficient;
        SetCooldown(AbilityCooldown, scalesWithHaste: true);
        DamageLogId = LogIds.Effect(DamageEffectId);
    }

    internal void SetCharges(int charges) => ChangeCooldown(addedCharges: charges - DefaultCharges, scalesWithHaste: true);

    protected override bool CanCast(SimulationContext ctx, bool explain, out CastRefusal refusal)
    {
        if (!Tariq.IsCharged(ctx.CurrentTime))
        {
            refusal = new(CastRefusalKind.Requirement, explain ? $"{Name} needs Thunder Call" : null);
            return false;
        }
        return base.CanCast(ctx, explain, out refusal);
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        Launch(ctx, target);
    }

    public void FreeCast(SimulationContext ctx, EnemyTarget target, object source) =>
        ResolveCast(ctx, target, source, () => Launch(ctx, target));

    private void Launch(SimulationContext ctx, EnemyTarget target)
    {
        var hero = Tariq;
        var castMultiplier = CastDamageMultiplier;
        var castCrit = (CurrentCast?.CritChance ?? 0.0) + hero.LightningCritChance;
        var hits = Tuned.MaxNumOfTargets + ExtraHits;
        var struck = new HashSet<EnemyTarget>();
        var struckThisCycle = new HashSet<EnemyTarget>();
        for (var i = 0; i < hits; i++)
        {
            ctx.Schedule(SimTime.FromSeconds(Tuned.FirstHitSeconds + i * Tuned.TimeBetweenTargets), c =>
            {
                if (NextTarget(c, target, struckThisCycle) is not { } next) return;
                struckThisCycle.Add(next);
                struck.Add(next);
                var motherload = 1.0 + DamagePerOtherEnemy * (struck.Count - 1);
                hero.GainFury(Tuned.FuryPerHit * FuryMultiplier, c, next);
                DealDamage(c, next, damageMultiplier: castMultiplier * motherload, extraCritChance: castCrit);
            }, Name);
        }
    }

    private EnemyTarget? NextTarget(SimulationContext ctx, EnemyTarget target, HashSet<EnemyTarget> struckThisCycle)
    {
        var enemies = ctx.ActiveEnemies;
        if (enemies.Count == 0) return null;
        var preferred = Unstruck(enemies, target, struckThisCycle);
        if (preferred == null)
        {
            struckThisCycle.Clear();
            preferred = Unstruck(enemies, target, struckThisCycle);
        }
        return ctx.Outcomes.ChooseTarget(DamageLogId, enemies, ctx, preferred);
    }

    private static EnemyTarget? Unstruck(IReadOnlyList<EnemyTarget> enemies, EnemyTarget target, HashSet<EnemyTarget> struckThisCycle)
    {
        if (target is { IsSleeping: false } && !struckThisCycle.Contains(target)) return target;
        for (var i = 0; i < enemies.Count; i++)
        {
            if (!struckThisCycle.Contains(enemies[i])) return enemies[i];
        }
        return null;
    }
}
