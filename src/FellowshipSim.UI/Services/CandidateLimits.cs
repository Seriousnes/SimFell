using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.UI.Services;

public sealed record CandidateLimits(int Dps, int Ehrps, int Hps)
{
    public static CandidateLimits Desktop { get; } = new(18_000, 1_180, 1_500);

    public static CandidateLimits Server { get; } = new(18_000, 1_120, 1_300);

    public static CandidateLimits Browser { get; } = new(3_000, 230, 270);

    public const double StageOneMinutesAtLimit = 10;

    public double StageOneMinutes(RankMeasure measure, int candidates) => StageOneMinutesAtLimit * candidates / For(measure);

    public const int MeasuredThreads = 8;

    public const double MeasuredSeconds = 300;

    public double Minutes(RankMeasure measure, long fights, int threads, double seconds) =>
        StageOneMinutesAtLimit * fights / (For(measure) * (double)ExpectedFights.OfCandidate(RankOptions.StagesFor(measure)[0], measure))
        * MeasuredThreads / threads * seconds / MeasuredSeconds;

    public int For(RankMeasure measure) => measure switch
    {
        RankMeasure.Dps => Dps,
        RankMeasure.Ehrps => Ehrps,
        RankMeasure.Hps => Hps,
        _ => throw new ArgumentOutOfRangeException(nameof(measure), measure, null),
    };
}
