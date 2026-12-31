using FellowshipSim.Core.Heroes.Tariq.Abilities;

namespace FellowshipSim.Core.Customization.Legendaries;

public partial class ThunderingVortex : Legendary
{
    public const int BuffEffectId = 2754;
    public const int BuffMaxStacks = 40;
    public const int StacksConsumed = 20;
    public const double DamageMultiplier = 2.0;

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect("Thundering Vortex", BuffEffectId, maxStacks: t.Of<Tuning>().BuffMaxStacks));

    public override void Bind(Hero hero)
    {
        if (hero.GetAbility<ChainLightning>() is not { } chainLightning) return;
        chainLightning.FuryMultiplier *= Tuned.BouncyProjectileTalentBouncyProjectileIncreasedFuryGenerationFuryScaler;
        chainLightning.Hit += (in hit) =>
        {
            if (Tuned.BuffMaxStacks > 0) hero.Auras.Apply(Buff, hit.Timestamp);
        };
        hero.OnCastResolving += cast =>
        {
            if (cast.Ability != chainLightning || hero.Auras.GetStacks(Buff, cast.Time) < Tuned.StacksConsumed) return;
            hero.Auras.ConsumeStack(Buff, cast.Time, Tuned.StacksConsumed);
            cast.DamageMultiplier *= Tuned.DamageMultiplier;
        };
    }
}
