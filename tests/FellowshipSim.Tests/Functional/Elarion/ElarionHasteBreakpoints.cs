using FellowshipSim.Core.Heroes.Elarion.Abilities;
using FellowshipSim.Core.Heroes.Elarion.Talents;

namespace FellowshipSim.Tests.Functional;

public class ElarionHasteBreakpoints
{
    [Theory]
    [InlineData(0.0, 8)]
    [InlineData(0.499, 12)]
    [InlineData(0.51, 13)]
    [InlineData(0.503, 13)]
    public void Starfall_Volley_Has_One_Arrow_Per_Enemy_In_Each_Hasted_Second_Of_8_And_In_The_Part_Left_At_The_End(double haste, int arrows)
    {
        var fight = StepFights.Elarion(enemies: 3, haste: haste);

        fight.Cast<StarfallVolley>();
        fight.Wait(12.0);

        var perEnemy = fight.Damage<StarfallVolley>().GroupBy(hit => hit.Target).Select(hits => hits.Count()).ToList();
        Assert.Equal([arrows, arrows, arrows], perEnemy);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    public void Starfall_Volley_Arrows_Fall_At_A_Random_Time_Of_Each_Period_After_0_2_Of_The_First(double haste)
    {
        var period = 1.0 / (1 + haste);
        var fight = StepFights.Elarion(enemies: 12, haste: haste);

        fight.Cast<StarfallVolley>();
        var start = fight.CompletedAt("Starfall Volley");
        fight.Wait(12.0);

        var times = fight.Damage<StarfallVolley>().Select(hit => hit.Time.TotalSeconds - start).ToList();
        using var check = new Checks(fight);
        check.True(times.Min() >= 0.2 * period - 0.001, "the first arrow is 0.2 periods after the cast");
        check.True(times.Max() <= 8.0, "the last arrow is in the 8 seconds");
        check.True(times.Distinct().Count() > times.Count / 2, "each enemy's arrow has its own time");
        for (var index = 0; index < 8; index++)
            check.Equal(12, times.Count(time => time >= index * period && time < (index + 1) * period), what: $"arrows in period {index + 1}");
    }

    [Fact]
    public void Starfall_Volley_Keeps_The_Haste_It_Was_Cast_With()
    {
        var fight = StepFights.Elarion(haste: 0.21);

        fight.Cast<SkystridersGrace>();
        fight.WaitUntil(16.0);
        fight.Cast<StarfallVolley>();
        fight.Wait(12.0);

        Assert.Equal(13, fight.Damage<StarfallVolley>().Count);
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
        var fight = StepFights.Elarion(haste: haste).WithMultishotCharges();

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
