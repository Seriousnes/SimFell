namespace FellowshipSim.Engine.Ranking;

internal sealed class RankingStepProgress(RankingStep step, IReadOnlyList<RankStage> stages, int stepsBefore, int steps, IProgress<RankingProgress> progress,
    RankingRound? round = null) : IProgress<RankProgress>
{
    private readonly IReadOnlyList<RankPrecision> _precisions = PrecisionsOf(stages);
    private int _stage;
    private double _share;

    public static IReadOnlyList<RankPrecision> PrecisionsOf(IReadOnlyList<RankStage> stages) => [.. stages.Select(s => s.Precision).OfType<RankPrecision>()];

    public void Report(RankProgress value)
    {
        var hasStages = step is RankingStep.Candidates or RankingStep.WholeGain;
        if (value.IsFullResults && (round != null || !hasStages)) return;
        var share = value.FightsExpected > 0 ? Math.Min(1, (double)value.FightsDone / value.FightsExpected) : 1;
        (_stage, _share) = (value.Stage, value.Stage == _stage ? Math.Max(_share, share) : share);
        progress.Report(new RankingProgress(value.IsFullResults ? RankingStep.FullResults : step, _precisions,
            (stepsBefore + (value.IsFullResults ? stages.Count : hasStages ? value.Stage - 1 : 0) + _share) / steps,
            hasStages && !value.IsFullResults ? stages[value.Stage - 1].Precision : null, _share, value.FightsDone, value.FightsExpected,
            value.CandidatesDone, value.Candidates, round));
    }
}
