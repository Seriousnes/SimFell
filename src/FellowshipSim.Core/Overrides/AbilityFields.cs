using System.Globalization;

namespace FellowshipSim.Core.Overrides;

public static class AbilityFields
{
    public const string NumberRange = "a number of at least 0";

    private const string WholeNumberRange = "a whole number of at least 1";

    public const string LeastWholeNumberRange = "a whole number from 0 to 2147483647";

    public const string WholeNumber = "a whole number";

    private readonly record struct Row(AbilityField Field, string Slug, bool IsWhole = false);

    private static readonly Row[] Rows =
    [
        new(AbilityField.Coefficient, "coefficient"),
        new(AbilityField.CastTime, "cast_time"),
        new(AbilityField.Cooldown, "cooldown"),
        new(AbilityField.Charges, "charges", IsWhole: true),
        new(AbilityField.DamageMultiplier, "damage_multiplier"),
    ];

    public static IReadOnlyList<AbilityField> All { get; } = [.. Rows.Select(row => row.Field)];

    public static AbilityField? Find(string slug)
    {
        foreach (var row in Rows)
        {
            if (row.Slug == slug) return row.Field;
        }
        return null;
    }

    public static string Slug(AbilityField field) => RowOf(field).Slug;

    public static string Range(AbilityField field) => RowOf(field).IsWhole ? WholeNumberRange : NumberRange;

    public static bool InRange(AbilityField field, double amount) => RowOf(field).IsWhole
        ? double.IsInteger(amount) && amount is >= 1 and <= int.MaxValue
        : double.IsFinite(amount) && amount >= 0;

    public static string Text(double amount) => amount.ToString(CultureInfo.InvariantCulture);

    private static Row RowOf(AbilityField field) => Array.Find(Rows, row => row.Field == field);
}
