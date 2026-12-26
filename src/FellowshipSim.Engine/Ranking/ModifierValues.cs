using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public static class ModifierValues
{
    public static RankStage StageFor(string hero, RankMeasure measure, double seconds, int changes) => RankStage.Of(measure, RankPrecision.Medium,
        MeasuredFights.Of(hero, measure).DeviationPercentAt(seconds), changes);

    public static IReadOnlyList<ModifierChange> Changes(CharacterBuild build, IReadOnlySet<ModifierKind>? kinds = null)
    {
        var worn = new BuildModifiers(build).All();
        return [.. worn.Keys.Where(Measured).Select(m => new ModifierChange(m, -1)),
            .. BuildModifiers.Options(build.Hero).Where(o => o.Value > 0 && !worn.ContainsKey(o.Key) && Measured(o.Key)).Select(o => new ModifierChange(o.Key, 1))];

        bool Measured(Modifier modifier) => kinds == null || kinds.Contains(modifier.Kind);
    }

    public static async Task<IReadOnlyDictionary<Modifier, double>> MeasureAsync(ISimEngine engine, SimcProfile profile, SimSettings settings,
        RankMeasure measure, IProgress<RankProgress>? progress = null, CancellationToken ct = default, IReadOnlySet<ModifierKind>? kinds = null,
        IModifierValueStore? store = null)
    {
        var changes = Changes(profile.Build, kinds);
        var stage = StageFor(profile.Build.Hero, measure, settings.DurationSeconds, changes.Count);
        var key = store == null ? "" : ModifierValueKey.Of(ModifierValueKey.EngineVersion, profile, settings, measure, stage, changes);
        if (store != null && await store.FindAsync(key, ct) is { } saved) return saved;
        var candidates = changes.Select((change, i) => new RankCandidate(i, new BuildChange(Modifiers: [change]))).ToList();
        var result = await engine.RankAsync(new RankRequest(profile, settings with { Iterations = 1, TargetError = 0 }, candidates,
            new RankOptions([stage], measure, FullResults: 0)), progress, ct);
        var values = result.Rows.ToDictionary(row => changes[row.CandidateId!.Value].Modifier,
            row => changes[row.CandidateId!.Value].Count * RankComparison.Gain(measure, row, result.Base));
        if (store != null) await store.SaveAsync(key, values, ct);
        return values;
    }
}
