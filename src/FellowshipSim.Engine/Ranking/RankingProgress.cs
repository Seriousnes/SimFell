using System.Globalization;

namespace FellowshipSim.Engine.Ranking;

public sealed record RankingProgress(RankingStep Step, IReadOnlyList<RankPrecision> Stages, double Fraction, RankPrecision? Stage = null, double Share = 0,
    long FightsDone = 0, long FightsExpected = 0, int CandidatesDone = 0, int Candidates = 0, RankingRound? Round = null)
{
    public bool IsComplete(RankPrecision stage) => Step == RankingStep.FullResults || stage < Stage;

    public string Text => Step == RankingStep.Combinations
        ? "Finding the combinations with different stats"
        : $"{RoundText}{StepText}: {DoneText}";

    private string RoundText => Round is { } round ? $"Round {round.Number} of at most {round.Most}, " : "";

    private string DoneText => Step == RankingStep.Candidates
        ? string.Create(CultureInfo.InvariantCulture, $"{CandidatesDone:N0} of {Candidates:N0} candidates, {(int)(Share * Percentage.PerFraction)}%")
        : string.Create(CultureInfo.InvariantCulture, $"{FightsDone:N0} of about {FightsExpected:N0} fights");

    private string StepText => Step switch
    {
        RankingStep.FullResults => "Full results",
        RankingStep.ModifierValues => "Modifier values",
        RankingStep.Sample => "Sample",
        RankingStep.WholeGain => "Whole gain",
        _ => Stage is { } stage ? RankPrecisions.StageTextOf(stage) : "Candidates",
    };
}
