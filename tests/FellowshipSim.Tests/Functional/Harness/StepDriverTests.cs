using FellowshipSim.Core.Heroes.Rime.Abilities;
using Xunit.Sdk;

namespace FellowshipSim.Tests.Functional;

public class StepDriverTests
{
    [Fact]
    public void An_Instant_Cast_Returns_When_The_Global_Cooldown_Ends()
    {
        var fight = StepFights.Rime();

        fight.Cast<ColdSnap>();

        using var check = new Checks(fight);
        check.Seconds(1.5, fight.Seconds());
        check.True(fight.IsFree);
    }

    [Fact]
    public void A_Cast_Longer_Than_The_Global_Cooldown_Returns_When_The_Cast_Ends()
    {
        var fight = StepFights.Rime();

        fight.Cast<BurstingIce>();

        using var check = new Checks(fight);
        check.Seconds(2.0, fight.Seconds());
        check.True(fight.IsFree);
    }

    [Fact]
    public void A_Refused_Cast_Throws_And_Does_Not_Move_The_Clock()
    {
        var fight = StepFights.Rime();

        var refusal = Assert.Throws<InvalidOperationException>(() => fight.Cast<GlacialBlast>());

        using var check = new Checks(fight);
        check.True(refusal.Message.Contains("Glacial Blast"), "the message names the ability");
        check.Equal(0.0, fight.Seconds());
    }

    [Fact]
    public void A_Cast_With_The_Hero_Busy_Gives_A_Warning_With_Its_Ability_And_Time()
    {
        var fight = StepFights.Rime();

        fight.Cast<ColdSnap>();
        Assert.Empty(fight.Warnings);

        fight.StartCast<FreezingTorrent>();
        fight.Wait(1.5);
        fight.TryCast<FrostBolt>();

        Assert.Equal("Frost Bolt starts at 3.000s during the channel of Freezing Torrent", Assert.Single(fight.Warnings));
    }

    [Fact]
    public void A_Refused_Cast_With_The_Hero_Busy_Gives_No_Warning()
    {
        var fight = StepFights.Rime();

        fight.StartCast<BurstingIce>();
        fight.Wait(0.5);

        Assert.False(fight.TryCast<ColdSnap>().Succeeded);
        Assert.Empty(fight.Warnings);
    }

    [Fact]
    public void Checks_Reports_Every_Failed_Check_With_Its_Expression_And_Time()
    {
        var fight = StepFights.Rime();
        var check = new Checks(fight);

        check.True(fight.Seconds() > 1);
        check.Equal(3, fight.Seconds());
        check.Equal(0, fight.Seconds());

        var failure = Assert.Throws<XunitException>(check.Dispose);
        Assert.Contains("2 check(s) failed", failure.Message);
        Assert.Contains("fight.Seconds() > 1 is false", failure.Message);
        Assert.Contains("fight.Seconds() is 0, expected 3", failure.Message);
        Assert.Contains("at 0.000s", failure.Message);
    }

    [Fact]
    public void A_Forced_Crit_Applies_To_That_Cast_Only()
    {
        var noCritScenario = StepFights.Rime();

        noCritScenario.Cast<FrostBolt>(crit: true);
        noCritScenario.Cast<FrostBolt>();

        var alwaysCritScenario = StepFights.Rime(crit: 1.0);

        alwaysCritScenario.Cast<FrostBolt>(crit: false);

        using var check = new Checks();
        check.True(noCritScenario.Damage<FrostBolt>()[0].IsCrit, "the forced bolt crits");
        check.False(noCritScenario.Damage<FrostBolt>()[1].IsCrit, "the next bolt is not forced");
        check.False(alwaysCritScenario.Damage<FrostBolt>().Single().IsCrit, "the bolt forced not to crit");
    }
}
