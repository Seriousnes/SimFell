using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;

namespace FellowshipSim.Tests.Functional;

public class LegendaryStatsTests
{
    private static int InertLegendary(string hero) => hero switch
    {
        "Rime" => UndulatingSpirit.ChestItemId,
        "Ardeos" => Explosivo.ChestItemId,
        "Elarion" => StarstrikersAscent.ChestItemId,
        "Gunde" => BloodyMess.HeadItemId,
        "Mara" => DrenchedInBlood.ChestItemId,
        "Tariq" => SlayersMosh.HeadItemId,
        _ => throw new ArgumentException(hero),
    };

    [Theory]
    [InlineData("Rime", "Ice Blitz", 60.0)]
    public void Strand_Of_Eternity_Makes_Cooldowns_Recover_10_Percent_Faster(string hero, string ability, double cooldown)
    {
        var fight = StepFights.Of(hero, legendaries: [InertLegendary(hero)]);
        fight.FillResources();

        fight.Cast(ability);
        var end = fight.CompletedAt(ability) + cooldown / 1.1;

        fight.WaitUntil(end - 0.1);
        Assert.False(fight.IsReady(ability));
        fight.WaitUntil(end + 0.1);
        Assert.True(fight.IsReady(ability));
    }

    [Theory]
    [InlineData("Rime")]
    public void Mote_Of_Creation_Gives_10_Percent_Main_Stat(string hero)
    {
        var plainScenario = StepFights.Of(hero);
        var legendaryScenario = StepFights.Of(hero, legendaries: [InertLegendary(hero)]);

        AssertRatio(1.1, legendaryScenario.MainStat() / plainScenario.MainStat());
    }

    [Fact]
    public void Mote_Of_Creation_Adds_To_Rising_Spirits_Bonus()
    {
        var plainScenario = StepFights.Rime();
        var legendaryScenario = StepFights.Rime(legendaries: [InertLegendary("Rime")]);

        legendaryScenario.Apply(Hero.RisingSpirit, stacks: 5);

        AssertRatio(1 + 0.1 + 0.05 * 5, legendaryScenario.MainStat() / plainScenario.MainStat());
    }

    [Theory]
    [InlineData("Rime")]
    public void Blood_Of_The_Undying_Gives_10_Percent_Health(string hero)
    {
        var plainScenario = StepFights.Of(hero);
        var legendaryScenario = StepFights.Of(hero, legendaries: [InertLegendary(hero)]);

        AssertRatio(1.1, legendaryScenario.Health() / plainScenario.Health());
    }
}
