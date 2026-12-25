using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;
using FellowshipSim.UI.Services;

namespace FellowshipSim.Tests;

public class ExpectedFightsTests
{
    [Theory]
    [InlineData(RankMeasure.Dps, 100, 2500, 38_500)]
    [InlineData(RankMeasure.Ehrps, 900, 3800, 11_700)]
    [InlineData(RankMeasure.Hps, 1000, 3700, 14_800)]
    public void A_Candidates_Fights_Come_From_The_Stages_Error_And_The_Measures_Deviation(RankMeasure measure, long first, long second, long third) =>
        Assert.Equal([first, second, third], RankOptions.StagesFor(measure).Select(s => ExpectedFights.OfCandidate(s, measure)));

    [Theory]
    [InlineData("Rime", 262_000)]
    [InlineData("Helena", 727_000)]
    [InlineData("Sylvie", 834_000)]
    public void Droptimizer_For_Every_Dungeon_Expects_Two_Thirds_To_One_And_A_Half_Of_The_Fights_Measured(string hero, long measured)
    {
        var build = RankingFixture.Profile(hero).Build;
        var settings = new SimSettings(1000, 300);
        var drops = DropCandidates.For(build, GearItem.DungeonsOf(hero), null, 1, new Dictionary<Modifier, double>());
        var expected = ExpectedFights.OfDroptimizer(build, settings, drops);
        Assert.InRange(expected, measured * 2 / 3, measured * 3 / 2);
        Assert.Equal(expected - 11_000, ExpectedFights.OfDroptimizer(build, settings with { TargetError = 0.1 }, drops));
        Assert.Equal(expected - 37 * ExpectedFights.OfCandidate(ModifierValues.StageFor(DroptimizerRun.OptionsFor(hero, settings).Measure), DroptimizerRun.OptionsFor(hero, settings).Measure),
            ExpectedFights.OfDroptimizer(build, settings, drops with { ChangesCapacity = false }));
    }

    [Fact]
    public void The_Expected_Time_Is_10_Minutes_For_The_Limits_First_Stage_At_8_Threads_And_300_Seconds()
    {
        var limits = CandidateLimits.Desktop;
        var fights = limits.Hps * ExpectedFights.OfCandidate(RankOptions.HpsStages[0], RankMeasure.Hps);
        Assert.Equal(10, limits.Minutes(RankMeasure.Hps, fights, threads: 8, seconds: 300), 9);
        Assert.Equal(5, limits.Minutes(RankMeasure.Hps, fights, threads: 16, seconds: 300), 9);
        Assert.Equal(20, limits.Minutes(RankMeasure.Hps, fights, threads: 8, seconds: 600), 9);
    }
}
