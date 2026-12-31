using FellowshipSim.Core.Heroes.Helena.Abilities;
using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Core.Heroes.Helena.Talents;

public partial class MartialCommand : Talent
{
    public const double SiegebreakerDamage = 1.15;

    public const int PartyBuffEffectId = 1240;

    public const double AllyShare = 0.5;

    public static double AllyMultiplierAtTopLevel { get; } = AllyMultiplier(Tunings.Default);

    public static readonly AuraDef PartyBuff = AuraDef.Tuned(t => AuraDef.Effect(TalentName, PartyBuffEffectId,
        modifiers: [StatModifier.More(StatType.PhysicalIncomingDamageMultiplier, AllyMultiplier(t)),
            StatModifier.More(StatType.MagicalIncomingDamageMultiplier, AllyMultiplier(t))]));

    public static readonly AuraDef Passive = AuraDef.Tuned(t => AuraDef.Internal(TalentName, 0,
        modifiers: StatModifier.Add(StatType.Spirit, t.Of<Tuning>().TalentAddedSpiritPassive)));

    public static double AllyMultiplierAt(int toughnessTier) =>
        AllyMultiplier(Tunings.Default, toughnessTier == 0 ? 0.0 : Helena.ToughnessTierReductions[toughnessTier - 1]);

    private static double AllyMultiplier(Tunings tunings) => AllyMultiplier(tunings, tunings.Of<SecondWind.Tuning>().PhysicalDamageReductionLevel4);

    private static double AllyMultiplier(Tunings tunings, double reduction) => 1.0 - tunings.Of<Tuning>().AllyShare * reduction;

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        hero.PassiveAuras.Add(Passive);
        double Damage(SimTime now) => hero.Auras.HasAura(Siegebreaker.Buff, now) ? Tuned.SiegebreakerDamage : 1.0;
        hero.AbilityDamageMultipliers.Add((ability, now) => ability is HelenaAbility { AddsMartialCommand: true } ? 1.0 : Damage(now));
        if (hero is Helena helena) helena.MartialCommandDamage = Damage;
        if (hero.GetAbility<ShieldThrow>() is { } shieldThrow)
        {
            shieldThrow.Thrown += ctx => hero.GainResource(Hero.SpiritPoints, Tuned.SpiritPointGainNumPoints, ctx);
        }
    }
}
