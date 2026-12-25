namespace FellowshipSim.Engine.Ranking;

public sealed record RankOptions(IReadOnlyList<RankStage> Stages, RankMeasure Measure, int FullResults)
{
    public const int DefaultFullResults = 10;

    public static IReadOnlyList<RankStage> DefaultStages { get; } =
    [
        new(TargetError: 1, MostFights: 10_000, MostSurvivors: 500),
        new(TargetError: 0.2, MostFights: 20_000, MostSurvivors: 40),
        new(TargetError: 0.05, MostFights: 100_000, MostSurvivors: int.MaxValue),
    ];

    public static RankOptions For(Role role, bool incomingDamage) => new(DefaultStages, MeasureFor(role, incomingDamage), DefaultFullResults);

    private static RankMeasure MeasureFor(Role role, bool incomingDamage) => role switch
    {
        Role.Healer => RankMeasure.Hps,
        Role.Tank when incomingDamage => RankMeasure.Ehrps,
        _ => RankMeasure.Dps,
    };
}
