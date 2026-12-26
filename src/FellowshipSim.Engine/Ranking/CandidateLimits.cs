using System.Globalization;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed record CandidateLimits(int Dps, int Ehrps, int Hps)
{
    public static CandidateLimits Desktop { get; } = new(18_000, 1_180, 2_490);

    public static CandidateLimits Server { get; } = new(18_000, 1_120, 2_160);

    public static CandidateLimits Browser { get; } = new(5_100, 230, 450);

    public static int Smallest { get; } = Enum.GetValues<RankMeasure>().Min(Browser.For);

    public const double StageOneMinutesAtLimit = 10;

    public const int MeasuredThreads = 8;

    public double Minutes(string hero, RankMeasure measure, long fights, int threads, double seconds) =>
        StageOneMinutesAtLimit * fights / ((double)For(measure) * RankSims.ChunkFights)
            * MeasuredFights.ReferenceOf(measure).FightsPerSecond / MeasuredFights.Of(hero, measure).FightsPerSecond
            * MeasuredThreads / threads * seconds / MeasuredFights.SpeedSeconds;

    public string DroptimizerTimeText(CharacterBuild build, SimSettings settings, DropCandidates candidates, int threads, CultureInfo culture)
    {
        var minutes = Minutes(build.Hero, RankOptions.MeasureFor(build.Hero, settings), ExpectedFights.OfDroptimizer(build, settings, candidates), threads, settings.DurationSeconds);
        return $"Expected time: about {RankingCount.Minutes(minutes, culture)}";
    }

    public int For(RankMeasure measure) => measure switch
    {
        RankMeasure.Dps => Dps,
        RankMeasure.Ehrps => Ehrps,
        RankMeasure.Hps => Hps,
        _ => throw new ArgumentOutOfRangeException(nameof(measure), measure, null),
    };
}
