using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.UI.Jobs;

public static class RankingGroups
{
    public static IReadOnlyList<RankingLine> Lines(SavedRanking ranking, CharacterBuild build)
    {
        var rows = ranking.Rows.ToDictionary(r => r.Id);
        var reports = ranking.Result.Results.Select(r => r.CandidateId).ToHashSet();
        var best = ranking.Result.Rows.FirstOrDefault();
        return [.. ranking.Result.Rows.Select((result, i) => new RankingLine(i + 1, result, rows[result.CandidateId!.Value],
            rows[result.CandidateId.Value].Change.ChangedPieces(build), i > 0 && RankComparison.Tie(result, best!), reports.Contains(result.CandidateId)))];
    }

    public static IReadOnlyList<RankingGroup> By(RankingGrouping grouping, IReadOnlyList<RankingLine> lines)
    {
        var groups = grouping == RankingGrouping.Dungeon
            ? lines.SelectMany(l => l.Row.Dungeons).Distinct().Select(d => new RankingGroup(d, [.. lines.Where(l => l.Row.Dungeons.Contains(d))]))
            : lines.GroupBy(l => GearSlots.Label(l.Pieces[0].Slot)).Select(g => new RankingGroup(g.Key, [.. g]));
        return [.. groups.Where(g => g.Lines.Count > 0).Order(Comparer<RankingGroup>.Create(ComparePlaces))];
    }

    private static int ComparePlaces(RankingGroup first, RankingGroup second)
    {
        foreach (var (left, right) in first.Lines.Zip(second.Lines))
        {
            if (left.Place != right.Place) return left.Place.CompareTo(right.Place);
        }
        return second.Lines.Count.CompareTo(first.Lines.Count);
    }
}
