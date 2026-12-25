using FellowshipSim.Core;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Import;
using FellowshipSim.Core.Overrides;
using FellowshipSim.Engine;

namespace FellowshipSim.Tests;

internal static class OverrideBuilds
{
    internal sealed record KindLine(CharacterBuild Build, OverrideRecordName Record, OverrideValueName Value, OverrideKind Kind)
    {
        public string Text => EngineOverrideLine.Format(new EngineOverride(Kind, Record.Slug, Value.Name, Value.Default));
    }

    public static IReadOnlyList<CharacterBuild> WithEveryRecord(string hero)
    {
        int[] relics = [.. Catalog.AllRelicPassives.Select(relic => relic.Items[0].Id)];
        int[] weapons = [.. Catalog.AllWeapons.Select(weapon => weapon.WeaponAbilityId)];
        return
        [
            .. Enumerable.Range(0, Math.Max(relics.Length, weapons.Length)).Select(at => new CharacterBuild
            {
                Name = "x", Hero = hero, PrimaryStat = 1000, Stamina = 500,
                Talents = [.. Catalog.CreateHero(hero).TalentTreeSlots.Select(slot => slot.TalentId)],
                Augmentations = [.. Catalog.AllAugmentations.Select(augmentation => new BuildEntry(augmentation.Id, 2, augmentation.Name))],
                Glyphs = [.. Catalog.AllGlyphs.Select(glyph => new BuildEntry(glyph.Id, 2, glyph.Name))],
                LegendaryItemIds = [.. Catalog.Legendaries(hero).Where(legendary => legendary.ItemIds.Count > 0).Select(legendary => legendary.ItemIds[0])],
                Relic1ItemId = relics[at % relics.Length],
                WeaponAbilityId = weapons[at % weapons.Length],
            }),
            new CharacterBuild { Name = "x", Hero = hero, PrimaryStat = 1000, Stamina = 500 },
        ];
    }

    public static KindLine? LineOf(OverrideKind kind)
    {
        foreach (var build in WithEveryRecord("Rime").Concat(Catalog.Heroes.Keys.SelectMany(WithEveryRecord)))
        {
            if (OverrideNames.Of(build).Records(kind) is [var record, ..]) return new KindLine(build, record, record.Values[0], kind);
        }
        return null;
    }
}
