using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;
using FellowshipSim.UI.Services;

namespace FellowshipSim.Tests;

public class ExpectedFightsTests
{
    private static RankFocus FocusOf(RankMeasure measure) => RankFocus.OfSaved(measure, null);

    [Fact]
    public void Every_Hero_Has_One_Measure_For_Each_Way_It_Ranks()
    {
        foreach (var hero in GameHeroData.Heroes)
        {
            foreach (var focus in new[] { true, false }.SelectMany(incoming => RankFocus.AllOf(hero.Role, incoming)).Distinct())
            {
                Assert.Single(MeasuredFights.All, f => f.Hero == hero.Name && f.Focus == focus);
            }
        }
        Assert.All(MeasuredFights.All, f => Assert.Contains(GameHeroData.Heroes, h => h.Name == f.Hero));
    }

    [Theory]
    [InlineData("Rime", RankMeasure.Dps, 533_350)]
    [InlineData("Helena", RankMeasure.Ehrps, 1_110_650)]
    public void Droptimizer_For_Every_Dungeon_Expects_The_Fights_Measured_Within_A_Fifth(string hero, RankMeasure measure, long measured)
    {
        var build = RankingFixture.Profile(hero).Build;
        var settings = new SimSettings(1000, 300);
        var drops = DropCandidates.For(build, DungeonRun.Default, GearItem.DungeonsOf(hero), null, 1, new Dictionary<Modifier, double>());
        var focus = RankFocus.AllOf(hero, settings).Single(f => f.Measure == measure);
        var expected = ExpectedFights.OfDroptimizer(build, settings, drops, focus);
        Assert.InRange((double)expected / measured, 0.8, 1.2);
        Assert.Equal(expected - 11_000, ExpectedFights.OfDroptimizer(build, settings with { TargetError = 0.1 }, drops, focus));
        Assert.Equal(expected - ExpectedFights.OfValues(MeasuredFights.Of(hero, focus), 300, 36),
            ExpectedFights.OfDroptimizer(build, settings, drops with { ChangesCapacity = false }, focus));
    }

    [Theory]
    [InlineData("Rime", RankMeasure.Dps, 60, 9.5)]
    [InlineData("Rime", RankMeasure.Dps, 90, 8.2)]
    [InlineData("Rime", RankMeasure.Dps, 300, 4.8)]
    [InlineData("Helena", RankMeasure.Ehrps, 10, 54.7)]
    [InlineData("Sylvie", RankMeasure.Hps, 1620, 8.8)]
    public void A_Heros_Deviation_Is_The_Measured_One_Of_The_Fights_Length(string hero, RankMeasure measure, double seconds, double percent) =>
        Assert.Equal(percent, MeasuredFights.Of(hero, FocusOf(measure)).DeviationPercentAt(seconds), 9);

    [Fact]
    public void The_Values_Expect_The_Worn_Builds_Fights_For_Their_Number_Too()
    {
        var measured = MeasuredFights.Of("Rime", FocusOf(RankMeasure.Dps));
        var stage = ModifierValues.StageFor("Rime", FocusOf(RankMeasure.Dps), 300, 36);
        Assert.Equal(36L * stage.FirstFights + stage.WornBlock(36), ExpectedFights.OfValues(measured, 300, 36));
        Assert.Equal(6.0, (double)stage.WornBlock(36) / stage.FirstFights, 0.05);
        Assert.Equal(0, ExpectedFights.OfValues(measured, 300, 0));
    }

    [Fact]
    public void A_Bag_Expects_The_Plan_Of_Its_Candidates_Or_The_Limit_The_Values_And_The_Full_Results()
    {
        var build = RankingFixture.Profile("Rime").Build;
        var settings = new SimSettings(1000, 300);
        foreach (var neck in GearItem.Of("Rime").Where(i => i.Kind == GearKind.Neck)) build.AddToBag(new BagItem(neck.Id, 8));
        BagSelection Selection() => BagPicks.Every.SelectionOf(build, 1);
        long Plan(int candidates) => RankPlan.For(RankingKind.BestInBag, "Rime", settings, candidates, FocusOf(RankMeasure.Dps)).ExpectedFights;
        Assert.Equal(Plan(16) + 11_000, ExpectedFights.OfBag(build, settings, Selection(), 18_000, FocusOf(RankMeasure.Dps)));
        Assert.Equal(Plan(5) + 6_000, ExpectedFights.OfBag(build, settings, Selection(), 5, FocusOf(RankMeasure.Dps)));

        var legendary = build.Gear.Single(p => GearItem.Find("Rime", p.ItemId)!.Legendary);
        var item = GearItem.Of("Rime").First(i => i.Kind == GearSlots.Kind(legendary.Slot) && !i.Legendary);
        build.AddToBag(new BagItem(item.Id, 8));
        var values = ExpectedFights.OfValues(MeasuredFights.Of("Rime", FocusOf(RankMeasure.Dps)), 300, ModifierValues.Changes(build).Count);
        Assert.Equal(values + Plan(5) + 6_000, ExpectedFights.OfBag(build, settings, Selection(), 5, FocusOf(RankMeasure.Dps)));
    }

    [Fact]
    public void A_Rime_Ranking_Of_33901_Fights_Expects_The_126_Seconds_Measured_On_4_Browser_Workers_Within_A_Fifth() =>
        Assert.InRange(CandidateLimits.Browser.Minutes("Rime", FocusOf(RankMeasure.Dps), 33_901, threads: 4, seconds: 300) * 60 / 126, 0.8, 1.2);

    [Theory]
    [InlineData("Sylvie", 40_012, 52.1)]
    [InlineData("Vigour", 39_712, 70.5)]
    public void A_Healers_Droptimizer_Run_Expects_The_Time_Measured_At_4_Threads_Within_A_Fifth(string hero, long fights, double seconds) =>
        Assert.InRange(CandidateLimits.Desktop.Minutes(hero, FocusOf(RankMeasure.Hps), fights, threads: 4, seconds: 300) * 60 / seconds, 0.8, 1.2);

    [Fact]
    public void The_Expected_Time_Is_5_Minutes_For_The_Limits_Low_Precision_At_8_Threads_And_300_Seconds()
    {
        var limits = CandidateLimits.Desktop;
        var fights = (long)limits.Ehrps * RankPrecisions.LeastFights;
        Assert.Equal(5, limits.Minutes("Helena", FocusOf(RankMeasure.Ehrps), fights, threads: 8, seconds: 300), 9);
        Assert.Equal(2.5, limits.Minutes("Helena", FocusOf(RankMeasure.Ehrps), fights, threads: 16, seconds: 300), 9);
        Assert.Equal(10, limits.Minutes("Helena", FocusOf(RankMeasure.Ehrps), fights, threads: 8, seconds: 600), 9);
        Assert.Equal(limits.Minutes("Rime", FocusOf(RankMeasure.Dps), 1000, 8, 300) * 2800 / 800, limits.Minutes("Ardeos", FocusOf(RankMeasure.Dps), 1000, 8, 300), 9);
    }
}
