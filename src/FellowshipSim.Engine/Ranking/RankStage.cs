namespace FellowshipSim.Engine.Ranking;

public sealed record RankStage(double TargetError, int MostFights, int MostSurvivors, RankReach SurvivorsReach = RankReach.Leader,
    int FirstFights = RankSims.ChunkFights)
{
    private const double SpareFights = 1.05;

    public int FightsFor(double deviationPercent, int fights)
    {
        if (TargetError <= 0) return ToChunks(MostFights);
        if (fights == 0) return ToChunks(Math.Min(FirstFights, MostFights));
        if (fights >= MostFights || DpsMoments.MarginOf(deviationPercent, fights) <= TargetError) return fights;
        var share = DpsMoments.ConfidenceZScore * deviationPercent / TargetError;
        return ToChunks(Math.Clamp(share * share * SpareFights, fights + 1, MostFights));
    }

    public static int ToChunks(double fights) => (int)Math.Ceiling(fights / RankSims.ChunkFights) * RankSims.ChunkFights;
}
