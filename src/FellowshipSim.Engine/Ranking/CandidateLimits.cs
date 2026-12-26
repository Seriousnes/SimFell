using System.Globalization;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed record CandidateLimits(int Dps, int Ehrps, int Hps)
{
    public static CandidateLimits Desktop { get; } = new(18_000, 13_000, 9_000);

    public static CandidateLimits Server { get; } = new(18_000, 12_300, 7_800);

    public static CandidateLimits Browser { get; } = new(3_900, 2_400, 2_400);

    public const int Smallest = 230;

    private const double MeasuredMinutes = 10;

    private const int MeasuredFightsPerCandidate = 100;

    private const int MeasuredThreads = 8;

    public double Minutes(string hero, RankMeasure measure, long fights, int threads, double seconds) =>
        MeasuredMinutes * fights / ((double)For(measure) * MeasuredFightsPerCandidate)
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
