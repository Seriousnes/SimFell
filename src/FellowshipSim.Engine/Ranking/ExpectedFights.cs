using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public static class ExpectedFights
{
    private const double DpsDeviationPercent = 5;

    private const double EhrpsDeviationPercent = 22;

    private const double HpsDeviationPercent = 62;

    private readonly record struct SurvivorShares(double ReachTheBase, double ReachTheLeader);

    private static readonly SurvivorShares DpsShares = new(0.4, 0.01);

    private static readonly SurvivorShares EhrpsShares = new(0.9, 0.2);

    private static readonly SurvivorShares HpsShares = new(0.9, 0.2);

    public static long OfCandidate(RankStage stage, RankMeasure measure)
    {
        var deviation = measure switch
        {
            RankMeasure.Ehrps => EhrpsDeviationPercent,
            RankMeasure.Hps => HpsDeviationPercent,
            _ => DpsDeviationPercent,
        };
        var share = DpsMoments.ConfidenceZScore * deviation / stage.TargetError;
        return Math.Clamp((long)Math.Ceiling(share * share / RankSims.ChunkFights) * RankSims.ChunkFights, RankSims.ChunkFights, stage.MostFights);
    }

    public static long OfDroptimizer(CharacterBuild build, SimSettings settings, DropCandidates candidates)
    {
        var options = DroptimizerRun.OptionsFor(build.Hero, settings);
        var shares = options.Measure switch
        {
            RankMeasure.Ehrps => EhrpsShares,
            RankMeasure.Hps => HpsShares,
            _ => DpsShares,
        };
        var fights = candidates.ChangesCapacity
            ? (ModifierValues.Changes(build).Count + 1) * OfCandidate(ModifierValues.StageFor(options.Measure), options.Measure)
            : 0;
        var inStage = (double)candidates.Rows.Count;
        var before = 0L;
        foreach (var stage in options.Stages)
        {
            var each = OfCandidate(stage, options.Measure);
            fights += (long)((inStage + 1) * (each - before));
            before = each;
            var share = stage.SurvivorsReach == RankReach.Base ? shares.ReachTheBase : shares.ReachTheLeader;
            inStage = Math.Min(stage.MostSurvivors, Math.Ceiling(candidates.Rows.Count * share));
        }
        return settings.TargetError > 0 ? fights : fights + (Math.Min(options.FullResults, candidates.Rows.Count) + 1L) * settings.Iterations;
    }
}
