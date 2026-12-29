using FellowshipSim.Core.Heroes.Xavian.Abilities;

namespace FellowshipSim.Core.Heroes.Xavian.Talents;

public partial class GleamingStrikes : Talent
{
    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        hero.GetAbility<SunStrike>()!.ExtraSunstruck = Tuned.ExtraDebuffFromCritExtraDebuffStack;
        hero.GetAbility<Omnistrike>()!.DamagePerSunstruckStack = Tuned.AoeMeleeDamageBoostAndManaRefundDebuffAoeMeleeBonusDamagePerStack;
    }
}
