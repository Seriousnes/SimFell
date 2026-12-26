using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public static class ExpectedFights
{
    public static long OfDroptimizer(CharacterBuild build, SimSettings settings, DropCandidates candidates, RankFocus focus) =>
        OfRanking(RankingKind.Droptimizer, build, settings, focus, candidates.Rows.Count, candidates.ChangesCapacity ? ModifierValues.Changes(build).Count : 0)
        + OfFullResults(settings, candidates.Rows.Count);

    public static long OfCustomizationRound(CharacterBuild build, SimSettings settings, CustomizationOptions customizations, RankFocus focus)
    {
        var start = CustomizationRun.StartOf(build, customizations);
        var kinds = customizations.ModifierKinds;
        return OfRanking(RankingKind.Customizations, build, settings, focus, CustomizationRun.CandidatesOf(start, customizations),
            kinds.Count > 0 ? ModifierValues.Changes(start, kinds).Count : 0);
    }

    public static long OfBag(CharacterBuild build, SimSettings settings, BagSelection selection, int candidateLimit, RankFocus focus)
    {
        var candidates = (int)Math.Min(BagCombinations.Count(selection), candidateLimit);
        return OfRanking(RankingKind.BestInBag, build, settings, focus, candidates,
                new CandidateReader(selection, armorCounts: false).CapacityVaries ? ModifierValues.Changes(build).Count : 0)
            + OfFullResults(settings, candidates);
    }

    public static long OfValues(MeasuredFights measured, double seconds, int values)
    {
        if (values == 0) return 0;
        var stage = ModifierValues.StageFor(measured.Hero, measured.Focus, seconds, values);
        return (long)values * stage.Block() + stage.WornBlock(values);
    }

    private static long OfRanking(RankingKind kind, CharacterBuild build, SimSettings settings, RankFocus focus, int candidates, int values) =>
        RankPlan.For(kind, build.Hero, settings, candidates, focus).ExpectedFights
        + OfValues(MeasuredFights.Of(build.Hero, focus), settings.DurationSeconds, values);

    private static long OfFullResults(SimSettings settings, int candidates) =>
        settings.TargetError > 0 ? 0 : (Math.Min(RankOptions.DefaultFullResults, candidates) + 1L) * settings.Iterations;
}
