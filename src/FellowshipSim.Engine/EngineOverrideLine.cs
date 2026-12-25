using System.Globalization;
using FellowshipSim.Core.APL;
using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Engine;

public static class EngineOverrideLine
{
    public const string Prefix = SimProfile.Override + ".";

    public const string KeyProblem = "an override is " + Prefix + "<kind>.<record>.<value>=<number>";

    private const char Separator = '.';

    private const int KeyParts = 4;

    private const int KindPart = 1, RecordPart = 2, ValuePart = 3;

    private static readonly OverrideKind[] Kinds = Enum.GetValues<OverrideKind>();

    public static IReadOnlyList<string> KindNames { get; } = [.. Kinds.Select(IncomingHitLine.WordOf)];

    public static bool IsKey(string key) => key.StartsWith(Prefix, StringComparison.Ordinal);

    public static bool NamesSameValue(string firstKey, string secondKey)
    {
        var first = firstKey.Split(Separator);
        var second = secondKey.Split(Separator);
        return first.Length == KeyParts && second.Length == KeyParts && first[KindPart] == second[KindPart] && first[ValuePart] == second[ValuePart]
            && AplNames.SameName(first[RecordPart], second[RecordPart]);
    }

    public static string Key(EngineOverride entry) =>
        string.Join(Separator, SimProfile.Override, IncomingHitLine.WordOf(entry.Kind), entry.Record, entry.Value);

    public static string Format(EngineOverride entry) => $"{Key(entry)}={AbilityFields.Text(entry.Amount)}";

    public static EngineOverride Parse(string line)
    {
        var assignAt = line.IndexOf('=');
        var parts = assignAt < 0 ? [] : line[..assignAt].Trim().Split(Separator);
        if (parts.Length != KeyParts || parts[0] != SimProfile.Override) throw new FormatException(KeyProblem);
        var kindAt = KindNames.ToList().IndexOf(parts[KindPart]);
        if (kindAt < 0) throw new FormatException($"'{parts[KindPart]}' is no kind of override ({string.Join(", ", KindNames)})");
        return new EngineOverride(Kinds[kindAt], parts[RecordPart], parts[ValuePart], Number(line[(assignAt + 1)..].Trim()));
    }

    private static double Number(string value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)
            ? number
            : throw new FormatException($"'{value}' is not a number");
}
