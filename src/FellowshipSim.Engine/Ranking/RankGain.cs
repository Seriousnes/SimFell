namespace FellowshipSim.Engine.Ranking;

public readonly record struct RankGain(RankMeasure Measure, double Percent, double MarginPercent)
{
    public int Verdict => Math.Abs(Percent) <= MarginPercent ? 0 : Math.Sign(Percent);
}
