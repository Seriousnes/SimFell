namespace FellowshipSim.UI.Jobs;

public sealed record RankingGroup(string? Title, IReadOnlyList<RankingLine> Lines);
