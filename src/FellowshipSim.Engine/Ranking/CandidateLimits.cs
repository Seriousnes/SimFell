using System.Globalization;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed record CandidateLimits(int Dps, int Ehrps, int Hps)
{
    public static CandidateLimits Desktop { get; } = new(18_000, 1_180, 1_660);

    public static CandidateLimits Server { get; } = new(18_000, 1_120, 1_440);

    public static CandidateLimits Browser { get; } = new(5_100, 230, 300);

    public static int Smallest { get; } = Enum.GetValues<RankMeasure>().Min(Browser.For);

    public const double StageOneMinutesAtLimit = 10;

    public const int MeasuredThreads = 8;

    public double Minutes(string hero, RankMeasure measure, long fights, int threads, double seconds)
    {
        var reference = MeasuredFights.ReferenceOf(measure);
        return StageOneMinutesAtLimit * fights / (For(measure) * (double)ExpectedFights.OfCandidate(RankOptions.StagesFor(measure)[0], reference))
            * reference.FightsPerSecond / MeasuredFights.Of(hero, measure).FightsPerSecond
            * MeasuredThreads / threads * seconds / MeasuredFights.SpeedSeconds;
    }

    public string DroptimizerTimeText(CharacterBuild build, SimSettings settings, DropCandidates candidates, int threads, CultureInfo culture)
    {
        var minutes = Minutes(build.Hero, RankOptions.For(build.Hero, settings).Measure, ExpectedFights.OfDroptimizer(build, settings, candidates), threads, settings.DurationSeconds);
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
