using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Xavian;
using FellowshipSim.Core.Heroes.Xavian.Abilities;

namespace FellowshipSim.Tests.Functional;

public class SpiritRefund
{
    private const double MissAt17 = 0.9551357;
    private const double MissAt20 = 0.9381754;

    private static StepDriver RimeWithMissedRefunds(out ForcedProcs procs, int[]? legendaries = null)
    {
        var fight = StepFights.Rime(spirit: 0.2, legendaries: legendaries);
        procs = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? false : null);
        return fight;
    }

    private static void Spend(StepDriver fight)
    {
        fight.FillResources();
        fight.CastWhenReady("Glacial Blast");
    }

    private static void Same(double[] expected, IEnumerable<double> rolled) =>
        Assert.Equal(expected, rolled, (left, right) => Math.Abs(left - right) < 1e-6);

    [Fact]
    public void Brilliant_Flashs_Chance_Is_Spirit_At_The_Row_Of_20_Percent()
    {
        var fight = StepFights.Of("Xavian", spirit: 0.2);
        var procs = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? false : null);
        ((Xavian)fight.Hero).GrantSwiftReprieval(fight.Context);

        fight.Cast<BrilliantFlash>();

        Same([1 - MissAt20], procs.ChancesOf(Hero.SpiritRefundProc));
    }

    [Fact]
    public void The_Nth_Roll_Misses_By_The_Nth_Power_Of_The_Row_Of_Spirit_Over_1_Plus_Spirit_By_HeroUtils_RollForSpiritProc()
    {
        var fight = RimeWithMissedRefunds(out var procs);

        Spend(fight);
        Spend(fight);

        Same([1 - MissAt17, 1 - MissAt17 * MissAt17], procs.ChancesOf(Hero.SpiritRefundProc));
    }

    [Fact]
    public void Each_Fight_Starts_The_Stream_Again()
    {
        var fight = RimeWithMissedRefunds(out var procs);

        Spend(fight);
        fight.Hero.ResetForIteration();
        Spend(fight);

        Same([1 - MissAt17, 1 - MissAt17], procs.ChancesOf(Hero.SpiritRefundProc));
    }

    [Fact]
    public void A_Guaranteed_Refund_Has_No_Roll_And_Leaves_The_Stream_As_It_Is_By_HeroUtils_RollForSpiritProc()
    {
        var fight = RimeWithMissedRefunds(out var procs, [UndulatingSpirit.ChestItemId]);

        Spend(fight);
        fight.Apply(UndulatingSpirit.Buff);
        Spend(fight);
        Assert.Single(procs.ChancesOf(Hero.SpiritRefundProc));
        Spend(fight);

        Same([1 - MissAt17, 1 - MissAt17 * MissAt17], procs.ChancesOf(Hero.SpiritRefundProc));
    }

    [Theory]
    [InlineData("Rime", "Glacial Blast", 2)]
    [InlineData("Ardeos", "Detonate", 1)]
    [InlineData("Elarion", "Highwind Arrow", 1)]
    [InlineData("Gunde", "Rupture", 1)]
    [InlineData("Mara", "Queen's Fang", 1)]
    [InlineData("Tariq", "Skull Crusher", 1)]
    public void A_Spirit_Refund_Gives_A_Rising_Spirit_Stack_And_Spirit_Points(string hero, string spender, int spiritPoints)
    {
        var fight = StepFights.Of(hero);
        fight.ForceProcs(key => key == Hero.SpiritRefundProc ? true : null);
        fight.FillResources();
        fight.Set(Hero.SpiritPoints, 0);

        fight.Cast(spender);
        fight.Wait(0.5);

        using var check = new Checks(fight);
        check.Equal(1, fight.Stacks(Hero.RisingSpirit));
        check.Equal(spiritPoints, fight.Amount(Hero.SpiritPoints));
    }

    [Theory]
    [InlineData("Rime", "Glacial Blast", "Winter Orbs")]
    public void A_Spirit_Refund_Gives_The_Spent_Resource_Back(string hero, string spender, string resource)
    {
        var fight = StepFights.Of(hero);
        fight.ForceProcs(key => key == Hero.SpiritRefundProc ? true : null);
        fight.FillResources();
        var full = fight.Amount(resource);

        fight.Cast(spender);
        fight.Wait(0.5);

        using var check = new Checks(fight);
        check.True(fight.Spends(resource).Count > 0, $"{spender} spent {resource}");
        check.Equal(full, fight.Amount(resource));
    }

    [Fact]
    public void A_Spirit_Refund_Gives_Elarion_The_Spent_Focus_Back()
    {
        var fight = StepFights.Of("Elarion");
        fight.ForceProcs(key => key == Hero.SpiritRefundProc ? true : null);
        fight.Set(fight.Resource("Focus"), 30);

        fight.Cast("Highwind Arrow");
        fight.Wait(0.5);

        Assert.Equal(30 + 5.0 * fight.Seconds(), fight.Amount("Focus"), 1e-9);
    }
}
