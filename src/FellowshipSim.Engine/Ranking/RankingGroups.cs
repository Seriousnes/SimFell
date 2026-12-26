using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public static class RankingGroups
{
    public static IReadOnlyList<RankingLine> Lines(SavedRanking ranking, CharacterBuild build)
    {
        var rows = ranking.Rows.ToDictionary(r => r.Id);
        var reports = ranking.Result.Results.Select(r => r.CandidateId).ToHashSet();
        var best = ranking.Result.Rows.FirstOrDefault();
        return [.. ranking.Result.Rows.Select((result, i) => new RankingLine(i + 1, result, rows[result.CandidateId!.Value],
            rows[result.CandidateId.Value].Change.ChangedPieces(build), i > 0 && RankComparison.TiesTheBest(result, best!), reports.Contains(result.CandidateId)))];
    }

    public static IReadOnlyList<RankingGroup> By(RankingGrouping grouping, IReadOnlyList<RankingLine> lines, RunGains? drops = null)
    {
        if (grouping == RankingGrouping.Dungeon && drops != null)
        {
            return [.. drops.Dungeons.Select(d => new RankingGroup(d.Name, [.. lines.Where(l => l.Row.Dungeons.Contains(d.Name))], d))
                .OrderByDescending(g => g.Gain!.Offered).ThenByDescending(g => g.Gain!.ExpectedGain).ThenBy(g => g, Comparer<RankingGroup>.Create(ComparePlaces))];
        }
        var groups = grouping == RankingGrouping.Dungeon
            ? lines.SelectMany(l => l.Row.Dungeons).Distinct().Select(d => new RankingGroup(d, [.. lines.Where(l => l.Row.Dungeons.Contains(d))]))
            : lines.GroupBy(l => GearSlots.Kind(l.Pieces[0].Slot)).Select(g => new RankingGroup(GearSlots.Label(g.First().Pieces[0].Slot), [.. g]));
        return [.. groups.Where(g => g.Lines.Count > 0).Order(Comparer<RankingGroup>.Create(ComparePlaces))];
    }

    public static IReadOnlyList<RankingGroup> OfBag(SavedRanking ranking, IReadOnlyList<RankingLine> lines, bool preferFewestChanges = true)
    {
        var worn = ranking.Result.Base;
        var better = lines.Count > 0 && RankComparison.Verdict(ranking.Measure, lines[0].Result, worn) > 0;
        var ties = lines.Where(l => better ? l.Place == 1 || l.TiesTheBest : RankComparison.Tie(l.Result, worn)).ToList();
        var title = !better ? ties.Count == 0 ? "The best: the gear worn" : "Ties of the gear worn" : ties.Count == 1 ? "The best" : "The best and its ties";
        var order = preferFewestChanges ? " The row with the fewest changed pieces is first." : "";
        var explanation = !better && ties.Count == 0 ? null : !better ? $"Chance could explain the difference between each of these rows and the gear worn.{order}"
            : ties.Count == 1 ? null : $"Sidegrades: chance could explain the difference between each of these rows and the best.{order}";
        return
        [
            .. new RankingGroup[]
            {
                new(title, [.. preferFewestChanges ? InOrderOfChanges(ties) : ties], Explanation: explanation, CurrentBuildAt: better ? null : 0),
                new("Other combinations", [.. lines.Except(ties)]),
            }.Where(g => g.Lines.Count > 0 || g.CurrentBuildAt != null),
        ];
    }

    public static IEnumerable<RankingLine> InOrderOfChanges(IEnumerable<RankingLine> lines) => lines.OrderBy(l => l.Pieces.Count).ThenBy(l => l.Place);

    private static int ComparePlaces(RankingGroup first, RankingGroup second)
    {
        foreach (var (left, right) in first.Lines.Zip(second.Lines))
        {
            if (left.Place != right.Place) return left.Place.CompareTo(right.Place);
        }
        return second.Lines.Count.CompareTo(first.Lines.Count);
    }
}
