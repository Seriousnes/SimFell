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

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void Grim_Carves_Spins_Are_An_Aoe_Period_Of_Half_A_Second_Apart_And_The_Second_Is_A_Frame_Early(double haste)
    {
        var fight = StepFights.Gunde(haste: haste);

        fight.Cast<GrimCarve>();
        fight.Wait(3);

        var spins = fight.Damage<GrimCarve>().Select(spin => spin.Time.TotalSeconds).ToList();
        Assert.Equal(3, spins.Count);
        Assert.Equal(0.467, spins[1] - spins[0], 0.002);
        Assert.Equal(0.5, spins[2] - spins[1], 0.002);
    }
}
