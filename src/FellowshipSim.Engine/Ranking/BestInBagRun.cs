using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public static class BestInBagRun
{
    public const string EmptyBagProblem = "The bag is empty: add the items you own on the Hero tab.";

    public const string NoCandidatesProblem = "The items picked have no combination besides the gear worn.";

    private const int MostSlotsNamed = 3;

    private readonly record struct SlotOptions(string Label, int Options);

    private sealed record DistinctCandidates(IReadOnlyList<BagCandidate> BesidesWorn, int Distinct);

    public static string? ProblemOf(CharacterBuild build, BagSelection selection)
    {
        if (build.Gear.Count == 0) return DroptimizerRun.NoGearProblem;
        if (build.Bag.Count == 0) return EmptyBagProblem;
        var combinations = BagCombinations.Count(selection);
        if (combinations > BagCombinations.CombinationLimit)
            return $"The bag has {combinations:N0} combinations, and the limit is {BagCombinations.CombinationLimit:N0}. {SlotsToReduce(selection)}";
        if (selection.Options.Values.Any(o => o.Count > BagCandidate.MostOptions))
            return $"A slot has at most {BagCandidate.MostOptions} options. {SlotsToReduce(selection)}";
        return combinations == 0 || selection.Options.Values.SelectMany(o => o).All(p => selection.Worn.Any(w => w with { Slot = p.Slot } == p))
            ? NoCandidatesProblem
            : null;
    }

    public static async Task<BestInBagResult> RunAsync(ISimEngine engine, SimcProfile profile, SimSettings settings, BagPicks picks, int candidateLimit,
        RankOptions? options = null, IProgress<RankingProgress>? progress = null, CancellationToken ct = default)
    {
        var worn = profile with { Build = profile.Build.WearingWholeGear() };
        var selection = picks.SelectionOf(worn.Build, settings.MaxLegendaries);
        if (ProblemOf(profile.Build, selection) is { } problem) throw new SimEngineException(problem);

        var ranked = options ?? DroptimizerRun.OptionsFor(worn.Build.Hero, settings);
        var bag = Enumerate(worn.Build, selection, settings, ct);
        var simmed = bag.BesidesWorn;
        if (simmed.Count == 0) throw new SimEngineException(NoCandidatesProblem);
        if (simmed.Count > candidateLimit)
            throw new SimEngineException($"The bag has {simmed.Count:N0} candidates with different stats, and the limit is {candidateLimit:N0}. {SlotsToReduce(selection)}");

        var changesCapacity = ChangesCapacity(worn.Build, selection, simmed);
        var stagesBefore = changesCapacity ? 1 : 0;
        var stages = stagesBefore + ranked.Stages.Count;
        var values = changesCapacity
            ? await ModifierValues.MeasureAsync(engine, worn, settings, ranked.Measure, ProgressOf(RankingStep.ModifierValues, 0), ct)
            : new Dictionary<Modifier, double>();
        var candidates = simmed.Select((c, i) => new BestInBagCandidate(i + 1, c.Combinations, c.ToChange(selection, worn.Build, values))).ToList();
        var result = await engine.RankAsync(
            new RankRequest(worn, settings, [.. candidates.Select(c => new RankCandidate(c.Id, c.Change))], ranked),
            ProgressOf(RankingStep.Candidates, stagesBefore), ct);
        return new BestInBagResult(worn, settings, ranked.Measure, new BagCounts(BagCombinations.Count(selection), bag.Distinct, candidates.Count), candidates, result);

        IProgress<RankProgress>? ProgressOf(RankingStep step, int before) =>
            progress == null ? null : new RankingStepProgress(step, before, stages, progress);
    }

    private static DistinctCandidates Enumerate(CharacterBuild worn, BagSelection selection, SimSettings settings, CancellationToken ct)
    {
        var role = GameHeroData.ByName(worn.Hero)?.Role ?? Role.Dps;
        var armorCounts = role != Role.Dps || settings.IncomingDamageFor(role);
        var keys = new CombinationKeys(selection, armorCounts);
        var wornAlone = BagSelection.For(worn, BagPicks.Every.LeftOut, GearSlots.All.ToHashSet(), selection.MaxLegendaries);
        var wornKey = new CombinationKeys(wornAlone, armorCounts).Of(new BagCandidate(0, 1));
        var distinct = BagCombinations.Distinct(selection, armorCounts, ct);
        return new DistinctCandidates([.. distinct.Where(c => keys.Of(c) != wornKey)], distinct.Count);
    }

    private static bool ChangesCapacity(CharacterBuild worn, BagSelection selection, IReadOnlyList<BagCandidate> candidates)
    {
        var capacity = GearCapacity.Of(worn);
        return candidates.Any(c => GearCapacity.Of(new BuildChange(Gear: c.Pieces(selection)).ApplyTo(worn)) != capacity);
    }

    private static string SlotsToReduce(BagSelection selection)
    {
        var slots = selection.Options.GroupBy(o => GearSlots.Kind(o.Key)).Select(k => new SlotOptions(GearSlots.Label(k.First().Key), k.Max(o => o.Value.Count)))
            .Where(s => s.Options > 1).OrderByDescending(s => s.Options).Take(MostSlotsNamed).Select(s => $"{s.Label} ({s.Options})");
        return $"The slots with the most options: {string.Join(", ", slots)}.";
    }
}
