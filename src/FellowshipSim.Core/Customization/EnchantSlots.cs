using FellowshipSim.Core.Customization.ProtectiveEnchants;
using FellowshipSim.Core.Customization.StatEnchants;

namespace FellowshipSim.Core.Customization;

public static class EnchantSlots
{
    public const int SlotsPerPiece = 3;

    public const int MostOfAKindPerPiece = 2;

    public const int WeaponSigils = 2;
    public const int WeaponStatEnchants = 2;
    public const int WeaponAspects = 1;

    public const double RatingPerStatEnchant = StatEnchant.RatingPerEnchant;

    public static int Limit(EnchantSlot slot, GearCapacity capacity) => slot == EnchantSlot.Protective
        ? ProtectiveEnchant.MaxPerBuild
        : GearFit.GearLimit(slot, capacity) + GearFit.WeaponLimit(slot, capacity);

    public static int WeaponTotal(GearCapacity capacity) => GearFit.Kinds.Sum(k => GearFit.WeaponLimit(k, capacity));

    public static int TotalLimit(GearCapacity capacity) => SlotsPerPiece * capacity.Pieces + WeaponTotal(capacity);

    public static EnchantSlot Of(ModifierKind kind) => kind switch
    {
        ModifierKind.StatEnchant => EnchantSlot.StatEnchants,
        ModifierKind.GemPower => EnchantSlot.Gems,
        ModifierKind.Glyph => EnchantSlot.Glyphs,
        ModifierKind.Sigil => EnchantSlot.Sigils,
        _ => EnchantSlot.Aspects,
    };

    public static string Name(EnchantSlot slot) => slot switch
    {
        EnchantSlot.StatEnchants => "stat enchants",
        EnchantSlot.Gems => "gem power bonuses",
        EnchantSlot.Aspects => "aspect ranks",
        EnchantSlot.Sigils => "sigil ranks",
        EnchantSlot.Glyphs => "glyph ranks",
        _ => "protective enchants",
    };
}
