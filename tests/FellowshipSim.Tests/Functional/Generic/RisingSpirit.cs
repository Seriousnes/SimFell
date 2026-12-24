using FellowshipSim.Core.Domain;

namespace FellowshipSim.Tests.Functional;

public class RisingSpirit
{
    [Theory]
    [InlineData("Rime", "Glacial Blast")]
    public void Rising_Spirit_Stops_At_10_Stacks(string hero, string spender)
    {
        var fight = StepFights.Of(hero);
        var procs = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? true : null);
        var plainMainStat = fight.MainStat();
        fight.FillResources();
        fight.Apply(Hero.RisingSpirit, stacks: 10);

        fight.Cast(spender);
        fight.Wait(0.5);

        using var check = new Checks(fight);
        check.True(procs.ChancesOf(Hero.SpiritRefundProc).Count > 0, "a Spirit Refund");
        check.Equal(10, fight.Stacks(Hero.RisingSpirit));
        check.Ratio(1.5, fight.MainStat() / plainMainStat);
    }

    [Theory]
    [InlineData("Rime")]
    public void Rising_Spirit_Lasts_10_Seconds(string hero)
    {
        var fight = StepFights.Of(hero);

        fight.Apply(Hero.RisingSpirit);

        fight.WaitUntil(10 - 0.1);
        Assert.True(fight.Has(Hero.RisingSpirit));
        fight.WaitUntil(10 + 0.1);
        Assert.False(fight.Has(Hero.RisingSpirit));
    }

    [Theory]
    [InlineData("Rime", "Glacial Blast")]
    public void A_Further_Spirit_Refund_Adds_2_Seconds_To_Rising_Spirit(string hero, string spender)
    {
        var fight = StepFights.Of(hero);
        fight.ForceProcs(key => key == Hero.SpiritRefundProc ? true : null);
        fight.Apply(Hero.RisingSpirit);

        fight.WaitUntil(4);
        fight.FillResources();
        fight.Cast(spender);

        using var check = new Checks(fight);
        fight.WaitUntil(12 - 0.1);
        check.Equal(2, fight.Stacks(Hero.RisingSpirit));
        fight.WaitUntil(12 + 0.1);
        check.False(fight.Has(Hero.RisingSpirit));
    }
}
