using FellowshipSim.Core.Customization.RelicPassives;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Rime.Abilities;

namespace FellowshipSim.Tests.Functional;

public class RelicAccursedTrophy
{
    [Theory]
    [InlineData("Rime", "Wrath of Winter")]
    [InlineData("Ardeos", "Incinerate")]
    [InlineData("Elarion", "Event Horizon")]
    [InlineData("Gunde", "Bloodbound Spirit")]
    [InlineData("Mara", "Matriarch Macabre")]
    [InlineData("Tariq", "Raging Tempest")]
    public void Accursed_Trophy_Ultimate_Gives_20_Percent_Main_Stat_For_20_Seconds(string hero, string ultimate)
    {
        var fight = StepFights.Of(hero, relics: [AccursedTrophy.RelicItemId]);
        var plainMainStat = fight.MainStat();
        fight.FillResources();

        fight.Cast(ultimate);
        var start = fight.CompletedAt(ultimate);

        using var check = new Checks(fight);
        check.Ratio(1.2, fight.MainStat() / plainMainStat);
        fight.WaitUntil(start + 20 - 0.1);
        check.True(fight.Has(AccursedTrophy.Buff));
        fight.WaitUntil(start + 20 + 0.1);
        check.False(fight.Has(AccursedTrophy.Buff));
    }

    [Fact]
    public void Each_Of_Accursed_Trophys_Applications_Of_Effect_3269_Lasts_20_Seconds_From_Its_Own_Start()
    {
        var fight = StepFights.Of("Rime", relics: [AccursedTrophy.RelicItemId]);
        var plainMainStat = fight.MainStat();
        fight.FillResources();

        fight.Cast<WrathOfWinter>();
        var first = fight.CompletedAt("Wrath of Winter");
        fight.WaitUntil(first + 8);
        fight.Set(Hero.SpiritPoints, 100);
        fight.Cast<WrathOfWinter>();
        var second = fight.CompletedAt("Wrath of Winter");

        using var check = new Checks(fight);
        check.True(second > first + 7);
        check.Ratio(1.44, fight.MainStat() / plainMainStat);
        fight.WaitUntil(first + 20 - 0.1);
        check.Equal(2, fight.Stacks(AccursedTrophy.Buff));
        fight.WaitUntil(first + 20 + 0.1);
        check.Equal(1, fight.Stacks(AccursedTrophy.Buff));
        check.Ratio(1.2, fight.MainStat() / plainMainStat);
        fight.WaitUntil(second + 20 - 0.1);
        check.True(fight.Has(AccursedTrophy.Buff));
        fight.WaitUntil(second + 20 + 0.1);
        check.False(fight.Has(AccursedTrophy.Buff));
    }

    [Theory]
    [InlineData("Ice Blitz")]
    public void Only_The_Ultimate_Gives_Drakheims_Absolution(string ability)
    {
        var fight = StepFights.Of("Rime", relics: [AccursedTrophy.RelicItemId]);
        fight.FillResources();

        fight.Cast(ability);

        Assert.False(fight.Has(AccursedTrophy.Buff));
    }
}
