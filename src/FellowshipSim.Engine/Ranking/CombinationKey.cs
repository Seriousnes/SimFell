using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public readonly record struct CombinationKey(GearStats Stats, int WeaponAbilityId, RelicIds Relics, LegendaryIds Legendaries, int Armor)
{
    public static CombinationKey Of(GearItem item, int tempers, bool armorCounts) => new(
        item.StatsAt(tempers),
        item.WeaponAbilityId,
        item.Kind == GearKind.Relic ? RelicIds.Of(item.Id) : default,
        item.Legendary ? LegendaryIds.Of(item.Id) : default,
        armorCounts ? item.Armor : 0);

    public static CombinationKey operator +(CombinationKey left, CombinationKey right) => new(
        left.Stats + right.Stats,
        left.WeaponAbilityId + right.WeaponAbilityId,
        left.Relics + right.Relics,
        left.Legendaries + right.Legendaries,
        left.Armor + right.Armor);
}
