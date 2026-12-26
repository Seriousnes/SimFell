namespace FellowshipSim.Engine.Ranking;

internal sealed class RankingStepProgress(RankingStep step, int stagesBefore, int stages, IProgress<RankingProgress> progress,
    RankingRound? round = null) : IProgress<RankProgress>
{
    public void Report(RankProgress value)
    {
        if (value.IsFullResults && (round != null || step is RankingStep.ModifierValues or RankingStep.Sample)) return;
        progress.Report(new RankingProgress(step, stagesBefore, stages, value, round));
    }
}
