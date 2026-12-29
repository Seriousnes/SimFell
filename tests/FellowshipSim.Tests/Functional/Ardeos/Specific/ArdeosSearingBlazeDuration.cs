using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Ardeos;
using FellowshipSim.Core.Heroes.Ardeos.Abilities;
using FellowshipSim.Core.Heroes.Ardeos.Talents;

namespace FellowshipSim.Tests.Functional;

public class ArdeosSearingBlazeDuration
{
    [Theory]
    [InlineData(10.0)]
    [InlineData(5.0)]
    public void Recasting_Searing_Blaze_Adds_30_Seconds_To_Its_Time_Left_Up_To_39(double leftAtRecast)
    {
        var fight = StepFights.Ardeos();

        fight.Cast<SearingBlaze>();
        fight.WaitUntil(fight.CompletedAt("Searing Blaze") + 30.0 - leftAtRecast);

        fight.Cast<SearingBlaze>();
        var end = fight.CompletedAt("Searing Blaze") + Math.Min(39.0, 30.0 + leftAtRecast);

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.HasDebuff("Searing Blaze"));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.HasDebuff("Searing Blaze"));
    }

    [Theory]
    [InlineData(6.0)]
    public void Incinerate_After_A_Recast_Brings_Searing_Blaze_Up_To_Its_Refreshed_Duration(double leftAtRecast)
    {
        var fight = StepFights.Ardeos();
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast<SearingBlaze>();
        fight.WaitUntil(fight.CompletedAt("Searing Blaze") + 30.0 - leftAtRecast);
        fight.Cast<SearingBlaze>();
        var maximum = Math.Min(39.0, 30.0 + leftAtRecast);

        fight.Cast<Incinerate>();
        var end = fight.DirectHits<Incinerate>().Last().Time.TotalSeconds + maximum;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.HasDebuff("Searing Blaze"));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.HasDebuff("Searing Blaze"));
    }

    [Theory]
    [InlineData(6.0)]
    public void Backdraft_Adds_1_5_Seconds_For_Each_Detonate_Past_The_Refreshed_Duration(double leftAtRecast)
    {
        var fight = StepFights.Ardeos(talents: [Backdraft.TalentId]);

        fight.Cast<SearingBlaze>();
        fight.WaitUntil(fight.CompletedAt("Searing Blaze") + 30.0 - leftAtRecast);
        fight.Cast<SearingBlaze>();
        var recastEnd = fight.CompletedAt("Searing Blaze") + 30.0 + leftAtRecast;

        for (var i = 0; i < 3; i++)
        {
            fight.Set(Ardeos.Cinders, 100);
            fight.Cast<Detonate>();
        }
        var end = recastEnd + 3 * 1.5;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.HasDebuff("Searing Blaze"));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.HasDebuff("Searing Blaze"));
    }

    [Fact]
    public void Recasting_Searing_Blaze_With_Agonizing_Blaze_Leaves_30_Seconds()
    {
        var fight = StepFights.Ardeos(talents: [AgonizingBlaze.TalentId]);

        fight.Cast<SearingBlaze>();
        fight.WaitUntil(20.0);
        fight.Cast<SearingBlaze>();
        var end = fight.CompletedAt("Searing Blaze") + 30.0;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.HasDebuff("Searing Blaze"));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.HasDebuff("Searing Blaze"));
    }
}
