namespace FellowshipSim.Engine.Ranking;

public sealed record RankPlan(IReadOnlyList<RankStage> Stages, long ExpectedFights)
{
    public const int MostBeforeGainError = 500;

    public const int MostAfterGainError = 40;

    public const int MostCustomizationsAfterGainError = 5;

    public const long FightsLostAtAStagesEnd = CandidateLimits.MeasuredThreads * RankSims.ChunkFights;

    private const int MostSteps = 20;

    private const double LeastUndecidedChance = 0.5;

    private const double LeastStepAboveGainError = 1.5;

    private readonly record struct Step(double Error, int Fights, bool Needed);

    private readonly record struct Path(double Cost, int Next);

    private readonly record struct Kept(double Share, double SharePerPercent)
    {
        public double Of(int candidates, double percent) => Math.Min(candidates, candidates * (Share + SharePerPercent * percent));
    }

    private static readonly Kept GainsOfDrops = new(0.1, 0.25);

    private static readonly Kept BestOfDpsChanges = new(0, 0.03);

    private static readonly Kept BestOfSurvivalChanges = new(0.02, 0.2);

    private static readonly Kept BestOfCombinations = new(0, 0.05);

    public static RankPlan For(RankingKind kind, string hero, SimSettings settings, int candidates)
    {
        var measure = RankOptions.MeasureFor(hero, settings);
        var measured = MeasuredFights.Of(hero, measure);
        var seconds = settings.DurationSeconds;
        return Of(kind, measure, kind == RankingKind.Customizations ? measured.ValueDeviationPercentAt(seconds) : measured.GainDeviationPercentAt(seconds), candidates);
    }

    public static RankPlan Of(RankingKind kind, RankMeasure measure, double gainDeviationPercent, int candidates)
    {
        var accuracy = RankAccuracy.Of(measure);
        var steps = StepsOf(accuracy, gainDeviationPercent, kind == RankingKind.Droptimizer);
        var paths = new Path[steps.Count];
        for (var from = steps.Count - 2; from >= 0; from--) paths[from] = Cheapest(from);
        var first = Cheapest(-1);

        var stages = new List<RankStage>();
        for (var at = first.Next; ; at = paths[at].Next)
        {
            var (error, fights, _) = steps[at];
            var last = at == steps.Count - 1;
            stages.Add(new RankStage(error, accuracy.MostFightsAt(error), last ? int.MaxValue : MostKept(error), ReachOf(error), fights));
            if (last) return new RankPlan(stages, (long)first.Cost);
        }

        Path Cheapest(int from)
        {
            var (before, left) = from < 0 ? (0, (double)candidates) : (steps[from].Fights, LeftAfter(steps[from].Error));
            var chance = from < 0 || ReachOf(steps[from].Error) == RankReach.Base ? 1 : Math.Max(LeastUndecidedChance, 1 - Math.Exp(-left));
            var best = new Path(double.PositiveInfinity, steps.Count - 1);
            for (var next = from + 1; next < steps.Count; next++)
            {
                var cost = chance * ((Math.Max(1, left) + 1) * (steps[next].Fights - before) + FightsLostAtAStagesEnd + paths[next].Cost);
                if (cost < best.Cost) best = new Path(cost, next);
                if (steps[next].Needed) break;
            }
            return best;
        }

        double LeftAfter(double error)
        {
            var percent = RankRun.ClearErrors(candidates, 1) / DpsMoments.ConfidenceZScore * error;
            var kept = kind switch
            {
                RankingKind.Droptimizer when ReachOf(error) == RankReach.Base => GainsOfDrops,
                RankingKind.BestInBag => BestOfCombinations,
                _ when measure == RankMeasure.Dps => BestOfDpsChanges,
                _ => BestOfSurvivalChanges,
            };
            return Math.Min(MostKept(error), kept.Of(candidates, percent));
        }

        int MostKept(double error) => error > accuracy.GainError ? MostBeforeGainError
            : kind == RankingKind.Customizations ? MostCustomizationsAfterGainError : MostAfterGainError;

        RankReach ReachOf(double error) => kind == RankingKind.Droptimizer && error > accuracy.GainError ? RankReach.Base : RankReach.Leader;
    }

    private static IReadOnlyList<Step> StepsOf(RankAccuracy accuracy, double deviationPercent, bool needsGains)
    {
        var errors = Enumerable.Range(0, MostSteps).Select(s => accuracy.FinalError * Math.Pow(2, s))
            .Where(e => e <= accuracy.GainError || e >= accuracy.GainError * LeastStepAboveGainError);
        var steps = errors.Append(accuracy.GainError).Distinct().Order().Select(e => new Step(e, FightsOf(e), needsGains && e == accuracy.GainError)).ToList();
        var coarsest = steps.FindIndex(s => s.Fights == RankSims.ChunkFights);
        return [.. steps.Take(coarsest + 1).Reverse()];

        int FightsOf(double error)
        {
            var share = DpsMoments.ConfidenceZScore * deviationPercent / error;
            return RankStage.ToChunks(Math.Clamp(share * share, 1, accuracy.MostFightsAt(error)));
        }
    }
}
