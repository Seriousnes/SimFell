using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Core.Customization.ProtectiveEnchants;

public partial class TheDune : ProtectiveEnchant
{
    public const int BuffEffectId = 2855;

    public static AuraDef? BuffOf(int heroId, Tunings? tunings = null) =>
        MagicDamageReductionOf(heroId, (tunings ?? Tunings.Default).Of<Tuning>()) is { } reduction
            ? AuraDef.Effect("The Dune's Grace", BuffEffectId,
                modifiers: StatModifier.More(StatType.MagicalIncomingDamageMultiplier, Math.Max(0.0, 1.0 - reduction)))
            : null;

    public override int Id => ProtectiveEnchantId;
    public override string Name => ProtectiveEnchantName;

    public override void Bind(Hero hero)
    {
        if (BuffOf(hero.Record.Id, Tunings) is not { } buff) return;
        hero.Register(buff);
        if (TriggerAbilityIdOf(hero.Record.Id) is { } abilityId && TriggerAuraWatch.BindToAbility(hero, abilityId, buff)) return;
        if (TriggerEffectIdOf(hero.Record.Id) is { } effectId && TriggerAuraWatch.BindToEffect(hero, effectId, buff)) return;
        hero.LoggedSituationalAuras.Add(buff);
    }
}
