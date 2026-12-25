using System.Text.Json;
using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.Tests;

public class RankRunTests
{
    private const double Deviation = 10;

    private static readonly RankStage First = new(TargetError: 100, MostFights: 100, MostSurvivors: int.MaxValue);

    private static readonly RankStage Second = new(TargetError: 0, MostFights: 200, MostSurvivors: int.MaxValue);

    private static RankRequest Request(int candidates, IReadOnlyList<RankStage> stages, RankMeasure measure = RankMeasure.Dps) =>
        new(new SimcProfile(new CharacterBuild { Hero = "Rime" }, ""), new SimSettings(10, 60),
            [.. Enumerable.Range(1, candidates).Select(i => new RankCandidate(i * 10, new BuildChange()))], new RankOptions(stages, measure, FullResults: 2));

    private static TargetErrorMoments Fights(double mean, long count = 100, double deviation = Deviation) =>
        new DpsMoments(count, mean, deviation * deviation * count);

    private static void EndStage(RankRun run, params double[] means)
    {
        while (run.Take(1) is { Count: > 0 } batch) run.Add([.. batch.Select(w => new RankWorkResult(w.Index, Fights(means[w.Index], run.Stage * 100)))]);
        run.EndStage();
    }

    private static async Task<RankResult> FinishAsync(RankRun run, List<SimcProfile>? simmed = null)
    {
        var result = JsonSerializer.Deserialize<SimResult>(
            await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "main_sim_result.json")), JsonSerializerOptions.Web)!;
        return await run.FinishAsync((profile, _) =>
        {
            simmed?.Add(profile);
            return Task.FromResult(result);
        }, null);
    }

    [Fact]
    public async Task A_Candidate_Stays_When_Its_Mean_Plus_Its_Margin_Reaches_The_Leaders_Less_Its_Margin()
    {
        var margin = Fights(1000).Fights.Margin;
        var run = new RankRun(Request(3, [First, Second]));
        EndStage(run, 900, 1000, 1000 - 2 * margin + 0.01, 1000 - 2 * margin - 0.01);

        Assert.Equal(2, run.Stage);
        Assert.Equal([null, 10, 20], run.Take(1).Concat(run.Take(1)).Concat(run.Take(1)).Select(w => w.Candidate?.Id));
        run = new RankRun(Request(3, [First]));
        EndStage(run, 900, 1000, 1000 - 2 * margin + 0.01, 1000 - 2 * margin - 0.01);
        var result = await FinishAsync(run);
        Assert.Equal(new RankStageReport(3, 2, false, 400), Assert.Single(result.Stages));
        Assert.Equal([10, 20, 30], result.Rows.Select(r => r.CandidateId));
        Assert.Equal(new RankRow(null, 900, margin, 100, 1), result.Base);
    }

    [Fact]
    public async Task The_Survivor_Limit_Keeps_The_Best_And_The_Base_Is_Outside_It()
    {
        var run = new RankRun(Request(4, [First with { MostSurvivors = 2 }, Second]));
        EndStage(run, 999, 1000, 1003, 1001, 1002);
        EndStage(run, 999, 1000, 1003, 1001, 1004);
        var simmed = new List<SimcProfile>();
        var result = await FinishAsync(run, simmed);

        Assert.Equal([new RankStageReport(4, 2, true, 500), new RankStageReport(2, 2, false, 300)], result.Stages);
        Assert.Equal([40, 20, 30, 10], result.Rows.Select(r => r.CandidateId));
        Assert.Equal([2, 2, 1, 1], result.Rows.Select(r => r.LastStage));
        Assert.Equal(2, result.Base.LastStage);
        Assert.Equal([null, 40, 20], result.Results.Select(r => r.CandidateId));
        Assert.Equal(3, simmed.Count);
    }

    [Fact]
    public async Task The_Survivor_Limit_Is_Not_Reached_When_The_Rule_Keeps_As_Many()
    {
        var run = new RankRun(Request(2, [First with { MostSurvivors = 1 }]));
        EndStage(run, 1000, 1000, 500);
        Assert.False((await FinishAsync(run)).Stages[0].SurvivorLimitReached);
    }

    [Fact]
    public async Task Ehrps_Ranks_Lower_First()
    {
        var margin = Fights(1000).Fights.Margin;
        var run = new RankRun(Request(3, [First], RankMeasure.Ehrps));
        EndStage(run, 1100, 1000 + 2 * margin + 0.01, 1000 + 2 * margin - 0.01, 1000);
        var result = await FinishAsync(run);
        Assert.Equal([30, 20, 10], result.Rows.Select(r => r.CandidateId));
        Assert.Equal(2, result.Stages[0].Survivors);
    }

    [Fact]
    public async Task A_Candidate_Equal_To_The_Base_Survives_With_The_Bases_Numbers()
    {
        var run = new RankRun(Request(1, [First]));
        EndStage(run, 1000, 1000);
        var result = await FinishAsync(run);
        Assert.Equal(1, result.Stages[0].Survivors);
        Assert.Equal(result.Base with { CandidateId = 10 }, Assert.Single(result.Rows));
    }

    [Fact]
    public async Task No_Survivor_Ends_The_Stages()
    {
        var run = new RankRun(Request(2, [First, Second]));
        EndStage(run, 1000, 500, 600);
        Assert.True(run.StagesDone);
        var result = await FinishAsync(run);
        Assert.Single(result.Stages);
        Assert.Equal([20, 10], result.Rows.Select(r => r.CandidateId));
    }

    [Fact]
    public void A_Candidate_Runs_Until_Its_Target_Error_Or_The_Most_Fights()
    {
        var stage = new RankStage(TargetError: 1, MostFights: 300, MostSurvivors: 1);
        Assert.False(stage.Ends(default));
        Assert.True(stage.Ends(Fights(1000, deviation: 50)));
        Assert.False(stage.Ends(Fights(1000, deviation: 100)));
        Assert.True(stage.Ends(Fights(1000, count: 300, deviation: 100)));

        var run = new RankRun(Request(0, [stage]));
        var work = Assert.Single(run.Take(1));
        Assert.Equal(1, work.MostChunks);
        run.Add([new RankWorkResult(0, Fights(1000, deviation: 100))]);
        Assert.Throws<InvalidOperationException>(run.EndStage);
        work = Assert.Single(run.Take(1));
        Assert.Equal(100, work.Moments.Fights.Count);
        Assert.Equal(2, work.MostChunks);
        Assert.Equal(new RankProgress(1, 1, 100, 300 + 10), run.Progress);
    }

    [Fact]
    public void A_Batch_Is_At_Most_A_Runners_Share_And_Four_Chunks()
    {
        var run = new RankRun(Request(9, [First]));
        Assert.Equal(4, run.Take(1).Count);
        Assert.Equal(2, run.Take(4).Count);
        Assert.Equal(4, run.Take(1).Count);
        Assert.Empty(run.Take(1));
    }

    [Fact]
    public void Repeated_Ids_And_No_Stage_Are_Refused()
    {
        var request = Request(1, [First]);
        Assert.Throws<SimEngineException>(() => new RankRun(request with { Candidates = [request.Candidates[0], request.Candidates[0]] }));
        Assert.Throws<SimEngineException>(() => new RankRun(Request(1, [])));
    }
}
