using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.Tests;

public class RankPlanTests
{
    private const double GainDeviation = 2;

    private static RankPlan Plan(RankingKind kind, int candidates, RankMeasure measure = RankMeasure.Dps) => RankPlan.Of(kind, measure, GainDeviation, candidates);

    private static IEnumerable<double> Errors(RankPlan plan) => plan.Stages.Select(s => s.TargetError);

    [Fact]
    public void A_Small_Count_Of_Drops_Starts_At_The_Gains_Error_And_A_Middle_Count_Has_A_Coarser_Stage_First()
    {
        Assert.Equal([0.7, 0.4], Errors(RankPlan.For(RankingKind.Droptimizer, "Helena", new SimSettings(1000, 300), 5)));
        Assert.Equal([1.6, 0.7, 0.4], Errors(RankPlan.For(RankingKind.Droptimizer, "Helena", new SimSettings(1000, 300), 60)));
        Assert.Equal(0.2, RankPlan.For(RankingKind.Droptimizer, "Rime", new SimSettings(1000, 300), 1).Stages[0].TargetError);
        Assert.Equal(0.4, RankPlan.For(RankingKind.Droptimizer, "Rime", new SimSettings(1000, 300), 60).Stages[0].TargetError);
    }

    [Fact]
    public void A_Large_Count_Starts_With_The_Fewest_Fights()
    {
        var first = Plan(RankingKind.BestInBag, 18_000).Stages[0];
        Assert.Equal(RankSims.ChunkFights, first.FirstFights);
        Assert.Equal(0.4, first.TargetError);
        Assert.Equal(500, first.MostSurvivors);
    }

    [Theory]
    [InlineData(RankMeasure.Dps, 0.2, 0.05)]
    [InlineData(RankMeasure.Ehrps, 0.7, 0.4)]
    [InlineData(RankMeasure.Hps, 0.5, 0.25)]
    public void Droptimizer_Keeps_Each_Possible_Gain_Up_To_The_Gains_Error_And_Every_Plan_Ends_At_The_Final_Error(RankMeasure measure, double gain, double final)
    {
        foreach (var candidates in new[] { 1, 5, 60, 500, 5000 })
        {
            foreach (var kind in Enum.GetValues<RankingKind>())
            {
                var plan = RankPlan.Of(kind, measure, 8, candidates);
                Assert.Equal(final, plan.Stages[^1].TargetError);
                Assert.Equal(plan.Stages.OrderByDescending(s => s.TargetError), plan.Stages);
                Assert.Equal(plan.Stages.OrderBy(s => s.FirstFights), plan.Stages);
                if (kind == RankingKind.Droptimizer) Assert.Contains(plan.Stages, s => s.TargetError == gain);
                Assert.All(plan.Stages, s => Assert.Equal(kind == RankingKind.Droptimizer && s.TargetError > gain ? RankReach.Base : RankReach.Leader, s.SurvivorsReach));
            }
        }
    }

    [Fact]
    public void A_Plan_Costs_At_Most_The_Last_Stage_For_Every_Candidate()
    {
        foreach (var candidates in new[] { 1, 5, 60, 500, 5000 })
        {
            var plan = Plan(RankingKind.BestInBag, candidates);
            Assert.InRange(plan.ExpectedFights, 1, (candidates + 1L) * plan.Stages[^1].FirstFights + RankPlan.FightsLostAtAStagesEnd);
        }
    }

    [Fact]
    public void At_Most_Five_Customizations_Go_On_From_The_Gains_Error()
    {
        var stages = Plan(RankingKind.Customizations, 100).Stages;
        Assert.All(stages.SkipLast(1).Where(s => s.TargetError <= 0.2), s => Assert.Equal(5, s.MostSurvivors));
        Assert.All(stages.Where(s => s.TargetError > 0.2), s => Assert.Equal(500, s.MostSurvivors));
    }

    [Fact]
    public void A_Heros_Deviation_And_The_Fights_Length_Set_The_Fights_Of_A_Plan()
    {
        var rime = RankPlan.For(RankingKind.Droptimizer, "Rime", new SimSettings(1000, 300), 60);
        var ardeos = RankPlan.For(RankingKind.Droptimizer, "Ardeos", new SimSettings(1000, 300), 60);
        var xavian = RankPlan.For(RankingKind.Droptimizer, "Xavian", new SimSettings(1000, 300), 60);
        Assert.True(ardeos.ExpectedFights > rime.ExpectedFights);
        Assert.Equal(6000, xavian.Stages.Single(s => s.TargetError == 0.7).FirstFights);
        Assert.Equal(20_000, xavian.Stages[^1].FirstFights);
        Assert.True(RankPlan.For(RankingKind.Droptimizer, "Rime", new SimSettings(1000, 60), 60).ExpectedFights > rime.ExpectedFights);
    }
}
