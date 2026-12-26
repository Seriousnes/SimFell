using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.Tests;

public class RankPlanTests
{
    private const double Deviation = 5;

    private static RankPlan Plan(RankingKind kind, int candidates, RankMeasure measure = RankMeasure.Dps) => RankPlan.Of(kind, measure, Deviation, candidates);

    [Theory]
    [InlineData(RankMeasure.Dps, 5, 0.2, 0.05)]
    [InlineData(RankMeasure.Ehrps, 5, 0.7, 0.4)]
    [InlineData(RankMeasure.Hps, 5, 0.5, 0.25)]
    public void Every_Hero_Count_And_Length_Has_At_Most_Three_Stages_Of_The_Fixed_Precisions(RankMeasure measure, double low, double medium, double high)
    {
        foreach (var hero in MeasuredFights.All.Where(f => f.Measure == measure).Select(f => f.Hero))
        {
            foreach (var seconds in new[] { 20.0, 60, 300, 1800 })
            {
                var settings = new SimSettings(1000, seconds, IncomingDamage: measure != RankMeasure.Dps);
                foreach (var kind in Enum.GetValues<RankingKind>())
                {
                    foreach (var candidates in new[] { 1, 5, 60, 500, 5000, 100_000 })
                    {
                        var stages = RankPlan.For(kind, hero, settings, candidates).Stages;
                        Assert.InRange(stages.Count, 1, 3);
                        Assert.Equal(new[] { low, medium, high }.TakeLast(stages.Count), stages.Select(s => s.TargetError));
                        Assert.Equal(RankPrecisions.All.TakeLast(stages.Count), stages.Select(s => s.Precision!.Value));
                        Assert.Equal(stages.OrderBy(s => s.FirstFights), stages);
                        Assert.All(stages, s => Assert.InRange(s.FirstFights, RankPrecisions.LeastFights, RankPrecisions.MostFights - 1));
                    }
                }
            }
        }
    }

    [Fact]
    public void A_Few_Candidates_Start_At_High_A_Middle_Count_At_Medium_And_Many_At_Low()
    {
        RankPrecision First(int candidates) => RankPlan.Of(RankingKind.Droptimizer, RankMeasure.Ehrps, 3, candidates).Stages[0].Precision!.Value;
        Assert.Equal(RankPrecision.High, RankPlan.Of(RankingKind.Droptimizer, RankMeasure.Ehrps, 2, 2).Stages[0].Precision);
        Assert.Equal(RankPrecision.Medium, First(10));
        Assert.Equal(RankPrecision.Low, First(5000));
    }

    [Theory]
    [InlineData("Rime", 60, RankPrecision.Low)]
    [InlineData("Helena", 3, RankPrecision.Low)]
    [InlineData("Helena", 5000, RankPrecision.Low)]
    [InlineData("Helena", 60, RankPrecision.Low)]
    [InlineData("Sylvie", 5, RankPrecision.Low)]
    [InlineData("Sylvie", 60, RankPrecision.Low)]
    [InlineData("Sylvie", 5000, RankPrecision.Low)]
    public void Droptimizer_Starts_Where_The_Expected_Cost_Is_Lowest(string hero, int candidates, RankPrecision first) =>
        Assert.Equal(first, RankPlan.For(RankingKind.Droptimizer, hero, new SimSettings(1000, 300), candidates).Stages[0].Precision);

    [Fact]
    public void Low_Precision_Has_The_Least_Fights_For_Most_Heroes_And_Those_Of_Its_Error_For_Xavian()
    {
        Assert.Equal(50, RankPlan.For(RankingKind.BestInBag, "Rime", new SimSettings(1000, 300), 5000).Stages[0].FirstFights);
        Assert.Equal(450, RankPlan.For(RankingKind.BestInBag, "Xavian", new SimSettings(1000, 300), 5000).Stages[0].FirstFights);
    }

    [Fact]
    public void Droptimizer_Keeps_Each_Possible_Gain_Up_To_Medium_Precision()
    {
        foreach (var candidates in new[] { 1, 5, 60, 500, 5000 })
        {
            var stages = Plan(RankingKind.Droptimizer, candidates).Stages;
            Assert.All(stages, s => Assert.Equal(s.Precision == RankPrecision.Low ? RankReach.Base : RankReach.Leader, s.SurvivorsReach));
            Assert.All(Plan(RankingKind.BestInBag, candidates).Stages, s => Assert.Equal(RankReach.Leader, s.SurvivorsReach));
        }
    }

    [Fact]
    public void A_Plan_Costs_At_Most_High_Precision_For_Every_Candidate()
    {
        foreach (var candidates in new[] { 1, 5, 60, 500, 5000 })
        {
            var plan = Plan(RankingKind.BestInBag, candidates);
            Assert.InRange(plan.ExpectedFights, 1, candidates * (long)plan.Stages[^1].FirstFights + plan.Stages[^1].WornBlock(candidates) + RankPlan.FightsLostAtAStagesEnd);
        }
    }

    [Theory]
    [InlineData(RankingKind.Droptimizer, 40)]
    [InlineData(RankingKind.BestInBag, 40)]
    [InlineData(RankingKind.Customizations, 5)]
    public void At_Most_500_Candidates_Go_On_From_Low_And_A_Few_From_Medium(RankingKind kind, int afterMedium) =>
        Assert.Equal([500, afterMedium, int.MaxValue], Plan(kind, 5000).Stages.Select(s => s.MostSurvivors));

    [Fact]
    public void A_Heros_Deviation_And_The_Fights_Length_Set_The_Fights_Of_A_Plan()
    {
        RankPlan Of(string hero, double seconds) => RankPlan.For(RankingKind.Droptimizer, hero, new SimSettings(1000, seconds), 60);
        Assert.True(Of("Ardeos", 300).ExpectedFights > Of("Rime", 300).ExpectedFights);
        Assert.True(Of("Rime", 60).ExpectedFights > Of("Rime", 300).ExpectedFights);
        Assert.Equal(24_050, Of("Xavian", 300).Stages.Single(s => s.Precision == RankPrecision.Medium).FirstFights);
    }
}
