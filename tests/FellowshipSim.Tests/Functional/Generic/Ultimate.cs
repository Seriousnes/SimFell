using FellowshipSim.Core.Domain;

namespace FellowshipSim.Tests.Functional;

public class Ultimate
{
    [Theory]
    [InlineData("Rime", "Wrath of Winter")]
    [InlineData("Ardeos", "Incinerate")]
    [InlineData("Elarion", "Event Horizon")]
    [InlineData("Gunde", "Bloodbound Spirit")]
    [InlineData("Mara", "Matriarch Macabre")]
    [InlineData("Tariq", "Raging Tempest")]
    public void The_Ultimate_Costs_100_Spirit_Points(string hero, string ultimate)
    {
        var fight = StepFights.Of(hero);

        fight.Set(Hero.SpiritPoints, 99);

        using var check = new Checks(fight);
        check.False(fight.TryCast(ultimate).Succeeded);

        fight.Set(Hero.SpiritPoints, 100);
        fight.Cast(ultimate);
        check.Equal(fight.Gains("Spirit").Sum(gain => gain.Value), fight.Amount(Hero.SpiritPoints));
    }

    [Theory]
    [InlineData("Rime", "Wrath of Winter", 0.2)]
    [InlineData("Ardeos", "Incinerate", 0.2)]
    [InlineData("Elarion", "Event Horizon", 0.2)]
    [InlineData("Gunde", "Bloodbound Spirit", 0.2)]
    [InlineData("Mara", "Matriarch Macabre", 0.2)]
    [InlineData("Tariq", "Raging Tempest", 0.2)]
    public void The_Ultimate_Gives_Spirit_Of_Heroism_Adding_30_Percent_Haste_For_20_Seconds(string hero, string ultimate, double haste)
    {
        var fight = StepFights.Of(hero, haste: haste);
        fight.Set(Hero.SpiritPoints, 100);

        using var check = new Checks(fight);
        check.Equal(haste, fight.Haste());

        fight.Cast(ultimate);
        var start = fight.CompletedAt(ultimate);
        check.True(fight.Has(Hero.SpiritOfHeroism));
        check.Equal(haste + 0.3, fight.Haste());

        fight.WaitUntil(start + 19.9);
        check.True(fight.Has(Hero.SpiritOfHeroism));
        check.Equal(haste + 0.3, fight.Haste());
        fight.WaitUntil(start + 20.1);
        check.False(fight.Has(Hero.SpiritOfHeroism));
        check.Equal(haste, fight.Haste());
    }

    [Theory]
    [InlineData("Rime", "Wrath of Winter")]
    public void Recasting_During_Spirit_Of_Heroism_Restarts_Its_20_Seconds(string hero, string ultimate)
    {
        var fight = StepFights.Of(hero);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast(ultimate);
        var first = fight.CompletedAt(ultimate);

        fight.WaitUntil(first + 10);
        fight.Set(Hero.SpiritPoints, 100);
        fight.Cast(ultimate);
        var second = fight.CompletedAt(ultimate);

        using var check = new Checks(fight);
        fight.WaitUntil(second + 19.9);
        check.True(fight.Has(Hero.SpiritOfHeroism));
        fight.WaitUntil(second + 20.1);
        check.False(fight.Has(Hero.SpiritOfHeroism));
    }
}
