using FellowshipSim.Core.APL;
using FellowshipSim.Core.Import;
using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Engine;

public sealed class OverrideNames
{
    private readonly IReadOnlyList<AbilityOverride> _abilities;

    private OverrideNames(IReadOnlyList<AbilityOverride> abilities) => _abilities = abilities;

    public static OverrideNames Of(CharacterBuild build, EngineOverrides? overrides = null) =>
        new(HeroImporter.ImportForSheet(build, (overrides ?? EngineOverrides.None).WithEveryAbility()).AbilityOverrides);

    public IReadOnlyList<OverrideRecordName> Records(OverrideKind kind) => kind == OverrideKind.Ability
        ?
        [
            .. _abilities.Select(found => found.Ability.Name).DistinctBy(AplNames.Slug)
                .Select(name => new OverrideRecordName(AplNames.Slug(name), name, Values(kind, AplNames.Slug(name))))
                .Where(record => record.Values.Count > 0),
        ]
        : [];

    public string? RecordName(OverrideKind kind, string record) => kind == OverrideKind.Ability && Named(record) is [var found, ..] ? found.Ability.Name : null;

    public IReadOnlyList<OverrideValueName> Values(OverrideKind kind, string record)
    {
        if (kind != OverrideKind.Ability) return [];
        var named = Named(record);
        return
        [
            .. AbilityFields.All.Select(field => new FieldDefaults(field, Defaults(field, named))).Where(found => found.Defaults.Count == 1)
                .Select(found => new OverrideValueName(AbilityFields.Slug(found.Field), found.Defaults[0])),
        ];
    }

    internal IReadOnlyList<AbilityOverride> Named(string record) => [.. _abilities.Where(found => AplNames.NamesAbility(record, found.Ability))];

    internal static IReadOnlyList<double> Defaults(AbilityField field, IReadOnlyList<AbilityOverride> named)
    {
        var defaults = With(field, named).Select(found => found.Defaults[field]);
        return field == AbilityField.Coefficient ? [.. defaults.Distinct()] : [.. defaults.Take(1)];
    }

    internal static IReadOnlyList<AbilityOverride> With(AbilityField field, IReadOnlyList<AbilityOverride> named) =>
        [.. named.Where(found => HasUse(found, field))];

    private static bool HasUse(AbilityOverride found, AbilityField field) => field switch
    {
        AbilityField.DamageMultiplier => found.Ability.DealsOwnDamage,
        AbilityField.CastTime => found.Ability.UsesCastTime && found.Defaults.ContainsKey(field),
        _ => found.Defaults.ContainsKey(field),
    };

    private readonly record struct FieldDefaults(AbilityField Field, IReadOnlyList<double> Defaults);
}
