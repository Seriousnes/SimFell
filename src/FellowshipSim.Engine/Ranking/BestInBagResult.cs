using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed record BestInBagResult(SimcProfile Base, SimSettings Settings, RankFocus Focus, BagCounts Counts, IReadOnlyList<BestInBagCandidate> Candidates, RankResult Result)
{
    private const int MostNamesInLabel = 2;

    private IReadOnlyList<string> Notes => Counts.Screen is { LimitReached: true } screen
        ? [$"{screen.Reaching:N0} candidates could be the best by the fit's error, and one run can rank the best {screen.Picked:N0} of them. Lock a slot or uncheck items to rank them all."]
        : [];

    public SavedRanking ToSaved()
    {
        var byId = Candidates.ToDictionary(c => c.Id);
        return SavedRanking.Of(RankingKind.BestInBag, Focus, Result,
            [.. Result.Rows.Take(SavedRanking.MostRows).Select(r => RowOf(byId[r.CandidateId!.Value]))], Settings, Notes, Counts);
    }

    private SavedRankingRow RowOf(BestInBagCandidate candidate)
    {
        var names = candidate.Change.ChangedPieces(Base.Build).Select(p => GearItem.Find(Base.Build.Hero, p.ItemId)?.Name).ToList();
        var others = names.Count - MostNamesInLabel;
        return new SavedRankingRow(candidate.Id,
            $"{string.Join(", ", names.Take(MostNamesInLabel))}{(others > 0 ? $" +{others}" : "")}",
            $"{names.Count} changed {(names.Count == 1 ? "piece" : "pieces")}{(candidate.Combinations > 1 ? $", {candidate.Combinations:N0} combinations with these stats" : "")}",
            candidate.Change, []);
    }
}
