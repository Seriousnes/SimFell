using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public static class ModifierValues
{
    public static RankStage Stage { get; } = new(TargetError: 0.2, MostFights: 20_000, MostSurvivors: int.MaxValue);

    public static IReadOnlyList<ModifierChange> Changes(CharacterBuild build)
    {
        var worn = new BuildModifiers(build).All();
        return [.. worn.Keys.Select(m => new ModifierChange(m, -1)),
            .. BuildModifiers.Options(build.Hero).Where(o => o.Value > 0 && !worn.ContainsKey(o.Key)).Select(o => new ModifierChange(o.Key, 1))];
    }

    public static async Task<IReadOnlyDictionary<Modifier, double>> MeasureAsync(ISimEngine engine, SimcProfile profile, SimSettings settings,
        RankMeasure measure, IProgress<RankProgress>? progress = null, CancellationToken ct = default)
    {
        var changes = Changes(profile.Build);
        var candidates = changes.Select((change, i) => new RankCandidate(i, new BuildChange(Modifiers: [change]))).ToList();
        var result = await engine.RankAsync(new RankRequest(profile, settings with { Iterations = 1, TargetError = 0 }, candidates,
            new RankOptions([Stage], measure, FullResults: 0)), progress, ct);
        return result.Rows.ToDictionary(row => changes[row.CandidateId!.Value].Modifier,
            row => changes[row.CandidateId!.Value].Count * RankComparison.Gain(measure, row, result.Base));
    }
}
