using System.Globalization;

namespace FellowshipSim.Engine.Ranking;

public sealed record RankingProgress(RankingStep Step, int StagesBefore, int Stages, RankProgress Rank)
{
    public double Fraction =>
        (StagesBefore + Rank.Stage - 1 + (Rank.FightsExpected > 0 ? Math.Min(1, (double)Rank.FightsDone / Rank.FightsExpected) : 0)) / Stages;

    public string Text => Step == RankingStep.Combinations
        ? "Finding the combinations with different stats"
        : string.Format(CultureInfo.InvariantCulture, "{0}: {1:N0} of about {2:N0} fights", StepText, Rank.FightsDone, Rank.FightsExpected);

    private string StepText => Step switch
    {
        RankingStep.ModifierValues => "Modifier values",
        RankingStep.Sample => "Sample",
        _ => $"Stage {Rank.Stage} of {Rank.Stages}",
    };
}
