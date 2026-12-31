using FellowshipSim.Core.Heroes.Helena;
using FellowshipSim.Core.Heroes.Helena.Abilities;

namespace FellowshipSim.Core.Customization.Legendaries;

public partial class RazorCrash : Legendary
{
    public const double ShareOfHit = 0.4;
    public const int ExtraTargets = 11;
    public const int ShrapnelEffectId = 2357;
    public const int AgonizingWoundEffectId = 2361;

    public static readonly AuraDef AgonizingWound = AuraDef.Tuned(t => AuraDef.Effect("Agonizing Wound", AgonizingWoundEffectId,
        t.Of<Tuning>().FirstHitAoeDamageDebuffDuration));

    public static readonly AuraDef LeftByAvoidedAttack = AuraDef.Tuned(t => AuraDef.Internal("Agonizing Wound: Reduced Damage", 0, int.MaxValue,
        StatModifier.Divided(StatType.DamageScale, t.Of<Tuning>().DamageDivision)) with { ExpiryLagSeconds = 0 });

    public override void Bind(Hero hero)
    {
        if (hero is not Helena helena || hero.GetAbility<ShieldThrow>() is not { } shieldThrow) return;
        var shrapnel = new RazorShrapnel(helena);
        shieldThrow.FirstHitLanded += (ctx, target, dealt) =>
        {
            if (dealt <= 0) return;
            shrapnel.Amount = dealt * Tuned.ShareOfHit;
            var targets = new List<EnemyTarget>();
            if (!target.IsSleeping) targets.Add(target);
            foreach (var other in ctx.ActiveEnemiesExcept(target))
            {
                if (targets.Count > Tuned.ExtraTargets) break;
                targets.Add(other);
            }
            foreach (var enemy in ctx.Outcomes.SelectTargets(shrapnel.DamageLogId, targets, ctx))
            {
                shrapnel.DealDamage(ctx, enemy, canCrit: false);
                enemy.Auras.Apply(AgonizingWound, ctx.CurrentTime);
            }
        };
        if (hero.GetAbility<Attack>() is not { } attack) return;
        attack.Avoided += LeaveReduction;
        hero.OnDamageDealt += (in hit) =>
        {
            var avoided = hit.AbilityId == attack.DamageLogId && hit.Amount <= 0;
            if (!avoided) hit.Target?.Auras.Remove(LeftByAvoidedAttack, hit.Timestamp);
        };
    }

    private void LeaveReduction(SimulationContext ctx, EnemyTarget enemy)
    {
        var now = ctx.CurrentTime;
        if (enemy.Auras.Get(AgonizingWound, now) is not { } wound) return;
        enemy.Auras.Apply(Tunings.Aura(LeftByAvoidedAttack).WithDuration((wound.ExpiresAt - now).TotalSeconds), now);
    }

    private sealed class RazorShrapnel : Ability
    {
        public RazorShrapnel(Helena owner) : base(owner, LogIds.Effect(ShrapnelEffectId), "Razor Shrapnel") =>
            DamageLogId = LogIds.Effect(ShrapnelEffectId);

        public double Amount { get; set; }

        public override double BaseDamage(SimulationContext ctx, EnemyTarget? target, double damageMultiplier = 1.0) =>
            Amount * damageMultiplier;

        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
