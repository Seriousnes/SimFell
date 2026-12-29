using FellowshipSim.Core.Heroes.Helena;
using FellowshipSim.Core.Heroes.Helena.Abilities;

namespace FellowshipSim.Core.Customization.Legendaries;

public partial class VanguardsAdvance : Legendary
{
    public const int DebuffEffectId = 2429;

    public static readonly AuraDef Debuff = AuraDef.Tuned(t => AuraDef.Effect("Vanguard's Advance", DebuffEffectId,
        t.Of<Tuning>().MeleeAoeSlowTalentReducedIncomingDamageFromTargetDuration));

    public override void Bind(Hero hero)
    {
        if (hero is not Helena helena || hero.GetAbility<Charge>() is not { } charge || hero.GetAbility<Shockwave>() is not { } shockwave) return;
        charge.Impact += (ctx, target) => shockwave.Trigger(ctx, target, this);
        shockwave.Struck += (ctx, enemy) => enemy.Auras.Apply(Debuff, ctx.CurrentTime);
        helena.IncomingHitMultipliers.Add((hit, now) =>
            hit.School == DamageSchool.Physical && (hit.Flags & EffectCalculationFlags.PhysicalIncomingDamageMultiplier) != 0
                && hit.Enemy.Auras.HasAura(Debuff, now)
                ? Tuned.MeleeAoeSlowTalentReducedIncomingDamageFromTargetIncomingDamageDivider
                : 1.0);
    }
}
