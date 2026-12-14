using FellowshipSim.Core.Domain;

namespace FellowshipSim.Core.Import;

public static class AttributeNames
{
    public const string CriticalStrike = "Critical Strike";
    public const string Haste = "Haste";
    public const string Expertise = "Expertise";
    public const string Spirit = "Spirit";
    public const string Stamina = "Stamina";

    public static string Of(MainStat stat) => stat.ToString();
}
