namespace FellowshipSim.Engine.Ranking;

public sealed record RankStage(double TargetError, int MostFights, int MostSurvivors, RankReach SurvivorsReach = RankReach.Leader,
    int FirstFights = RankPrecisions.LeastFights, RankPrecision? Precision = null)
{
    private const double SpareVarianceErrors = 2;

    private const double SquaredErrorOfAVariance = 2;

    public static RankStage Of(RankMeasure measure, RankPrecision precision, double deviationPercent, int mostSurvivors = int.MaxValue,
        RankReach reach = RankReach.Leader)
    {
        var error = RankPrecisions.PercentOf(measure, precision);
        return new RankStage(error, RankPrecisions.MostFights, mostSurvivors, reach,
            InLimits(FightsOf(deviationPercent, error), RankPrecisions.LeastFights, RankPrecisions.MostFights), precision);
    }

    public int Block() => ToChunks(TargetError > 0 ? Math.Min(FirstFights, MostFights) : MostFights);

    public int Block(double deviationPercent, int fights) =>
        TargetError > 0 ? InLimits(FightsOf(deviationPercent, TargetError), fights, MostFights) : ToChunks(MostFights);

    public int WithTopUp(double deviationPercent, int fights)
    {
        if (TargetError <= 0 || fights >= MostFights || DpsMoments.MarginOf(deviationPercent, fights) <= TargetError) return fights;
        var spare = 1 + SpareVarianceErrors * Math.Sqrt(SquaredErrorOfAVariance / fights);
        return InLimits(FightsOf(deviationPercent, TargetError) * spare, fights + 1, MostFights);
    }

    private static double FightsOf(double deviationPercent, double error)
    {
        var share = DpsMoments.ConfidenceZScore * deviationPercent / error;
        return share * share;
    }

    private static int InLimits(double fights, int least, int most) => ToChunks(Math.Clamp(fights, least, Math.Max(least, most)));

    private static int ToChunks(double fights) => (int)Math.Ceiling(fights / RankSims.ChunkFights) * RankSims.ChunkFights;
}
