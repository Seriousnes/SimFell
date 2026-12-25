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

public sealed record MeasuredFights(string Hero, RankMeasure Measure, double DeviationPercent, double FightsPerSecond)
{
    private static readonly MeasuredFights RimeDps = new(Rime.HeroName, RankMeasure.Dps, 4.8, 2_800);

    private static readonly MeasuredFights HelenaEhrps = new(Helena.HeroName, RankMeasure.Ehrps, 22.1, 1_900);

    private static readonly MeasuredFights SylvieHps = new(Sylvie.HeroName, RankMeasure.Hps, 60.7, 1_870);

    public static IReadOnlyList<MeasuredFights> All { get; } =
    [
        RimeDps,
        new(Ardeos.HeroName, RankMeasure.Dps, 4.9, 800),
        new(Elarion.HeroName, RankMeasure.Dps, 7.4, 2_900),
        new(Gunde.HeroName, RankMeasure.Dps, 5.8, 3_300),
        new(Mara.HeroName, RankMeasure.Dps, 7.6, 2_900),
        new(Tariq.HeroName, RankMeasure.Dps, 7.0, 2_900),
        HelenaEhrps,
        new(Meiko.HeroName, RankMeasure.Ehrps, 27.1, 2_150),
        new(Xavian.HeroName, RankMeasure.Ehrps, 52.1, 1_880),
        new(Helena.HeroName, RankMeasure.Dps, 4.0, 3_800),
        new(Meiko.HeroName, RankMeasure.Dps, 5.1, 3_600),
        new(Xavian.HeroName, RankMeasure.Dps, 4.5, 3_200),
        SylvieHps,
        new(Aeona.HeroName, RankMeasure.Hps, 66.1, 2_100),
        new(Vigour.HeroName, RankMeasure.Hps, 47.2, 1_500),
    ];

    public static MeasuredFights ReferenceOf(RankMeasure measure) => measure switch
    {
        RankMeasure.Ehrps => HelenaEhrps,
        RankMeasure.Hps => SylvieHps,
        _ => RimeDps,
    };

    public static MeasuredFights Of(string hero, RankMeasure measure) =>
        All.FirstOrDefault(f => f.Measure == measure && f.Hero.Equals(hero, StringComparison.OrdinalIgnoreCase)) ?? ReferenceOf(measure);
}
