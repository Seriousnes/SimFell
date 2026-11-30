using System.Globalization;
using System.Text;
using PartyRole = FellowshipSim.Core.Domain.Role;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine;

/// <summary>
/// A member of the party other than the hero: a <c>party_member=&lt;name&gt;</c> line of a sim's profile and the lines of
/// <see cref="Keys"/> under it, up to the next <c>party_member</c> line (<see cref="SimProfile"/>).
/// <code>
/// party_member=Gwen
/// role=tank
/// hero=Helena
/// primary_stat=1450
/// stamina=1200
/// armor=900
/// crit_rating=410
/// </code>
/// A key the member leaves out is its default: <c>role</c> is the role of the member's hero, <c>hero</c> is the role's
/// <see cref="StandardParty.HeroOf"/>, a member with neither is <see cref="Role.Dps"/>, and each stat is the simulated hero's
/// (<see cref="Resolve"/>). The stats have the hero's keys (<see cref="SimcProfile.StatKeys"/>), each the member's total, every
/// bonus of its gear, gems and talents counted in: <c>stamina</c> the Stamina at which its hero record gives its max health. A
/// member with role tank has <c>damage_taken=&lt;physical auto attack&gt;/&lt;physical&gt;/&lt;magic&gt;</c>, its mitigation
/// shares of the enemies' hits (<see cref="DamageTakenShares"/>), by default its hero's <see cref="TankMemberShares"/>; the key on
/// another member is a problem of its block. Every member has <c>sustain=&lt;share&gt;</c>, the share of each hit left after
/// the heals and absorbs of every player but the simulated hero, by default its hero's
/// (<see cref="TankMemberShares.SustainFor"/>, <see cref="DpsMemberDamageTaken.SustainFor"/>). A name with a comma is quoted. The
/// <c>party_member</c> line also reads the keys after the name, split by commas (<c>party_member=Gwen,role=tank</c>), the form
/// of a profile saved before the blocks. <c>party_member=none</c> is a party of the hero alone, and
/// <see cref="SimProfile.Parse"/> reads it as a profile with an empty <see cref="SimSettings.Party"/>.
/// </summary>
public sealed record PartyMemberLine(string Name, Role? Role = null, string? Hero = null, double? Stamina = null, double? Armor = null,
    DamageTakenShares? DamageTaken = null, double? Sustain = null, double? PrimaryStat = null, double? CritRating = null,
    double? HasteRating = null, double? ExpertiseRating = null, double? SpiritRating = null)
{
    /// <summary>The most members besides the hero in a party.</summary>
    public const int MaxMembers = 4;

    /// <summary>The value of the one line of a party of the hero alone.</summary>
    public const string None = "none";

    public const string RoleKey = "role", HeroKey = "hero", DamageTakenKey = "damage_taken", SustainKey = "sustain";

    /// <summary>The problem of a <c>damage_taken</c> key on a member whose role is not tank.</summary>
    public const string DamageTakenRoleProblem = "damage_taken is for a member with role tank";

    /// <summary>The words of the <c>role</c> key: each <see cref="Domain.Role"/> in lower case.</summary>
    public static IReadOnlyList<string> RoleNames { get; } = [.. Enum.GetNames<PartyRole>().Select(n => n.ToLowerInvariant())];

    /// <summary>Each stat key (<see cref="SimcProfile.StatKeys"/>) with the member's value of it, and the member with a new value.</summary>
    private static readonly Dictionary<string, (Func<PartyMemberLine, double?> Get, Func<PartyMemberLine, double?, PartyMemberLine> With)> Stats = new()
    {
        [SimcProfile.PrimaryStatKey] = (m => m.PrimaryStat, (m, v) => m with { PrimaryStat = v }),
        [SimcProfile.StaminaKey] = (m => m.Stamina, (m, v) => m with { Stamina = v }),
        [SimcProfile.ArmorKey] = (m => m.Armor, (m, v) => m with { Armor = v }),
        [SimcProfile.CritRatingKey] = (m => m.CritRating, (m, v) => m with { CritRating = v }),
        [SimcProfile.HasteRatingKey] = (m => m.HasteRating, (m, v) => m with { HasteRating = v }),
        [SimcProfile.ExpertiseRatingKey] = (m => m.ExpertiseRating, (m, v) => m with { ExpertiseRating = v }),
        [SimcProfile.SpiritRatingKey] = (m => m.SpiritRating, (m, v) => m with { SpiritRating = v }),
    };

    /// <summary>The keys of a member's block, in the order <see cref="Format"/> writes them.</summary>
    public static IReadOnlyList<string> Keys { get; } = [RoleKey, HeroKey, .. SimcProfile.StatKeys, DamageTakenKey, SustainKey];

    /// <summary>The keys of a member's block that are no key of the hero's lines: a line of one before any member is a problem.</summary>
    public static IReadOnlyList<string> MemberOnlyKeys { get; } = [.. Keys.Except(SimcProfile.StatKeys)];

    /// <summary>
    /// The member with every default filled in, the hero's Stamina and Armor being <paramref name="heroStamina"/> and
    /// <paramref name="heroArmor"/>, and its other stats those of <paramref name="heroStats"/> (0 without it). A member with
    /// role tank has <see cref="DamageTaken"/>, by default the <see cref="TankMemberShares"/> of its hero; a member with role
    /// DPS has the <see cref="DpsMemberDamageTaken"/> mitigation of its hero. A member has <see cref="Sustain"/>, by default its
    /// hero's sustain share.
    /// </summary>
    public PartyMemberSpec Resolve(double heroStamina, double heroArmor, StatBlock? heroStats = null)
    {
        string hero = Hero ?? StandardParty.HeroOf(Role ?? PartyRole.Dps);
        var record = GameHeroData.ByName(hero) ?? throw new ArgumentException($"'{hero}' has no hero record");
        var role = Role ?? record.Role;
        var shares = role == PartyRole.Tank ? DamageTaken ?? TankMemberShares.For(record.Name) : null;
        double sustain = Sustain ?? role switch
        {
            PartyRole.Tank => TankMemberShares.SustainFor(record.Name),
            PartyRole.Dps => DpsMemberDamageTaken.SustainFor(record.Name),
            _ => 1.0,
        };
        return new PartyMemberSpec(Name, role, record.Name, Stamina ?? heroStamina, Armor ?? heroArmor, shares,
            role == PartyRole.Dps ? DpsMemberDamageTaken.For(record.Name) : 1.0, sustain,
            PrimaryStat ?? heroStats?.PrimaryStat ?? 0, CritRating ?? heroStats?.CritRating ?? 0, HasteRating ?? heroStats?.HasteRating ?? 0,
            ExpertiseRating ?? heroStats?.ExpertiseRating ?? 0, SpiritRating ?? heroStats?.SpiritRating ?? 0);
    }

    /// <summary>The line of <paramref name="spec"/>, with every key written.</summary>
    public static PartyMemberLine Of(PartyMemberSpec spec) => new(spec.Name, spec.Role, spec.Hero, spec.Stamina, spec.Armor, spec.DamageTaken, spec.Sustain,
        spec.PrimaryStat, spec.CritRating, spec.HasteRating, spec.ExpertiseRating, spec.SpiritRating);

    /// <summary>The member's block: its <c>party_member=</c> line, then a line for each key it gives, one a line.</summary>
    public string Format()
    {
        var s = new StringBuilder(SimProfile.Party).Append('=').Append(Quote(Name)).Append('\n');
        if (Role is { } role) s.Append(RoleKey).Append('=').Append(role.ToString().ToLowerInvariant()).Append('\n');
        if (Hero != null) s.Append(HeroKey).Append('=').Append(Hero).Append('\n');
        foreach (string key in SimcProfile.StatKeys)
        {
            if (Stats[key].Get(this) is { } stat) s.Append(key).Append('=').Append(stat.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
        if (DamageTaken is { } shares) s.Append(DamageTakenKey).Append('=').Append(FormatShares(shares)).Append('\n');
        if (Sustain is { } sustain) s.Append(SustainKey).Append('=').Append(sustain.ToString(CultureInfo.InvariantCulture)).Append('\n');
        return s.ToString();
    }

    /// <summary>
    /// The member of the value after <c>party_member=</c>: its name, and the keys after it split by commas. A
    /// <see cref="FormatException"/> names the problem. Not for <see cref="None"/>.
    /// </summary>
    public static PartyMemberLine Parse(string value) => ParseHead(value, new HashSet<string>()).Checked();

    /// <summary>
    /// <see cref="Parse"/> before <see cref="Checked"/>: the member's block has more lines to read. <paramref name="seen"/> gets
    /// the keys the line gives.
    /// </summary>
    public static PartyMemberLine ParseHead(string value, ISet<string> seen)
    {
        var parts = SplitOptions(value);
        string name = Unquote(parts[0]);
        if (name.Length == 0) throw new FormatException("a party member needs a name");
        var member = new PartyMemberLine(name);
        foreach (string option in parts.Skip(1))
        {
            int eq = option.IndexOf('=');
            if (eq <= 0) throw new FormatException($"expected option=value, not '{option}'");
            member = member.With(option[..eq].Trim(), option[(eq + 1)..].Trim(), seen);
        }
        return member;
    }

    /// <summary>
    /// The member with the line <paramref name="key"/>=<paramref name="value"/> of its block; <paramref name="seen"/> has the
    /// keys the member was given. A <see cref="FormatException"/> names the problem.
    /// </summary>
    public PartyMemberLine With(string key, string value, ISet<string> seen)
    {
        if (!Keys.Contains(key)) throw new FormatException($"'{key}' is not a party member key ({string.Join(", ", Keys)})");
        if (!seen.Add(key)) throw new FormatException($"'{key}' is given twice");
        switch (key)
        {
            case RoleKey:
                int at = RoleNames.ToList().FindIndex(r => r.Equals(value, StringComparison.OrdinalIgnoreCase));
                if (at < 0) throw new FormatException($"'{value}' is not a role ({string.Join(", ", RoleNames)})");
                return this with { Role = Enum.GetValues<PartyRole>()[at] };
            case HeroKey:
                return this with
                {
                    Hero = GameHeroData.ByName(value)?.Name
                           ?? throw new FormatException($"'{value}' is not a hero ({string.Join(", ", GameHeroData.Heroes.Select(h => h.Name))})"),
                };
            case DamageTakenKey: return this with { DamageTaken = ParseShares(value) };
            case SustainKey: return this with { Sustain = NonNegative(value) };
            default: return Stats[key].With(this, NonNegative(value));
        }
    }

    /// <summary>
    /// The member, once its block is read; a <see cref="FormatException"/> of <see cref="DamageTakenRoleProblem"/> for shares on
    /// a member whose role is not tank.
    /// </summary>
    public PartyMemberLine Checked()
    {
        if (DamageTaken == null) return this;
        var role = Role ?? (Hero != null ? GameHeroData.ByName(Hero)!.Role : PartyRole.Dps);
        return role == PartyRole.Tank ? this : throw new FormatException(DamageTakenRoleProblem);
    }

    /// <summary>The text of <paramref name="shares"/>: <c>&lt;physical auto attack&gt;/&lt;physical&gt;/&lt;magic&gt;</c>.</summary>
    public static string FormatShares(DamageTakenShares shares) => string.Join('/',
        new[] { shares.PhysicalAutoAttack, shares.Physical, shares.Magic }.Select(n => n.ToString(CultureInfo.InvariantCulture)));

    /// <summary>The shares of a <c>damage_taken</c> value: three numbers of 0 or more, split by <c>/</c>.</summary>
    public static DamageTakenShares ParseShares(string value)
    {
        var parts = value.Split('/');
        if (parts.Length != 3) throw new FormatException($"'{value}' is not three shares <physical auto attack>/<physical>/<magic>");
        return new DamageTakenShares(NonNegative(parts[0].Trim()), NonNegative(parts[1].Trim()), NonNegative(parts[2].Trim()));
    }

    private static double NonNegative(string value)
    {
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double n) || !double.IsFinite(n)) throw new FormatException($"'{value}' is not a number");
        return n >= 0 ? n : throw new FormatException($"'{value}' is below 0");
    }

    private static List<string> SplitOptions(string value)
    {
        var parts = new List<string>();
        var part = new StringBuilder();
        bool quoted = false;
        foreach (char c in value)
        {
            if (c == '"') quoted = !quoted;
            if (c == ',' && !quoted)
            {
                parts.Add(part.ToString().Trim());
                part.Clear();
            }
            else part.Append(c);
        }
        parts.Add(part.ToString().Trim());
        return parts;
    }

    private static string Unquote(string value) => value.Length >= 2 && value[0] == '"' && value[^1] == '"' ? value[1..^1] : value;

    private static string Quote(string value) => value.Contains(',') || value.Contains('"') || value != value.Trim() || value == None ? $"\"{value}\"" : value;
}
