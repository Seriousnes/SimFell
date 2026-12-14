using System.Globalization;
using FellowshipSim.Core.Domain;

namespace FellowshipSim.Engine;

public static class PartyCompositionLine
{
    public const string Default = "default";

    private const int PartCount = 3;

    private const int TanksPart = 0, HealersPart = 1, DpsPart = 2;

    public static string Format(PartyComposition? others) =>
        others is { } counts ? string.Join('/', new[] { counts.Tanks, counts.Healers, counts.Dps }.Select(n => n.ToString(CultureInfo.InvariantCulture))) : Default;

    public static PartyComposition? Parse(string value)
    {
        if (value.Trim().Equals(Default, StringComparison.OrdinalIgnoreCase)) return null;
        var parts = value.Split('/');
        if (parts.Length != PartCount) throw Problem(value);
        var counts = new int[PartCount];
        for (var i = 0; i < PartCount; i++)
        {
            if (!int.TryParse(parts[i].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out counts[i])) throw Problem(value);
        }
        var others = new PartyComposition(counts[TanksPart], counts[HealersPart], counts[DpsPart]);
        return others.Count == PartyMemberLine.Members ? others : throw Problem(value);
    }

    private static FormatException Problem(string value) => new(
        $"'{value}' is not '{Default}' or <tanks>/<healers>/<dps>: the roles of the {PartyMemberLine.Members} members besides the hero, as whole numbers adding up to {PartyMemberLine.Members}");
}
