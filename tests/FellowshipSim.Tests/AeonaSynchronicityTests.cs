using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Aeona.Abilities;
using FellowshipSim.Core.Heroes.Aeona.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class AeonaSynchronicityTests
{
    private static AeonaTalentFight Fight(double chrona)
    {
        var fight = new AeonaTalentFight([Synchronicity.TalentId]);
        fight.Hero.GainResource(Aeona.Chrona, chrona, fight.Ctx);
        return fight;
    }

    [Theory]
    [InlineData(49, 1.0, 1.15)]
    [InlineData(50, 1.15, 1.0)]
    [InlineData(51, 1.15, 1.0)]
    public void The_Threshold_Graph_Raises_Chrona_Below_50_Percent_And_Damage_From_50_Percent(double chrona, double damage, double gain)
    {
        var fight = Fight(chrona);
        Assert.Equal(damage, fight.Hero.AbilityDamageMultiplier(fight.Hero.TimeShard, fight.Now), 9);
        fight.Hero.GainChrona(fight.Ctx, 10);
        Assert.Equal(chrona + 10 * gain, fight.Hero.ChronaHeld, 6);
    }

    [Fact]
    public void Effect_2596_Raises_Every_Ability_But_The_Three_Chrona_Spenders()
    {
        var fight = Fight(60);
        double Multiplier(Ability ability) => fight.Hero.AbilityDamageMultiplier(ability, fight.Now);
        Assert.Equal(1.15, Multiplier(new Core.Customization.WeaponAbilities.TwilightSkybolt(fight.Hero)), 9);
        Assert.Equal(1.15, Multiplier(fight.Hero.EntropysClaim.Erosion), 9);
        Assert.Equal(1.0, Multiplier(fight.Hero.Oblivion), 9);
        Assert.Equal(1.0, Multiplier(fight.Hero.AmendFate), 9);
        Assert.Equal(1.0, Multiplier(fight.Hero.RestoreContinuity), 9);
    }

    [Fact]
    public void Effect_2733_Raises_The_6_Chrona_Of_An_Entropys_Claim_Tick()
    {
        var fight = Fight(0);
        fight.Hero.EntropysClaim.Execute(fight.Ctx, fight.Enemy);
        Assert.Equal(6 * 1.15, fight.Hero.ChronaHeld, 6);
    }

    [Fact]
    public void The_30_Chrona_Of_Surging_Chronas_ResourceGain_Takes_No_Multiplier()
    {
        var fight = new AeonaTalentFight([Synchronicity.TalentId, SurgingChrona.TalentId]);
        fight.Hero.FleetingHour.Execute(fight.Ctx, fight.Enemy);
        Assert.Equal(30, fight.Hero.ChronaHeld, 6);
    }
}
