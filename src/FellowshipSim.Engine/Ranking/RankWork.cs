namespace FellowshipSim.Engine.Ranking;

public sealed record RankWork(int Index, RankCandidate? Candidate, int Stage, TargetErrorMoments Moments, int MostChunks);
