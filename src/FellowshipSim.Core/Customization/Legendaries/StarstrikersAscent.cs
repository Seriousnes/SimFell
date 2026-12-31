using FellowshipSim.Core.Heroes.Elarion;
using FellowshipSim.Core.Heroes.Elarion.Talents;

namespace FellowshipSim.Core.Customization.Legendaries;

public partial class StarstrikersAscent : Legendary
{
    public static readonly ProcKey ProcKey = ProcKey.Of("starstrikers_ascent");

    private readonly ControlledRandomBool _roll = new();

    public override void Bind(Hero hero)
    {
        if (hero is not Elarion) return;
        hero.FightBegun += _ => _roll.Reset();
        hero.OnSpiritRefund += (_, _, ctx) =>
        {
            if (_roll.Roll(ctx, ProcKey, Tuned.SpiritProcResetAndBuff)) ImpendingHeartseeker.Grant(hero, ctx);
        };
    }
}
