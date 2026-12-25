using FellowshipSim.Core.Import;
using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Engine;

public sealed class OverrideCheck
{
    private readonly OverrideNames _names;
    private readonly string _heroName;
    private readonly EngineOverrides _overrides;

    public OverrideCheck(CharacterBuild build, IReadOnlyList<EngineOverride> overrides)
    {
        _heroName = build.Hero;
        _overrides = EngineOverrides.Of(overrides);
        _names = OverrideNames.Of(build, _overrides);
    }

    public static void ThrowOnProblem(CharacterBuild build, IReadOnlyList<EngineOverride>? overrides)
    {
        if (overrides is not { Count: > 0 }) return;
        var check = new OverrideCheck(build, overrides);
        foreach (var entry in overrides)
        {
            if (check.Problem(entry) is { } problem) throw new SimEngineException($"{EngineOverrideLine.Format(entry)}: {problem.Text}.");
        }
    }

    public static IReadOnlyList<AppliedOverride>? Applied(CharacterBuild build, IReadOnlyList<EngineOverride>? overrides) =>
        overrides is { Count: > 0 } ? new OverrideCheck(build, overrides).Applied() : null;

    public OverrideProblem? Problem(EngineOverride entry)
    {
        var named = _names.Named(entry.Record);
        if (named.Count == 0) return new OverrideProblem(OverridePart.Record, $"{_heroName} has no ability '{entry.Record}'");
        if (AbilityFields.Find(entry.Value) is not { } field)
        {
            var values = _names.Values(entry.Kind, entry.Record).Select(value => value.Name);
            return new OverrideProblem(OverridePart.Value, $"'{entry.Value}' is no value of {entry.Record} ({string.Join(", ", values)})");
        }
        if (!AbilityFields.InRange(field, entry.Amount))
        {
            return new OverrideProblem(OverridePart.Number, $"'{AbilityFields.Text(entry.Amount)}' is not {AbilityFields.Range(field)}");
        }
        var defaults = OverrideNames.Defaults(field, named);
        if (defaults.Count == 1) return null;
        var name = (OverrideNames.With(field, named) is [var first, ..] ? first : named[0]).Ability.Name;
        return new OverrideProblem(OverridePart.Value, defaults.Count > 1
            ? $"{name} has several coefficients ({string.Join(", ", defaults.Select(AbilityFields.Text))})"
            : field == AbilityField.DamageMultiplier
                ? $"{name} deals no damage of its own"
                : $"{name} has no {AppliedOverride.ValueText(AbilityFields.Slug(field))} in this build");
    }

    private IReadOnlyList<AppliedOverride> Applied()
    {
        var applied = new List<AppliedOverride>();
        foreach (var entry in _overrides.Entries)
        {
            if (Problem(entry) != null || AbilityFields.Find(entry.Value) is not { } field) continue;
            var first = OverrideNames.With(field, _names.Named(entry.Record))[0];
            applied.Add(new AppliedOverride(EngineOverrideLine.Key(entry), first.Ability.Name, entry.Value, first.Defaults[field], entry.Amount));
        }
        return applied;
    }
}
