using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Gunde.Abilities;

namespace FellowshipSim.Tests.Functional;

public class GundeHasteBreakpoints
{
    [Theory]
    [InlineData(1.0)]
    public void Spins_And_Pulses_Do_Not_Change_With_Haste(double haste)
    {
        var fight = StepFights.Gunde(haste: haste);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast<GrimCarve>();
        fight.Cast<BloodboundSpirit>();
        fight.Wait(8);

        using var check = new Checks(fight);
        check.Equal(3, fight.Damage("Grim Carve").Count);
        check.Equal(5, fight.Damage("Bloodbound Spirit").Count);
    }
}
