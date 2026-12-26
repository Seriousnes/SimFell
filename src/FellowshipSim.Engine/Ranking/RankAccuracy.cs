namespace FellowshipSim.Engine.Ranking;

public sealed record RankAccuracy(double FinalError, int MostFights, double GainError, int MostFightsOfAGain)
{
    private static readonly RankAccuracy Dps = new(FinalError: 0.05, MostFights: 100_000, GainError: 0.2, MostFightsOfAGain: 20_000);

    private static readonly RankAccuracy Ehrps = new(FinalError: 0.4, MostFights: 20_000, GainError: 0.7, MostFightsOfAGain: 6_000);

    private static readonly RankAccuracy Hps = new(FinalError: 0.25, MostFights: 50_000, GainError: 0.5, MostFightsOfAGain: 14_000);

    public static RankAccuracy Of(RankMeasure measure) => measure switch
    {
        RankMeasure.Ehrps => Ehrps,
        RankMeasure.Hps => Hps,
        _ => Dps,
    };

    public RankStage GainStage => new(GainError, MostFightsOfAGain, MostSurvivors: int.MaxValue);

    public int MostFightsAt(double error) => error < GainError ? MostFights : MostFightsOfAGain;
}
