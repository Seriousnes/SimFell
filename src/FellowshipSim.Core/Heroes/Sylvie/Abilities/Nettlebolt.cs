namespace FellowshipSim.Core.Heroes.Sylvie.Abilities;

/// <summary>
/// Ability 1076: "Cast a bolt of nettles at target enemy, dealing (224.4% of Intellect) damage to them. Nettlebolt
/// replenishes the Mana Cost it spends once it deals damage to an enemy. Petal Germination: The cooldown of your Life Petal
/// is reduced by 1.5 seconds each time you deal damage with Nettlebolt and 3 seconds if it critically strikes." Cast 1.5 s
/// (hasted), 5 Mana. The hit is effect 1480 (<c>HeroMagicalDirect</c>), logged as 1076. The cooldown reductions are ability
/// 1052's <c>CooldownReductionInSecondsDamage</c> 1.5 and <c>CooldownReductionInSecondsCrit</c> 3.
/// The cast's Mana stays spent: the hit gives none of it back. No node of GA_Mosse_CastedSingleTargetProjectile, its damage
/// effect 1480, its cost effect 1479 (Mana Additive -5 x GMMC_Mosse_ManaCostScale), its projectile or the cost calculation
/// gives Mana (game-data-authority); the tooltip's sentence has no data behind it. The cost is spent at the cast's end, in
/// FellowshipCommitHeroAbility (ubergraph 3842). Combat logs, the 26 Sylvie slices of patch 0.5.1.0, out of Spirit of Heroism and below full Mana:
/// at 3,027 of 3,352 Nettlebolt hits her Mana changes by whole regeneration ticks of 0.72 alone, and 117 show a gain of 4 or
/// 5. With the cost given back at the hit, the replay's Mana is above the log's by more than 3 at 4,751 of 14,371 pre-cast
/// checks out of Spirit of Heroism; without it, at 140.
/// </summary>
public partial class Nettlebolt : SylvieAbility
{
    /// <summary>Ability 1052 <c>CooldownReductionInSecondsDamage</c>.</summary>
    public const double PetalGerminationSeconds = 1.5;

    /// <summary>Ability 1052 <c>CooldownReductionInSecondsCrit</c>.</summary>
    public const double PetalGerminationCritSeconds = 3.0;

    /// <summary>Bolts a cast fires (Sprouting Nettles makes a cast fire 3).</summary>
    public Func<SimulationContext, int> BoltsOfCast { get; set; } = _ => 1;

    /// <summary>Raised as a bolt deals damage (Natural Knowledge, Nettle to the Petal).</summary>
    public event Action<SimulationContext, bool>? Damaged;

    public Nettlebolt(Sylvie owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        TargetedOffensive = true;
        BaseCoefficient = Constants.IntellectCoefficient;
        CastTime = SimTime.FromSeconds(AbilityCastTime);
        ManaCost = AbilityCost;
        Hit += (in DamageContext hit) =>
        {
            if (hit.SimContext is not { } ctx) return;
            Owner.ReduceCooldown(Sylvie.LifePetal.Name, SimTime.FromSeconds(hit.IsCrit ? PetalGerminationCritSeconds : PetalGerminationSeconds), ctx.CurrentTime);
            Damaged?.Invoke(ctx, hit.IsCrit);
        };
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        PayMana(ctx);
        int bolts = BoltsOfCast(ctx);
        DealDamage(ctx, target);
        for (int i = 1; i < bolts; i++)
        {
            ctx.Schedule(SimTime.FromSeconds(i * Talents.SproutingNettles.Constants.DelayBetweenProjectiles), c =>
            {
                if (!target.IsSleeping && c.ActiveEnemies.Contains(target)) DealDamage(c, target);
            }, AbilityName);
        }
    }
}
