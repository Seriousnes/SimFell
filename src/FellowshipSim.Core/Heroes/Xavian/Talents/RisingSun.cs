using FellowshipSim.Core.Heroes.Xavian.Abilities;

namespace FellowshipSim.Core.Heroes.Xavian.Talents;

public partial class RisingSun : Talent
{
    public static readonly ProcKey ProcKey = ProcKey.Of("rising_sun");

    private readonly ControlledRandomBool _stream = new();

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var xavian = (Xavian)hero;
        hero.FightBegun += _ => _stream.Reset();
        xavian.GetAbility<Omnistrike>()!.Struck += ctx =>
        {
            if (_stream.Roll(ctx, ProcKey, Tuned.AoeMeleeTalentResetCdAtTargetInstantAoeProcChance)) xavian.CooldownOf(xavian.SolarBlades).ResetAll();
        };
    }
}
