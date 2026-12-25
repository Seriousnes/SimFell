using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.UI.Services;

public sealed record CandidateLimits(int Dps, int Ehrps, int Hps)
{
    public static CandidateLimits Desktop { get; } = new(18_000, 760, 150);

    public static CandidateLimits Server { get; } = new(18_000, 720, 130);

    public static CandidateLimits Browser { get; } = new(3_000, 150, 27);

    public const double StageOneMinutesAtLimit = 10;

    public double StageOneMinutes(RankMeasure measure, int candidates) => StageOneMinutesAtLimit * candidates / For(measure);

    public int For(RankMeasure measure) => measure switch
    {
        RankMeasure.Dps => Dps,
        RankMeasure.Ehrps => Ehrps,
        RankMeasure.Hps => Hps,
        _ => throw new ArgumentOutOfRangeException(nameof(measure), measure, null),
    };
}
