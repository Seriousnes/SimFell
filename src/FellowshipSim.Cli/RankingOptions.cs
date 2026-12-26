using System.Globalization;
using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.Cli;

public sealed record RankingOptions(RankingKind Kind, DungeonRun Run, IReadOnlyList<string>? From, IReadOnlySet<int> LeftOut, IReadOnlySet<GearSlot> Locked,
    CustomizationOptions Customizations, int? Candidates, string? Focus = null)
{
    public static CandidateLimits Limits => CandidateLimits.Desktop;

    public int CandidateLimitFor(SimProfile sim) => Candidates ?? Limits.For(FocusFor(sim));

    public RankFocus FocusFor(SimProfile sim)
    {
        var hero = sim.Profile.Build.Hero;
        if (Focus == null) return RankFocus.DefaultOf(hero, sim.Settings);
        var focuses = RankFocus.AllOf(hero, sim.Settings);
        return CliNames.Find(focuses, NameOf, Focus)
            ?? throw new CliUsageException($"--focus of this {hero} sim is {string.Join(", ", focuses.Select(NameOf))}, not '{Focus}'.");
    }

    public static string NameOf(RankFocus focus) => focus.Name.ToLowerInvariant();

    public string? WarningFor(SimProfile sim, CandidateLimits limits)
    {
        var (profile, settings, _) = sim;
        if (Kind != RankingKind.Droptimizer || profile.Build.Gear.Count == 0) return null;
        var candidates = DropCandidates.For(profile.Build, Run, DungeonsFor(profile.Build.Hero), settings.DropTempers, settings.MaxLegendaries, new Dictionary<Modifier, double>());
        var limit = limits.For(FocusFor(sim));
        if (candidates.Rows.Count <= limit) return null;
        var threads = settings.DegreeOfParallelism ?? MonteCarloSimulator.DefaultDegreeOfParallelism;
        return $"{RankingCount.Candidates(candidates.Rows.Count, CultureInfo.InvariantCulture)}, above the limit of {limit.ToString("N0", CultureInfo.InvariantCulture)}. {limits.DroptimizerTimeText(profile.Build, settings, candidates, FocusFor(sim), threads, CultureInfo.InvariantCulture)}.";
    }

    public async Task<RankedBuild> RunAsync(ISimEngine engine, SimProfile sim, IProgress<RankingProgress>? progress = null, CancellationToken ct = default)
    {
        var (profile, settings, _) = sim;
        var focus = FocusFor(sim);
        return Kind switch
        {
            RankingKind.Droptimizer => RankedBuild.Of(await DroptimizerRun.RunAsync(engine, profile, settings, Run, DungeonsFor(profile.Build.Hero), focus: focus, progress: progress, ct: ct)),
            RankingKind.BestInBag => RankedBuild.Of(await BestInBagRun.RunAsync(engine, profile, settings, PicksFor(sim), CandidateLimitFor(sim), focus: focus, progress: progress, ct: ct)),
            _ => RankedBuild.Of(await CustomizationRun.RunAsync(engine, profile, settings, Customizations, focus: focus, progress: progress, ct: ct)),
        };
    }

    public IReadOnlyList<string> DungeonsFor(string hero)
    {
        if (From == null) return Run.OfferedTo(hero);
        var dungeons = GearItem.DungeonsOf(hero);
        if (From.Except(dungeons).FirstOrDefault() is { } other)
        {
            throw new CliUsageException($"--from is a dungeon with items of {hero} ({string.Join(", ", dungeons)}), not '{other}'.");
        }
        return [.. dungeons.Where(From.Contains)];
    }

    public BagPicks PicksFor(SimProfile sim)
    {
        var build = sim.Profile.Build;
        if (LeftOut.Count == 0 || build.Bag.Count == 0) return new BagPicks(LeftOut, Locked);
        var items = BagPicks.Every.SelectionOf(build, sim.Settings.MaxLegendaries).Options.Values.SelectMany(o => o).Select(p => p.ItemId).ToHashSet();
        if (LeftOut.Except(items).Select(id => (int?)id).FirstOrDefault() is { } other)
        {
            throw new CliUsageException($"--leave-out is an item of the bag or the gear worn ({string.Join(", ", items.Order().Select(id => $"{id} {GearItem.Find(build.Hero, id)?.Name}"))}), not {other}.");
        }
        return new BagPicks(LeftOut, Locked);
    }
}
