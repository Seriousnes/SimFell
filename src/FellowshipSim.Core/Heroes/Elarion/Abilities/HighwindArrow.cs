using FellowshipSim.Core.Heroes.Elarion.Talents;

namespace FellowshipSim.Core.Heroes.Elarion.Abilities;

public partial class HighwindArrow : ElarionAbility
{
    public const int BaseRicochets = 2;

    public const double ResurgentWindsMultiplier = 1.5;

    public bool HasResurgentWinds { get; set; }

    public ControlledRandomBool ResurgentWindsRoll { get; } = new();

    public int CastRicochets { get; set; }

    public event Action<SimulationContext>? Cast;

    public event Action<SimulationContext, int>? RicochetsMissed;

    public event Action<SimulationContext>? StruckEnoughForCharge;

    public HighwindArrow(Elarion owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        TargetedOffensive = true;
        BaseCoefficient = tuned.AgilityCoefficient;
        CastTime = SimTime.FromSeconds(AbilityCastTime);
        FocusCost = tuned.Cost;
        CastRicochets = tuned.BaseRicochets;
        SetCooldown(AbilityCooldown, AbilityCharges, scalesWithHaste: true);
    }

    private bool ResurgentWindsUp(SimTime now) => HasResurgentWinds && Owner.Auras.HasAura(ResurgentWinds.Buff, now);

    public override SimTime GetAdjustedCastTime(SimTime now = default) =>
        ResurgentWindsUp(now) ? SimTime.Zero : base.GetAdjustedCastTime(now);

    public override double CostAt(SimTime now) => ResurgentWindsUp(now) ? 0.0 : base.CostAt(now);

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        var now = ctx.CurrentTime;
        TriggerCooldown(ctx);
        var multiplier = 1.0;
        if (ResurgentWindsUp(now))
        {
            Owner.Auras.ConsumeStack(ResurgentWinds.Buff, now);
            multiplier = Tuned.ResurgentWindsMultiplier;
        }
        else
        {
            Pay(ctx, CostAt(now));
        }
        var ricochets = CastRicochets;
        CastRicochets = Tuned.BaseRicochets;
        var castBonuses = CastBonuses;
        var struck = new HashSet<EnemyTarget>();
        if (target != null) struck.Add(target);

        void Ricochet(SimulationContext ricochetContext, int left)
        {
            var candidates = ricochetContext.ActiveEnemies.Where(e => !struck.Contains(e)).ToList();
            var next = candidates.Count == 0 ? null : ricochetContext.Outcomes.ChooseTarget(DamageLogId, candidates, ricochetContext,
                MarkEndingFirst(candidates, ricochetContext.CurrentTime));
            if (next == null || !candidates.Contains(next))
            {
                RicochetsMissed?.Invoke(ricochetContext, left);
                return;
            }
            struck.Add(next);
            var (castDamage, castCrit) = AfterCast(castBonuses);
            DealDamage(ricochetContext, next, damageMultiplier: castDamage * multiplier * Tuned.BounceDamageMultiplierAfterFirstHit, extraCritChance: castCrit,
                onLanded: (cc, _) => After(cc, left - 1));
        }

        void After(SimulationContext ricochetContext, int left)
        {
            if (struck.Count == Tuned.DamageBounceSelfBuffBounceHitsForProc) StruckEnoughForCharge?.Invoke(ricochetContext);
            if (left <= 0)
            {
                RicochetsMissed?.Invoke(ricochetContext, 0);
                return;
            }
            Ricochet(ricochetContext, left);
        }

        if (target != null) DealDamage(ctx, target, damageMultiplier: multiplier, onLanded: (c, _) => After(c, ricochets));
        Cast?.Invoke(ctx);
    }

    private static EnemyTarget? MarkEndingFirst(IReadOnlyList<EnemyTarget> candidates, SimTime now)
    {
        EnemyTarget? first = null;
        var end = SimTime.Infinite;
        foreach (var enemy in candidates)
        {
            if (enemy.Auras.Get(LunarlightMark.Debuff, now) is not { } mark || (first != null && mark.ExpiresAt >= end)) continue;
            first = enemy;
            end = mark.ExpiresAt;
        }
        return first;
    }

    public override void ResetState() => ResurgentWindsRoll.Reset();
}
