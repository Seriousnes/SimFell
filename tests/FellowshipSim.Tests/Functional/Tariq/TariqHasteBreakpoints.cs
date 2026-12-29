using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Tariq;
using FellowshipSim.Core.Heroes.Tariq.Abilities;
using FellowshipSim.Core.Heroes.Tariq.Talents;

namespace FellowshipSim.Tests.Functional;

public class TariqHasteBreakpoints
{
    [Theory]
    [InlineData(1.0)]
    public void Hammer_Storm_Spins_3_Times_Whatever_The_Haste(double haste)
    {
        var fight = StepFights.Tariq(haste: haste);
        fight.Set(Tariq.Fury, 100);

        fight.Cast<HammerStorm>();
        fight.Wait(2);

        Assert.Equal(3, fight.Damage<HammerStorm>().Count);
    }

    [Theory]
    [InlineData(0.72, 40)]
    public void Raging_Currents_Strikes_Follow_Haste(double haste, int strikes)
    {
        var fight = StepFights.Tariq(haste: haste);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast<RagingTempest>();
        fight.Wait(21);

        Assert.Equal(strikes, fight.Damage("Raging Currents").Count);
    }

    [Theory]
    [InlineData(0.0, 10)]
    [InlineData(0.35, 13)]
    [InlineData(1.0, 20)]
    public void Bloodline_Ticks_Every_Second_Divided_By_The_Haste_At_Its_Application_By_The_Binarys_Period(double haste, int fury)
    {
        var fight = StepFights.Tariq(haste: haste, talents: [Bloodline.TalentId]);

        fight.Wait(10.05);

        Assert.Equal(fury, fight.Amount(Tariq.Fury), 1e-9);
    }
}
