using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Customization.Gems;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Ranking;
using FellowshipSim.UI.Shared;

namespace FellowshipSim.UI.Build;

public sealed record CustomizationEntry(string Name, string? IconUrl, CodexTooltip? Tooltip)
{
    public static CustomizationEntry Of(string hero, CustomizationCount customization)
    {
        var id = customization.Id;
        var catalog = BuildCatalog.For(hero);
        return customization.Kind switch
        {
            CustomizationKind.Gems when GemItem.Find(id) is { } gem => new(gem.Name, BuildCatalog.GemIconUrl(gem), CodexTooltips.Gem(id)),
            CustomizationKind.GemPower => new(NameOf(ModifierKind.GemPower), BuildCatalog.GemIconUrl((GemColor)id), null),
            CustomizationKind.StatEnchants => new(NameOf(ModifierKind.StatEnchant), GameIcons.StatEnchants.GetValueOrDefault(id), CodexTooltips.Enchant(hero, id)),
            CustomizationKind.Glyphs => new(NameOf(ModifierKind.Glyph), IconOf(catalog.Glyphs), CodexTooltips.Glyph(id, customization.Count)),
            CustomizationKind.Sigils => new(NameOf(ModifierKind.Sigil), IconOf(catalog.Sigils), CodexTooltips.Sigil(id)),
            CustomizationKind.Aspects => new(NameOf(ModifierKind.Aspect), IconOf(catalog.Aspects), CodexTooltips.Aspect(id)),
            _ => new(NameOf(ModifierKind.Aspect), IconOf(catalog.ProtectiveEnchants), CodexTooltips.ProtectiveEnchant(id)),
        };

        string NameOf(ModifierKind kind) => ModifierNames.Of(hero, new Modifier(kind, id));

        string? IconOf(IReadOnlyList<BuildOption> options) => options.FirstOrDefault(o => o.Id == id)?.IconUrl;
    }
}
