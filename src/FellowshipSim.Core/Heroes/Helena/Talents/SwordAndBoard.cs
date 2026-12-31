using FellowshipSim.Core.Heroes.Helena.Abilities;
using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Core.Heroes.Helena.Talents;

public partial class SwordAndBoard : Talent
{
    public const int TalentId = 209;
    public const string TalentName = "Sword & Board";
    public const double Chance = 0.5;
    public static readonly ProcKey ProcKey = ProcKey.Of("sword_and_board");

    public sealed partial class Tuning : RecordTuning;

    public Tuning Tuned => field ??= Tunings.Of<Tuning>();

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        if (hero.GetAbility<PowerStrike>() is not { } powerStrike || hero.GetAbility<ShieldSlam>() is not { } shieldSlam) return;
        var roll = new ControlledRandomBool();
        hero.FightBegun += _ => roll.Reset();
        powerStrike.Struck += ctx =>
        {
            if (!roll.Roll(ctx, ProcKey, Tuned.Chance)) return;
            hero.CooldownOf(shieldSlam).GrantCharge(ctx.CurrentTime);
            hero.Auras.Apply(HoldTheLine.Empowered, ctx.CurrentTime);
        };
    }
}
