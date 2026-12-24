using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Ardeos;
using FellowshipSim.Core.Heroes.Ardeos.Abilities;

namespace FellowshipSim.Tests.Functional;

public class ArdeosCastTimes
{
    [Theory]
    [InlineData("Searing Blaze", 0.2)]
    [InlineData("Fire Ball", 0.2)]
    [InlineData("Fire Frogs", 0.2)]
    public void An_Instant_Takes_The_Global_Cooldown_Of_1_5_Seconds_Over_1_Plus_Haste(string ability, double haste)
    {
        var fight = StepFights.Ardeos(haste: haste);

        fight.Cast(ability);

        AssertSeconds(1.5 / (1 + haste), fight.Seconds());
    }

    [Theory]
    [InlineData(0.2)]
    public void Engulfing_Flames_Takes_1_5_Seconds_Over_1_Plus_Haste(double haste)
    {
        var fight = StepFights.Ardeos(haste: haste);

        fight.Cast<EngulfingFlames>();

        AssertSeconds(1.5 / (1 + haste), fight.Seconds());
    }

    [Theory]
    [InlineData(0.2, false, 31.0 / 30.0)]
    [InlineData(0.2, true, 29.0 / 30.0)]
    public void Detonate_Takes_A_Fixed_Time_Whatever_Your_Haste(double haste, bool legendary, double busy)
    {
        var fight = StepFights.Ardeos(haste: haste, legendaries: legendary ? [Explosivo.ChestItemId] : null);

        fight.Cast<SearingBlaze>();
        fight.Set(Ardeos.Cinders, 100);
        var start = fight.Seconds();

        fight.Cast<Detonate>();

        AssertSeconds(start + busy, fight.Seconds());
    }

    [Theory]
    [InlineData(0.2)]
    public void Incinerate_Takes_A_1_5_Second_Cast_Over_1_Plus_Haste_Then_A_2_5_Second_Channel(double haste)
    {
        var fight = StepFights.Ardeos(haste: haste);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast<Incinerate>();

        using var check = new Checks(fight);
        check.Seconds(1.5 / (1 + haste), fight.CompletedAt("Incinerate"));
        check.Seconds(1.5 / (1 + haste) + 2.5, fight.Seconds());
    }
}
