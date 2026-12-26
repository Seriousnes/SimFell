using System.Globalization;

namespace FellowshipSim.Engine.Ranking;

public sealed record RankingProgress(RankingStep Step, int StagesBefore, int Stages, RankProgress Rank, RankingRound? Round = null)
{
    public double Fraction =>
        ((Rank.IsFullResults ? Stages : StagesBefore + Rank.Stage) - 1 + (Rank.FightsExpected > 0 ? Math.Min(1, (double)Rank.FightsDone / Rank.FightsExpected) : 0)) / Stages;

    public string Text => Step == RankingStep.Combinations
        ? "Finding the combinations with different stats"
        : string.Format(CultureInfo.InvariantCulture, "{0}{1}: {2:N0} of about {3:N0} fights", RoundText, StepText, Rank.FightsDone, Rank.FightsExpected);

    private string RoundText => Round is { } round ? $"Round {round.Number} of at most {round.Most}, " : "";

    private string StepText => Step switch
    {
        RankingStep.Candidates or RankingStep.WholeGain when Rank.IsFullResults => "Full results",
        RankingStep.ModifierValues => "Modifier values",
        RankingStep.Sample => "Sample",
        RankingStep.WholeGain => "Whole gain",
        _ => Rank.Stages > 1 ? $"Stage {Rank.Stage} of at most {Rank.Stages}" : "Stage 1",
    };
}
