using System.Text.Json;
using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.Tests;

public class RankRunTests
{
    private const double FightDeviation = 50;

    private const double GainDeviation = 10;

    private static readonly RankStage First = new(TargetError: 0, MostFights: 100, MostSurvivors: int.MaxValue);

    private static readonly RankStage Second = new(TargetError: 0, MostFights: 200, MostSurvivors: int.MaxValue);

    private static RankRequest Request(int candidates, IReadOnlyList<RankStage> stages, RankMeasure measure = RankMeasure.Dps) =>
        new(new SimcProfile(new CharacterBuild { Hero = "Rime" }, ""), new SimSettings(10, 60),
            [.. Enumerable.Range(1, candidates).Select(i => new RankCandidate(i * 10, new BuildChange()))], new RankOptions(stages, measure, FullResults: 2));

    private static double Alternating(int fight) => fight % 2 == 0 ? 1 : -1;

    private static double OfItsOwn(int index, int fight) => (index % 4) switch
    {
        0 => 0,
        1 => Alternating(fight / 2),
        2 => fight < 50 ? 1 : -1,
        _ => Alternating(fight / 2) * Alternating(fight),
    };

    private static RankChunk Chunk(int index, double mean, double deviation = GainDeviation) =>
        new([.. Enumerable.Range(0, 100).Select(f => mean + FightDeviation * Alternating(f) + deviation * OfItsOwn(index, f))]);

    private static RankWorkResult Result(RankWork work, double mean, double deviation = GainDeviation) =>
        new(work.Index, work.FirstChunk, [.. Enumerable.Repeat(Chunk(work.Index, mean, deviation), work.Chunks)]);

    private static void EndRound(RankRun run, params double[] means)
    {
        while (run.Take(1) is { Count: > 0 } batch) run.Add([.. batch.Select(w => Result(w, means[w.Index]))]);
        run.EndRound();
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

    private static double ClearlyBehind(int candidates, int stages, double variance) =>
        RankRun.ClearErrors(candidates, stages) * Math.Sqrt((variance + FightDeviation * FightDeviation / 100) / 100);

    [Fact]
    public async Task A_Row_Has_The_Margin_Of_Its_Paired_Difference_From_The_Base_And_From_The_Best()
    {
        var run = new RankRun(Request(2, [First]));
        EndRound(run, 1000, 1100, 1050);
        var result = await FinishAsync(run);

        var ofOne = 1.96 * Math.Sqrt((10 * 10 + 50 * 50 / 100.0) / 100);
        var ofTwo = 1.96 * Math.Sqrt((2 * 10 * 10 + 50 * 50 / 100.0) / 100);
        Assert.Equal([1100, 1050], result.Rows.Select(r => r.Mean));
        Assert.All(result.Rows, r => Assert.Equal(ofOne, r.GainMargin!.Value, 1.0));
        Assert.Null(result.Rows[0].BestMargin);
        Assert.Equal(ofTwo, result.Rows[1].BestMargin!.Value, 1.0);
        Assert.Equal(new RankRow(null, 1000, 1.96 * 50 / 10, 100, 1), result.Base);
        Assert.Equal(result.Rows[0].GainMargin, RankComparison.Margin(result.Rows[0], result.Base));
        Assert.Equal(1.96 * Math.Sqrt((50 * 50 + 10 * 10) / 100.0), result.Rows[0].Margin, 1.0);
    }

    [Fact]
    public async Task A_Candidate_With_The_Bases_Fights_Has_The_Margin_Of_One_Fight_A_Deviation_Apart()
    {
        var run = new RankRun(Request(1, [First]));
        run.Add([.. run.Take(1).Select(w => Result(w, 1000, deviation: 0))]);
        run.EndRound();
        var row = Assert.Single((await FinishAsync(run)).Rows);
        Assert.Equal(1000, row.Mean);
        Assert.Equal(1.96 * 50 / 100, row.GainMargin!.Value, 9);
    }

    [Fact]
    public async Task A_Rows_Gain_Is_Over_Its_Own_Fights_When_The_Base_Has_More()
    {
        var run = new RankRun(Request(2, [First with { MostSurvivors = 1 }, Second]));
        EndRound(run, 1000, 1002, 1001);
        foreach (var work in run.Take(1)) run.Add([Result(work, work.Index == 0 ? 2000 : 2100)]);
        run.EndRound();
        var result = await FinishAsync(run);
        Assert.Equal(1500, result.Base.Mean);
        Assert.Equal([1551, 1501], result.Rows.Select(r => r.Mean));
        Assert.Equal([200, 100], result.Rows.Select(r => r.Fights));
    }

    [Fact]
    public async Task A_Candidate_Clearly_Behind_The_Leader_Is_Dropped_And_One_Within_The_Error_Stays()
    {
        var clear = ClearlyBehind(3, 2, 2 * GainDeviation * GainDeviation);
        var run = new RankRun(Request(3, [First, Second]));
        EndRound(run, 900, 1000, 1000 - 0.9 * clear, 1000 - 1.1 * clear);
        Assert.Equal(2, run.Stage);
        var result = new List<int?>();
        while (run.Take(1) is { Count: > 0 } batch) result.AddRange(batch.Select(w => w.Candidate?.Id));
        Assert.Equal([10, 20, null], result);
        Assert.True(RankRun.ClearErrors(5000, 6) > RankRun.ClearErrors(5, 2));
        Assert.InRange(RankRun.ClearErrors(5, 2), 3, 4);
        run = new RankRun(Request(3, [First]));
        EndRound(run, 900, 1000, 1000 - 0.9 * clear, 800);
        Assert.Equal(new RankStageReport(3, 2, false, 400, 0), Assert.Single((await FinishAsync(run)).Stages));
    }

    [Fact]
    public async Task The_Survivor_Limit_Keeps_The_Best_And_The_Base_Is_Outside_It()
    {
        var run = new RankRun(Request(4, [First with { MostSurvivors = 2 }, Second]));
        EndRound(run, 999, 1000, 1003, 1001, 1002);
        EndRound(run, 999, 1000, 1003, 1001, 1006);
        var simmed = new List<SimcProfile>();
        var result = await FinishAsync(run, simmed);

        Assert.Equal([new RankStageReport(4, 2, true, 500, 0), new RankStageReport(2, 2, false, 300, 0)], result.Stages);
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
        EndRound(run, 1000, 1000, 500);
        Assert.False((await FinishAsync(run)).Stages[0].SurvivorLimitReached);
    }

    [Fact]
    public async Task Ehrps_Ranks_Lower_First()
    {
        var run = new RankRun(Request(3, [First], RankMeasure.Ehrps));
        EndRound(run, 1100, 1200, 1001, 1000);
        var result = await FinishAsync(run);
        Assert.Equal([30, 20, 10], result.Rows.Select(r => r.CandidateId));
        Assert.Equal(2, result.Stages[0].Survivors);
    }

    [Fact]
    public async Task One_Candidate_Clearly_Better_Than_The_Base_Skips_The_Last_Stage()
    {
        var run = new RankRun(Request(3, [First, Second]));
        EndRound(run, 1000, 1200, 1000, 900);
        Assert.True(run.StagesDone);
        var result = await FinishAsync(run);
        Assert.Equal(1, Assert.Single(result.Stages).Survivors);
        Assert.Equal(1, RankComparison.Verdict(RankMeasure.Dps, result.Rows[0], result.Base));
    }

    [Fact]
    public async Task One_Candidate_That_Ties_The_Base_Goes_On_To_The_Last_Stage()
    {
        var run = new RankRun(Request(2, [First, Second]));
        EndRound(run, 1000, 1001, 500);
        Assert.False(run.StagesDone);
        EndRound(run, 1000, 1001);
        var result = await FinishAsync(run);
        Assert.Equal([1, 1], result.Stages.Select(s => s.Survivors));
        Assert.Equal([200, 100], result.Rows.Select(r => r.Fights));
    }

    [Fact]
    public async Task No_Survivor_Ends_The_Stages()
    {
        var run = new RankRun(Request(2, [First, Second]));
        EndRound(run, 1000, 500, 600);
        Assert.True(run.StagesDone);
        var result = await FinishAsync(run);
        Assert.Single(result.Stages);
        Assert.Equal([20, 10], result.Rows.Select(r => r.CandidateId));
    }

    [Fact]
    public void A_Stage_By_The_Base_Keeps_Each_Possible_Gain_And_One_By_The_Leader_The_Possible_Bests()
    {
        double[] means = [1000, 2000, 1001, 900, 1999];
        var byBase = new RankRun(Request(4, [First with { SurvivorsReach = RankReach.Base }, Second]));
        EndRound(byBase, means);
        Assert.Equal([0, 1, 2, 4], byBase.Take(1).Concat(byBase.Take(1)).Select(w => w.Index).Order());
        var alone = new RankRun(Request(4, [First with { SurvivorsReach = RankReach.Base }, Second]));
        EndRound(alone, 1000, 2000, 500, 500, 500);
        Assert.False(alone.StagesDone);
        var byLeader = new RankRun(Request(4, [First, Second]));
        EndRound(byLeader, means);
        Assert.Equal([0, 1, 4], byLeader.Take(1).Select(w => w.Index).Order());
    }

    [Fact]
    public void A_Stage_Has_The_Fights_Of_Its_Error_And_At_Most_Its_Most()
    {
        var stage = new RankStage(TargetError: 1, MostFights: 3000, MostSurvivors: 1, FirstFights: 500);
        Assert.Equal(500, stage.FightsFor(0, 0));
        Assert.Equal(500, stage.FightsFor(5, 500));
        Assert.Equal(1700, stage.FightsFor(20, 100));
        Assert.Equal(3000, stage.FightsFor(1000, 100));
        Assert.Equal(3000, stage.FightsFor(1000, 3000));
        Assert.Equal(300, new RankStage(TargetError: 0, MostFights: 250, MostSurvivors: 1).FightsFor(0, 0));
    }

    [Fact]
    public async Task A_Stage_Goes_On_In_Rounds_Until_Each_Candidate_Has_Its_Error()
    {
        var run = new RankRun(Request(2, [new RankStage(TargetError: 0.5, MostFights: 10_000, MostSurvivors: 9)]));
        double[] deviations = [0, 5, 100];
        while (!run.StagesDone)
        {
            while (run.Take(1) is { Count: > 0 } batch) run.Add([.. batch.Select(w => Result(w, 1000, deviations[w.Index]))]);
            run.EndRound();
        }
        var result = await FinishAsync(run);
        Assert.Single(result.Stages);
        var narrow = result.Rows.Single(r => r.CandidateId == 10);
        var wide = result.Rows.Single(r => r.CandidateId == 20);
        Assert.InRange(narrow.Fights, 100, 200);
        Assert.InRange(wide.Fights, 1500, 1800);
        Assert.Equal(wide.Fights, result.Base.Fights);
        Assert.All(result.Rows, r => Assert.True(r.GainMargin <= 5));
    }

    [Fact]
    public void A_Batch_Is_At_Most_A_Runners_Share_And_Four_Chunks()
    {
        var run = new RankRun(Request(9, [First]));
        Assert.Equal(4, run.Take(1).Count);
        Assert.Equal(2, run.Take(4).Count);
        Assert.Equal(4, run.Take(1).Count);
        Assert.Empty(run.Take(1));
        Assert.Throws<InvalidOperationException>(run.EndRound);
    }

    [Fact]
    public async Task The_Chunks_Of_One_Build_Go_To_Several_Workers_And_Count_In_Their_Order()
    {
        RankRun New() => new(Request(1, [First with { MostFights = 1200 }]));
        var run = New();
        var works = Enumerable.Range(0, 24).Select(_ => run.Take(8)).Where(b => b.Count > 0).SelectMany(b => b).ToList();
        Assert.Equal([1, 1, 1, 1], works.Where(w => w.Index == 1).Take(4).Select(w => w.Index));
        Assert.Equal(24, works.Sum(w => w.Chunks));
        Assert.All(works, w => Assert.InRange(w.Chunks, 1, 4));

        RankWorkResult Numbered(RankWork work) => new(work.Index, work.FirstChunk, [.. Enumerable.Range(work.FirstChunk, work.Chunks).Select(c => Chunk(work.Index, 1000 + c * work.Index))]);
        foreach (var work in works.AsEnumerable().Reverse()) run.Add([Numbered(work)]);
        run.EndRound();
        var inOrder = New();
        while (inOrder.Take(1) is { Count: > 0 } batch) inOrder.Add([.. batch.Select(Numbered)]);
        inOrder.EndRound();
        Assert.Equal((await FinishAsync(inOrder)).Rows, (await FinishAsync(run)).Rows);
    }

    [Fact]
    public void Repeated_Ids_And_No_Stage_Are_Refused()
    {
        var request = Request(1, [First]);
        Assert.Throws<SimEngineException>(() => new RankRun(request with { Candidates = [request.Candidates[0], request.Candidates[0]] }));
        Assert.Throws<SimEngineException>(() => new RankRun(Request(1, [])));
    }
}
