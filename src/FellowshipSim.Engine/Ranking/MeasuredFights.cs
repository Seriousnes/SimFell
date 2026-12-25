using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Ardeos;
using FellowshipSim.Core.Heroes.Elarion;
using FellowshipSim.Core.Heroes.Gunde;
using FellowshipSim.Core.Heroes.Helena;
using FellowshipSim.Core.Heroes.Mara;
using FellowshipSim.Core.Heroes.Meiko;
using FellowshipSim.Core.Heroes.Rime;
using FellowshipSim.Core.Heroes.Sylvie;
using FellowshipSim.Core.Heroes.Tariq;
using FellowshipSim.Core.Heroes.Vigour;
using FellowshipSim.Core.Heroes.Xavian;

namespace FellowshipSim.Engine.Ranking;

public sealed record MeasuredFights(string Hero, RankMeasure Measure, IReadOnlyList<double> DeviationPercents, double FightsPerSecond)
{
    public const double SpeedSeconds = 300;

    private static readonly IReadOnlyList<double> DeviationSeconds = [30, 60, 120, 180, SpeedSeconds, 600];

    private static readonly MeasuredFights RimeDps = new(Rime.HeroName, RankMeasure.Dps, [11.0, 9.5, 6.9, 6.0, 4.8, 3.3], 2_800);

    private static readonly MeasuredFights HelenaEhrps = new(Helena.HeroName, RankMeasure.Ehrps, [54.7, 41.0, 32.5, 27.5, 22.1, 16.5], 1_900);

    private static readonly MeasuredFights SylvieHps = new(Sylvie.HeroName, RankMeasure.Hps, [30.9, 35.9, 49.4, 56.5, 60.7, 61.9], 1_870);

    public static IReadOnlyList<MeasuredFights> All { get; } =
    [
        RimeDps,
        new(Ardeos.HeroName, RankMeasure.Dps, [10.5, 9.7, 7.9, 6.6, 4.9, 3.6], 800),
        new(Elarion.HeroName, RankMeasure.Dps, [12.8, 9.4, 9.5, 8.8, 7.4, 4.5], 2_900),
        new(Gunde.HeroName, RankMeasure.Dps, [13.6, 10.3, 7.8, 9.0, 5.8, 3.9], 3_300),
        new(Mara.HeroName, RankMeasure.Dps, [12.7, 9.8, 11.8, 7.9, 7.6, 4.1], 2_900),
        new(Tariq.HeroName, RankMeasure.Dps, [12.6, 10.2, 11.0, 7.7, 7.0, 4.2], 2_900),
        HelenaEhrps,
        new(Meiko.HeroName, RankMeasure.Ehrps, [65.1, 49.4, 37.8, 33.8, 27.1, 19.5], 2_150),
        new(Xavian.HeroName, RankMeasure.Ehrps, [121.5, 93.3, 74.4, 63.9, 52.1, 38.1], 1_880),
        new(Helena.HeroName, RankMeasure.Dps, [8.3, 6.6, 8.8, 5.5, 4.0, 2.7], 3_800),
        new(Meiko.HeroName, RankMeasure.Dps, [6.8, 5.1, 4.3, 8.8, 5.1, 2.6], 3_600),
        new(Xavian.HeroName, RankMeasure.Dps, [9.7, 8.1, 6.4, 5.5, 4.5, 3.4], 3_200),
        SylvieHps,
        new(Aeona.HeroName, RankMeasure.Hps, [32.0, 39.9, 53.5, 60.8, 66.1, 68.2], 2_100),
        new(Vigour.HeroName, RankMeasure.Hps, [27.9, 26.1, 36.8, 43.0, 47.2, 48.0], 1_500),
    ];

    public double DeviationPercentAt(double seconds)
    {
        if (seconds <= DeviationSeconds[0]) return DeviationPercents[0];
        for (var i = 1; i < DeviationSeconds.Count; i++)
        {
            if (seconds > DeviationSeconds[i]) continue;
            var share = (seconds - DeviationSeconds[i - 1]) / (DeviationSeconds[i] - DeviationSeconds[i - 1]);
            return double.Lerp(DeviationPercents[i - 1], DeviationPercents[i], share);
        }
        return DeviationPercents[^1];
    }

    public static MeasuredFights ReferenceOf(RankMeasure measure) => measure switch
    {
        RankMeasure.Ehrps => HelenaEhrps,
        RankMeasure.Hps => SylvieHps,
        _ => RimeDps,
    };

    public static MeasuredFights Of(string hero, RankMeasure measure) =>
        All.FirstOrDefault(f => f.Measure == measure && f.Hero.Equals(hero, StringComparison.OrdinalIgnoreCase)) ?? ReferenceOf(measure);
}
