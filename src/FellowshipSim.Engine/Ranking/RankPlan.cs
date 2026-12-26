namespace FellowshipSim.Engine.Ranking;

public sealed record RankPlan(IReadOnlyList<RankStage> Stages, long ExpectedFights)
{
    public const int MostAfterLow = 500;

    public const int MostAfterMedium = 40;

    public const int MostCustomizationsAfterMedium = 5;

    public const int FightsLostAtAStagesEnd = 800;

    private const double TopUpsOfTheFirstStage = 1.3;

    private readonly record struct Kept(double Share, double SharePerPercent)
    {
        public double ShareAt(double percent) => Math.Min(1, Share + SharePerPercent * percent);
    }

    private static readonly Kept GainsOfDrops = new(0.25, 0.145);

    private static readonly Kept BestOfDpsChanges = new(0, 0.03);

    private static readonly Kept BestOfSurvivalChanges = new(0.02, 0.28);

    private static readonly Kept BestOfCombinations = new(0, 0.05);

    public static RankPlan For(RankingKind kind, string hero, SimSettings settings, int candidates)
    {
        var measure = RankOptions.MeasureFor(hero, settings);
        return Of(kind, measure, MeasuredFights.Of(hero, measure).GainDeviationPercentAt(settings.DurationSeconds, kind), candidates);
    }

    public static RankPlan Of(RankingKind kind, RankMeasure measure, double gainDeviationPercent, int candidates) =>
        RankPrecisions.All.Select(first => StartingAt(first, kind, measure, gainDeviationPercent, candidates)).MinBy(p => p.ExpectedFights)!;

    private static RankPlan StartingAt(RankPrecision first, RankingKind kind, RankMeasure measure, double deviationPercent, int candidates)
    {
        var stages = RankPrecisions.All.Where(p => p >= first)
            .Select(p => RankStage.Of(measure, p, deviationPercent, MostKept(kind, p), ReachOf(kind, p))).ToList();
        var (cost, chance, left, before) = (0.0, 1.0, (double)candidates, 0);
        foreach (var stage in stages)
        {
            var topUps = before == 0 && stage.FirstFights > RankPrecisions.LeastFights ? TopUpsOfTheFirstStage : 1;
            cost += chance * ((Math.Max(1, left) + 1) * topUps * Math.Max(0, stage.FirstFights - before) + FightsLostAtAStagesEnd);
            before = Math.Max(before, stage.FirstFights);
            var behindPercent = RankRun.ClearErrors(candidates, stages.Count, stage.FirstFights) * deviationPercent / Math.Sqrt(stage.FirstFights);
            left = Math.Min(stage.MostSurvivors, KeptBy(stage.SurvivorsReach, kind, measure).ShareAt(behindPercent) * candidates);
            chance = 1 - Math.Pow(1 - GainsOfDrops.ShareAt(behindPercent), candidates);
        }
        return new RankPlan(stages, (long)cost);
    }

    private static Kept KeptBy(RankReach reach, RankingKind kind, RankMeasure measure) => kind switch
    {
        RankingKind.Droptimizer when reach == RankReach.Base => GainsOfDrops,
        RankingKind.BestInBag => BestOfCombinations,
        _ when measure == RankMeasure.Dps => BestOfDpsChanges,
        _ => BestOfSurvivalChanges,
    };

    private static int MostKept(RankingKind kind, RankPrecision precision) => precision switch
    {
        RankPrecision.Low => MostAfterLow,
        RankPrecision.Medium => kind == RankingKind.Customizations ? MostCustomizationsAfterMedium : MostAfterMedium,
        _ => int.MaxValue,
    };

    private static RankReach ReachOf(RankingKind kind, RankPrecision precision) =>
        kind == RankingKind.Droptimizer && precision == RankPrecision.Low ? RankReach.Base : RankReach.Leader;
}
