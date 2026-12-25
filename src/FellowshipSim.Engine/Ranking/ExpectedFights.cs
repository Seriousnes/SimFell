using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public static class ExpectedFights
{
    private readonly record struct SurvivorShares(double ReachTheBase, double ReachTheLeader);

    private static readonly SurvivorShares DpsShares = new(0.7, 0.005);

    private static readonly SurvivorShares EhrpsShares = new(0.9, 0.2);

    private static readonly SurvivorShares HpsShares = new(0.9, 0.2);

    private static readonly SurvivorShares EveryCandidate = new(1, 1);

    public static long OfCandidate(RankStage stage, MeasuredFights measured)
    {
        var share = DpsMoments.ConfidenceZScore * measured.DeviationPercent / stage.TargetError;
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
        return OfRanking(build, settings, options, shares, candidates.Rows.Count, candidates.ChangesCapacity);
    }

    public static long MostOfBag(CharacterBuild build, SimSettings settings, BagSelection selection, int candidateLimit) =>
        OfRanking(build, settings, RankOptions.For(build.Hero, settings), EveryCandidate, (int)Math.Min(BagCombinations.Count(selection), candidateLimit),
            new CandidateReader(selection, armorCounts: false).CapacityVaries);

    private static long OfRanking(CharacterBuild build, SimSettings settings, RankOptions options, SurvivorShares shares, int candidates, bool changesCapacity)
    {
        var measured = MeasuredFights.Of(build.Hero, options.Measure);
        var fights = changesCapacity
            ? (ModifierValues.Changes(build).Count + 1) * OfCandidate(ModifierValues.StageFor(options.Measure), measured)
            : 0;
        var inStage = (double)candidates;
        var before = 0L;
        foreach (var stage in options.Stages)
        {
            var each = OfCandidate(stage, measured);
            fights += (long)((inStage + 1) * (each - before));
            before = each;
            var share = stage.SurvivorsReach == RankReach.Base ? shares.ReachTheBase : shares.ReachTheLeader;
            inStage = Math.Min(stage.MostSurvivors, Math.Ceiling(candidates * share));
        }
        return settings.TargetError > 0 ? fights : fights + (Math.Min(options.FullResults, candidates) + 1L) * settings.Iterations;
    }
}
