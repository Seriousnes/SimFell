using FellowshipSim.Core.Heroes.Mara.Abilities;

namespace FellowshipSim.Core.Heroes.Mara.Talents;

public partial class CausticWounds : Talent
{
    public static readonly ProcKey ProcKey = ProcKey.Of("caustic_wounds");

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var mara = (Mara)hero;
        var roll = new ControlledRandomBool();
        hero.FightBegun += _ => roll.Reset();
        var backstab = mara.GetAbility<Backstab>();
        if (backstab == null) return;
        backstab.Struck += (ctx, target) =>
        {
            if (mara.Hemorrhage.IsOn(target, ctx) && roll.Roll(ctx, ProcKey, Tuned.ProcChance, target)) mara.CausticPoison.Strike(ctx, target);
        };
    }
}
