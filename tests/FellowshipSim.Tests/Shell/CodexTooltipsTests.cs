using System.Text.Json;
using FellowshipSim.Core;
using FellowshipSim.Core.APL;
using FellowshipSim.Core.Import;
using FellowshipSim.UI.Build;

namespace FellowshipSim.Tests.Shell;

public class CodexTooltipsTests
{
    private static BuildEditor Rime() => new(new CharacterBuild
    {
        Hero = "Rime",
        Name = "Tooltips",
        PrimaryStat = 4000,
        CritRating = 500,
        HasteRating = 600,
        ExpertiseRating = 700,
        SpiritRating = 800,
    });

    private static double Rating(JsonElement request, string stat) =>
        request.GetProperty("stats").GetProperty(stat).GetProperty("rating")[0].GetDouble();

    [Fact]
    public void An_ability_tooltip_asks_the_codex_with_the_builds_total_stats()
    {
        var editor = Rime();

        var tooltip = CodexTooltips.Ability(editor, 1031);

        Assert.Equal("https://codex.fellowshipanalyzer.com/api/ability/1031/tooltip", tooltip.Address);
        var request = JsonDocument.Parse(tooltip.Request).RootElement;
        Assert.Equal("Rime", request.GetProperty("hero").GetString());
        Assert.Equal(Math.Round(editor.TotalMainStat), Rating(request, "Intellect"));
        Assert.Equal(Math.Round(editor.TotalRating(RatedStat.Crit)), Rating(request, "Critical Strike"));
        Assert.Equal(Math.Round(editor.TotalRating(RatedStat.Haste)), Rating(request, "Haste"));
        Assert.Equal(Math.Round(editor.TotalRating(RatedStat.Expertise)), Rating(request, "Expertise"));
        Assert.Equal(Math.Round(editor.TotalRating(RatedStat.Spirit)), Rating(request, "Spirit"));
        Assert.Equal(Math.Round(editor.TotalStamina), Rating(request, "Stamina"));
        Assert.True(Rating(request, "Intellect") > 4000);
    }

    [Fact]
    public void An_ability_tooltip_is_changed_by_the_builds_talent_193_and_legendary_power()
    {
        var legendary = Catalog.Legendaries("Rime").First(l => l.ItemIds.Count > 0);
        var editor = Rime();
        editor.Build.Talents.Add(193);
        editor.Build.LegendaryItemIds.Add(legendary.ItemIds[0]);

        var request = JsonDocument.Parse(CodexTooltips.Ability(editor, 1031).Request).RootElement;

        var sources = request.GetProperty("changedBy").EnumerateArray()
            .Select(s => $"{s.GetProperty("type").GetString()}:{s.GetProperty("id").GetInt32()}").ToList();
        Assert.Equal(["talent:193", $"legendary-power:{legendary.LegendaryPowerId}"], sources);
    }

    [Fact]
    public void An_ability_tooltip_of_a_build_with_no_talent_or_legendary_has_no_change_source()
    {
        var request = JsonDocument.Parse(CodexTooltips.Ability(Rime(), 1031).Request).RootElement;

        Assert.False(request.TryGetProperty("changedBy", out _));
    }

    [Fact]
    public void A_tooltip_request_leaves_out_what_it_does_not_state()
    {
        var tooltip = CodexTooltips.Glyph(700, 0);

        Assert.Equal("https://codex.fellowshipanalyzer.com/api/glyph/700/tooltip", tooltip.Address);
        Assert.Equal("{}", tooltip.Request);
    }

    [Fact]
    public void An_item_tooltip_states_the_item_level_and_the_tempers()
    {
        var item = GearItem.Of("Rime").First(i => i.MaxTempers > 0);

        var request = JsonDocument.Parse(CodexTooltips.Item("Rime", item, item.MaxTempers + 1).Request).RootElement;

        Assert.Equal(item.ItemLevel, request.GetProperty("itemLevel").GetInt32());
        Assert.Equal(item.MaxTempers, request.GetProperty("upgrades").GetInt32());
    }

    [Fact]
    public void Rimes_action_list_vocabulary_names_bursting_ice_by_its_ability_id_1031()
    {
        var vocabulary = AplVocabulary.For("Rime");

        Assert.Equal(1031, vocabulary.Abilities.Single(a => a.Name == "Bursting Ice").AbilityId);
    }
}
