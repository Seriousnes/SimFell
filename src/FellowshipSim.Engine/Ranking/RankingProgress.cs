using System.Globalization;

namespace FellowshipSim.Engine.Ranking;

public sealed record RankingProgress(RankingStep Step, int StagesBefore, int Stages, RankProgress Rank)
{
    public double Fraction =>
        (StagesBefore + Rank.Stage - 1 + (Rank.FightsExpected > 0 ? Math.Min(1, (double)Rank.FightsDone / Rank.FightsExpected) : 0)) / Stages;

    public string Text => string.Format(CultureInfo.InvariantCulture, "{0}: {1:N0} of about {2:N0} fights",
        Step == RankingStep.ModifierValues ? "Modifier values" : $"Stage {Rank.Stage} of {Rank.Stages}", Rank.FightsDone, Rank.FightsExpected);
}
