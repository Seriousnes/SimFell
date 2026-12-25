using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Customization;

public readonly record struct GearCapacity(int ArmorPieces, int OtherPieces, bool Weapon)
{
    public const int ArmorPiecesWithoutGearLines = 6;

    public static IReadOnlyList<GearSlot> ArmorSlots { get; } =
        [GearSlot.Head, GearSlot.Shoulders, GearSlot.Back, GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet];

    private static readonly int OtherSlots = GearSlots.All.Count - ArmorSlots.Count;

    public static GearCapacity Most { get; } = new(ArmorSlots.Count, OtherSlots, Weapon: true);

    public int Pieces => ArmorPieces + OtherPieces;

    public static GearCapacity Of(CharacterBuild build) =>
        new(build.Gear.Count == 0 ? ArmorPiecesWithoutGearLines : Math.Max(0, ArmorSlots.Count - build.LegendariesWorn()), OtherSlots, build.WeaponAbilityId != 0);
}
