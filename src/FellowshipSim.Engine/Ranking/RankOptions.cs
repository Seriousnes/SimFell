using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed record RankOptions(IReadOnlyList<RankStage> Stages, RankMeasure Measure, int FullResults)
{
    public const int DefaultFullResults = 10;

    public static RankOptions For(RankingKind kind, string hero, SimSettings settings, int candidates)
    {
        var measure = MeasureFor(hero, settings);
        return new RankOptions(RankPlan.For(kind, hero, settings, candidates).Stages, measure, DefaultFullResults);
    }

    public static RankMeasure MeasureFor(string hero, SimSettings settings)
    {
        var role = GameHeroData.ByName(hero)?.Role ?? Role.Dps;
        return MeasureFor(role, settings.IncomingDamageFor(role));
    }

    public static RankMeasure MeasureFor(Role role, bool incomingDamage) => role switch
    {
        Role.Healer => RankMeasure.Hps,
        Role.Tank when incomingDamage => RankMeasure.Ehrps,
        _ => RankMeasure.Dps,
    };
}
