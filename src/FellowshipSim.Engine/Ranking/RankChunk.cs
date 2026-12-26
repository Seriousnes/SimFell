namespace FellowshipSim.Engine.Ranking;

public sealed record RankChunk(double[] Fights, double UnmitigatedDamage = 0, double Seconds = 0);
