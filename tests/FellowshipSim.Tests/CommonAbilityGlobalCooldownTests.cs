using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class CommonAbilityGlobalCooldownTests
{
    [Theory]
    [InlineData("Anchor")]
    [InlineData("Making Camp")]
    [InlineData("Major Invisibility")]
    public void A_Common_Ability_Without_A_Global_Cooldown_In_The_Codex_Starts_Inside_One_And_Leaves_It_As_It_Is(string name)
    {
        var fight = StepFights.Of("Rime");
        var cooldownEnd = SimTime.FromSeconds(1.0);
        fight.Hero.GlobalCooldownEndTime = cooldownEnd;

        var attempt = fight.StartCast(fight.Ability(name));

        Assert.True(attempt.Succeeded);
        Assert.Equal(cooldownEnd, fight.Hero.GlobalCooldownEndTime);
    }

    [Theory]
    [InlineData("Rime", 0.0, 1.5)]
    [InlineData("Rime", 0.5, 1.0)]
    [InlineData("Mara", 0.5, 1.0)]
    public void Revive_Has_The_Codexs_1_5_Second_Global_Cooldown_Over_Haste(string hero, double haste, double seconds)
    {
        var fight = StepFights.Of(hero, haste: haste);
        var ability = fight.Ability("Revive");

        Assert.Equal(1.5, ability.GlobalCooldownSeconds);
        fight.Context.BeginCast(fight.Hero, ability, fight.Enemy, force: true);
        Assert.Equal(seconds, fight.Hero.GlobalCooldownEndTime.TotalSeconds, 2);
    }
}
