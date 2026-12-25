namespace FellowshipSim.Core.Import;

public sealed record GearItem(int Id, string Name, GearKind Kind, int ItemLevel, int MaxTempers, int StaminaPerTemper, bool Legendary,
    int WeaponAbilityId, GearStats Stats, int Armor, string[] Dungeons, string Icon)
{
    public const int StatPerTemper = 1;

    public string? WeaponPower => GameHeroData.WeaponAbilityNames.GetValueOrDefault(WeaponAbilityId);

    public GearStats StatsAt(int tempers)
    {
        var applied = Math.Clamp(tempers, 0, MaxTempers);
        return Stats.Raised(applied * StatPerTemper, applied * StaminaPerTemper);
    }

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<GearItem>> ItemsByHero = GameGearData.Items
        .ToDictionary(h => h.Key, h => WithWornArmor(h.Key, h.Value), StringComparer.OrdinalIgnoreCase);

    private static IReadOnlyList<GearItem> WithWornArmor(string hero, IReadOnlyList<GearItem> items) => BuildHeroes.Create(hero).WeaponHasArmor
        ? items
        : [.. items.Select(i => i.Kind == GearKind.Weapon ? i with { Armor = 0 } : i)];

    public static IReadOnlyList<GearItem> Of(string hero) => ItemsByHero.GetValueOrDefault(hero) ?? [];

    public static IReadOnlyList<string> DungeonsOf(string hero) => [.. Of(hero).SelectMany(i => i.Dungeons).Distinct().Order(StringComparer.Ordinal)];

    public static GearItem? Find(string hero, int id) => Of(hero).FirstOrDefault(i => i.Id == id);
}
