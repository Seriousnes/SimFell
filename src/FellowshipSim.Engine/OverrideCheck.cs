using FellowshipSim.Core.APL;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Import;
using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Engine;

public sealed class OverrideCheck
{
    private readonly Hero _hero;
    private readonly string _heroName;
    private readonly EngineOverrides _overrides;

    public OverrideCheck(CharacterBuild build, IReadOnlyList<EngineOverride> overrides)
    {
        _heroName = build.Hero;
        _overrides = EngineOverrides.Of(overrides);
        _hero = HeroImporter.ImportForSheet(build, _overrides);
    }

    public static void ThrowOnProblem(CharacterBuild build, IReadOnlyList<EngineOverride>? overrides)
    {
        if (overrides is not { Count: > 0 }) return;
        var check = new OverrideCheck(build, overrides);
        foreach (var entry in overrides)
        {
            if (check.Problem(entry) is { } problem) throw new SimEngineException($"{EngineOverrideLine.Format(entry)}: {problem}.");
        }
    }

    public static IReadOnlyList<AppliedOverride>? Applied(CharacterBuild build, IReadOnlyList<EngineOverride>? overrides) =>
        overrides is { Count: > 0 } ? new OverrideCheck(build, overrides).Applied() : null;

    public string? Problem(EngineOverride entry)
    {
        var named = Named(entry);
        if (named.Count == 0) return $"{_heroName} has no ability '{entry.Record}'";
        if (AbilityFields.Find(entry.Value) is not { } field)
        {
            var values = AbilityFields.All.Where(known => With(known, named).Count > 0).Select(AbilityFields.Slug);
            return $"'{entry.Value}' is no value of {entry.Record} ({string.Join(", ", values)})";
        }
        if (!AbilityFields.InRange(field, entry.Amount)) return $"'{AbilityFields.Text(entry.Amount)}' is not {AbilityFields.Range(field)}";
        var having = With(field, named);
        if (having.Count == 0)
        {
            var name = named[0].Ability.Name;
            return field == AbilityField.DamageMultiplier
                ? $"{name} deals no damage of its own"
                : $"{name} has no {AbilityFields.Slug(field).Replace('_', ' ')} in this build";
        }
        if (field != AbilityField.Coefficient) return null;
        var coefficients = having.Select(found => found.Defaults[field]).Distinct().ToList();
        return coefficients.Count == 1
            ? null
            : $"{having[0].Ability.Name} has several coefficients ({string.Join(", ", coefficients.Select(AbilityFields.Text))})";
    }

    private IReadOnlyList<AppliedOverride> Applied()
    {
        var applied = new List<AppliedOverride>();
        foreach (var entry in _overrides.Entries)
        {
            if (Problem(entry) != null || AbilityFields.Find(entry.Value) is not { } field) continue;
            var first = With(field, Named(entry))[0];
            applied.Add(new AppliedOverride(EngineOverrideLine.Key(entry), first.Ability.Name, entry.Value, first.Defaults[field], entry.Amount));
        }
        return applied;
    }

    private IReadOnlyList<AbilityOverride> Named(EngineOverride entry) =>
        [.. _hero.AbilityOverrides.Where(found => AplNames.NamesAbility(entry.Record, found.Ability))];

    private static IReadOnlyList<AbilityOverride> With(AbilityField field, IReadOnlyList<AbilityOverride> named) =>
        [.. named.Where(found => HasUse(found, field))];

    private static bool HasUse(AbilityOverride found, AbilityField field) => field switch
    {
        AbilityField.DamageMultiplier => found.Ability.DealsOwnDamage,
        AbilityField.CastTime => found.Ability.UsesCastTime && found.Defaults.ContainsKey(field),
        _ => found.Defaults.ContainsKey(field),
    };
}
