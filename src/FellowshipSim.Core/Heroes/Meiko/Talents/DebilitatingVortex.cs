using FellowshipSim.Core.Heroes.Meiko.Abilities;

namespace FellowshipSim.Core.Heroes.Meiko.Talents;

public partial class DebilitatingVortex : Talent
{
    public const int DebuffEffectId = 1511;

    public static readonly AuraDef Debuff = AuraDef.Effect(TalentName, DebuffEffectId, Constants.ReducedAttackSpeedDuration,
        modifiers: StatModifier.More(StatType.AttackSpeed, Constants.ReducedAttackSpeedAttackSpeedMultiplier)) with { CrowdControl = true };

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        if (hero.GetAbility<SpiritedVortex>() is { } vortex) vortex.Hit += Debilitate;
    }

    private static void Debilitate(in DamageContext hit) => hit.Target?.ApplyDebuff(Debuff, hit.Timestamp);
}
