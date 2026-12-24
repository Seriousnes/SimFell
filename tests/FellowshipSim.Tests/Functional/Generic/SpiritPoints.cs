using FellowshipSim.Core.Domain;

namespace FellowshipSim.Tests.Functional;

public class SpiritPoints
{
    [Theory]
    [InlineData("Rime", 0.3)]
    public void Spirit_Points_Come_Back_1_Every_3_Seconds_Whatever_The_Spirit(string hero, double spirit)
    {
        var fight = StepFights.Of(hero, spirit: spirit);
        fight.Set(Hero.SpiritPoints, 50);

        using var check = new Checks(fight);
        fight.WaitUntil(3 - 0.1);
        check.Equal(50, fight.Amount(Hero.SpiritPoints));
        fight.WaitUntil(3 + 0.1);
        check.Equal(51, fight.Amount(Hero.SpiritPoints));
        fight.WaitUntil(12 + 0.1);
        check.Equal(54, fight.Amount(Hero.SpiritPoints));
    }

    [Theory]
    [InlineData("Rime")]
    public void Regained_Spirit_Points_Stop_At_100(string hero)
    {
        var fight = StepFights.Of(hero);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Wait(7);

        Assert.Equal(100, fight.Amount(Hero.SpiritPoints));
    }
}
