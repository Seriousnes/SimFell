using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;
using FellowshipSim.UI.Services;

namespace FellowshipSim.Tests;

public class ExpectedFightsTests
{
    [Theory]
    [InlineData("Rime", RankMeasure.Dps, 300, 0.42 * 4.8)]
    [InlineData("Rime", RankMeasure.Dps, 60, 0.38 * 9.5)]
    [InlineData("Rime", RankMeasure.Dps, 180, 0.40 * 6.0)]
    [InlineData("Rime", RankMeasure.Dps, 30, 0.38 * 11.0)]
    [InlineData("Helena", RankMeasure.Ehrps, 300, 0.31 * 22.1)]
    [InlineData("Sylvie", RankMeasure.Hps, 600, 0.52 * 8.8)]
    public void The_Deviation_Of_A_Paired_Gain_Is_The_Measured_Share_Of_A_Fights(string hero, RankMeasure measure, double seconds, double percent) =>
        Assert.Equal(percent, MeasuredFights.Of(hero, measure).GainDeviationPercentAt(seconds), 9);

    [Fact]
    public void Every_Hero_Has_One_Measure_For_Each_Way_It_Ranks()
    {
        foreach (var hero in GameHeroData.Heroes)
        {
            foreach (var measure in new[] { true, false }.Select(incoming => RankOptions.MeasureFor(hero.Role, incoming)).Distinct())
            {
                Assert.Single(MeasuredFights.All, f => f.Hero == hero.Name && f.Measure == measure);
            }
        }
        Assert.All(MeasuredFights.All, f => Assert.Contains(GameHeroData.Heroes, h => h.Name == f.Hero));
    }

    [Theory]
    [InlineData("Rime", 49_201)]
    [InlineData("Mara", 151_701)]
    [InlineData("Helena", 110_201)]
    [InlineData("Sylvie", 164_101)]
    public void Droptimizer_For_Every_Dungeon_Expects_The_Fights_Measured_Within_A_Fifth(string hero, long measured)
    {
        var build = RankingFixture.Profile(hero).Build;
        var settings = new SimSettings(1000, 300);
        var drops = DropCandidates.For(build, DungeonRun.Default, GearItem.DungeonsOf(hero), null, 1, new Dictionary<Modifier, double>());
        var expected = ExpectedFights.OfDroptimizer(build, settings, drops);
        Assert.InRange((double)expected / measured, 0.8, 1.2);
        Assert.Equal(expected - 11_000, ExpectedFights.OfDroptimizer(build, settings with { TargetError = 0.1 }, drops));
        Assert.Equal(expected - ExpectedFights.OfValues(MeasuredFights.Of(hero, RankOptions.MeasureFor(hero, settings)), 300, 36),
            ExpectedFights.OfDroptimizer(build, settings, drops with { ChangesCapacity = false }));
    }

    [Theory]
    [InlineData("Rime", RankMeasure.Dps, 60, 9.5)]
    [InlineData("Rime", RankMeasure.Dps, 90, 8.2)]
    [InlineData("Rime", RankMeasure.Dps, 300, 4.8)]
    [InlineData("Helena", RankMeasure.Ehrps, 10, 54.7)]
    [InlineData("Sylvie", RankMeasure.Hps, 1620, 8.8)]
    public void A_Heros_Deviation_Is_The_Measured_One_Of_The_Fights_Length(string hero, RankMeasure measure, double seconds, double percent) =>
        Assert.Equal(percent, MeasuredFights.Of(hero, measure).DeviationPercentAt(seconds), 9);

    [Theory]
    [InlineData("Rime", 27_669)]
    [InlineData("Helena", 42_535)]
    public void A_Customization_Round_Expects_The_Mean_Fights_Of_The_Rounds_Measured_Within_A_Fifth(string hero, long measured)
    {
        var expected = ExpectedFights.OfCustomizationRound(RankingFixture.Profile(hero).Build, new SimSettings(1000, 300), CustomizationOptions.Every);
        Assert.InRange((double)expected / measured, 0.8, 1.2);
    }

    [Fact]
    public void A_Bag_Expects_The_Plan_Of_Its_Candidates_Or_The_Limit_The_Values_And_The_Full_Results()
    {
        var build = RankingFixture.Profile("Rime").Build;
        var settings = new SimSettings(1000, 300);
        foreach (var neck in GearItem.Of("Rime").Where(i => i.Kind == GearKind.Neck)) build.AddToBag(new BagItem(neck.Id, 8));
        BagSelection Selection() => BagPicks.Every.SelectionOf(build, 1);
        long Plan(int candidates) => RankPlan.For(RankingKind.BestInBag, "Rime", settings, candidates).ExpectedFights;
        Assert.Equal(Plan(16) + 11_000, ExpectedFights.OfBag(build, settings, Selection(), 18_000));
        Assert.Equal(Plan(5) + 6_000, ExpectedFights.OfBag(build, settings, Selection(), 5));

        var legendary = build.Gear.Single(p => GearItem.Find("Rime", p.ItemId)!.Legendary);
        var item = GearItem.Of("Rime").First(i => i.Kind == GearSlots.Kind(legendary.Slot) && !i.Legendary);
        build.AddToBag(new BagItem(item.Id, 8));
        var values = ExpectedFights.OfValues(MeasuredFights.Of("Rime", RankMeasure.Dps), 300, ModifierValues.Changes(build).Count);
        Assert.Equal(values + Plan(5) + 6_000, ExpectedFights.OfBag(build, settings, Selection(), 5));
    }

    [Fact]
    public void Droptimizer_For_Rimes_Offered_Dungeons_Expects_The_126_Seconds_Measured_On_4_Browser_Workers_Within_A_Fifth()
    {
        var build = RankingFixture.Profile("Rime").Build;
        var settings = new SimSettings(1000, 300);
        var drops = DropCandidates.For(build, DungeonRun.Default, DungeonRun.Default.OfferedTo("Rime"), null, 1, new Dictionary<Modifier, double>());
        Assert.Equal(59, drops.Rows.Count);
        var fights = ExpectedFights.OfDroptimizer(build, settings, drops);
        Assert.InRange(CandidateLimits.Browser.Minutes("Rime", RankMeasure.Dps, fights, threads: 4, seconds: 300) * 60 / 126, 0.8, 1.2);
    }

    [Theory]
    [InlineData("Sylvie", 40_012, 52.1)]
    [InlineData("Vigour", 39_712, 70.5)]
    public void A_Healers_Droptimizer_Run_Expects_The_Time_Measured_At_4_Threads_Within_A_Fifth(string hero, long fights, double seconds) =>
        Assert.InRange(CandidateLimits.Desktop.Minutes(hero, RankMeasure.Hps, fights, threads: 4, seconds: 300) * 60 / seconds, 0.8, 1.2);

    [Fact]
    public void The_Expected_Time_Is_10_Minutes_For_The_Limits_First_Stage_At_8_Threads_And_300_Seconds()
    {
        var limits = CandidateLimits.Desktop;
        var fights = (long)limits.Ehrps * RankSims.ChunkFights;
        Assert.Equal(10, limits.Minutes("Helena", RankMeasure.Ehrps, fights, threads: 8, seconds: 300), 9);
        Assert.Equal(5, limits.Minutes("Helena", RankMeasure.Ehrps, fights, threads: 16, seconds: 300), 9);
        Assert.Equal(20, limits.Minutes("Helena", RankMeasure.Ehrps, fights, threads: 8, seconds: 600), 9);
        Assert.Equal(limits.Minutes("Rime", RankMeasure.Dps, 1000, 8, 300) * 2800 / 800, limits.Minutes("Ardeos", RankMeasure.Dps, 1000, 8, 300), 9);
    }
}
