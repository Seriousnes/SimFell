using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed record BestInBagResult(SimcProfile Base, SimSettings Settings, RankMeasure Measure, BagCounts Counts, IReadOnlyList<BestInBagCandidate> Candidates, RankResult Result)
{
    private const int MostNamesInLabel = 2;

    public SavedRanking ToSaved()
    {
        var byId = Candidates.ToDictionary(c => c.Id);
        return SavedRanking.Of(RankingKind.BestInBag, Measure, Result,
            [.. Result.Rows.Take(SavedRanking.MostRows).Select(r => RowOf(byId[r.CandidateId!.Value]))], Settings, [], Counts);
    }

    private SavedRankingRow RowOf(BestInBagCandidate candidate)
    {
        var names = candidate.Change.ChangedPieces(Base.Build).Select(p => GearItem.Find(Base.Build.Hero, p.ItemId)?.Name).ToList();
        var more = names.Count - MostNamesInLabel;
        return new SavedRankingRow(candidate.Id,
            $"{string.Join(", ", names.Take(MostNamesInLabel))}{(more > 0 ? $" and {more} more" : "")}",
            $"{names.Count} changed {(names.Count == 1 ? "piece" : "pieces")}{(candidate.Combinations > 1 ? $", {candidate.Combinations:N0} combinations with these stats" : "")}",
            candidate.Change, []);
    }
}
