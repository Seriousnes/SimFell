using FellowshipSim.Core.Heroes.Elarion.Abilities;
using FellowshipSim.Core.Heroes.Elarion.Talents;

namespace FellowshipSim.Tests.Functional;

public class ElarionHasteBreakpoints
{
    [Theory]
    [InlineData(0.0)]
    [InlineData(0.499)]
    [InlineData(0.51)]
    public void Starfall_Volley_Strikes_On_Cast_And_Once_Per_Full_Hasted_Second_Of_8(double haste)
    {
        var tick = 1.0 / (1 + haste);
        var hits = 1 + FullTicks(8.0, tick);
        var fight = StepFights.Elarion(haste: haste);

        fight.Cast<StarfallVolley>();
        fight.Wait(12.0);

        Assert.Equal(hits, fight.Damage<StarfallVolley>().Count);
    }

    [Fact]
    public void Starfall_Volley_Keeps_The_Haste_It_Was_Cast_With()
    {
        var tick = 1.0 / (1 + 0.21 + 0.3);
        var hits = 1 + FullTicks(8.0, tick);
        var fight = StepFights.Elarion(haste: 0.21);

        fight.Cast<SkystridersGrace>();
        fight.WaitUntil(16.0);
        fight.Cast<StarfallVolley>();
        fight.Wait(12.0);

        Assert.Equal(hits, fight.Damage<StarfallVolley>().Count);
    }

    [Theory]
    [InlineData(false, 0.0)]
    [InlineData(true, 0.73)]
    public void Heartseeker_Barrage_Fires_An_Arrow_Per_Full_Tick_And_Never_A_Partial_One(bool fusillade, double haste)
    {
        var channel = fusillade ? 2.5 : 2.0;
        var tick = 0.2 / (1 + haste);
        var arrows = FullTicks(channel, tick);
        var fight = StepFights.Elarion(haste: haste, talents: fusillade ? [Fusillade.TalentId] : []);

        fight.Cast<HeartseekerBarrage>();
        fight.Wait(1.0);

        Assert.Equal(arrows, fight.Damage<HeartseekerBarrage>().Count);
    }

    [Theory]
    [InlineData(0.10)]
    [InlineData(0.14)]
    public void Skystriders_Supremacy_Empowers_The_Multishots_Started_In_4_Seconds(double haste)
    {
        var gcd = 1.5 / (1 + haste);
        var empowered = 1 + FullTicks(4.0, gcd);
        var fight = StepFights.Elarion(haste: haste);

        fight.Cast<SkystridersSupremacy>();
        for (var i = 0; i < empowered; i++) fight.Cast<Multishot>();
        var empoweredArrows = fight.Damage<Multishot>().Count;
        fight.Cast<Multishot>();
        var nextArrows = fight.Damage<Multishot>().Count - empoweredArrows;

        using var check = new Checks(fight);
        check.Equal(3 * empowered, empoweredArrows);
        check.Equal(1, nextArrows);
    }
}
