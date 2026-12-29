using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Helena;
using FellowshipSim.Core.Heroes.Helena.Abilities;
using FellowshipSim.Core.Heroes.Helena.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class HelenaLegendaryTests
{
    private static StepDriver Fight(int itemId, int enemies, params int[] talents)
    {
        var build = new CharacterBuild
        {
            Hero = "Helena", PrimaryStat = 200, Stamina = 500, Armor = 1000, Talents = [.. talents],
            LegendaryItemIds = [itemId],
        };
        return new StepDriver(HeroImporter.Import(build), enemyCount: enemies).WithoutDamageSpread();
    }

    private static Helena HelenaOf(StepDriver fight) => (Helena)fight.Hero;

    private static void SetToughness(StepDriver fight, double share) =>
        fight.Hero.Resources.Get(Helena.Toughness).Current = share * Helena.Toughness.Max;

    [Fact]
    public void Razor_Shrapnel_Is_0_4_Of_The_First_Hit_On_An_Enemy_With_Aftershocks_1_2_As_Effect_2357_Has_The_Empty_Preset()
    {
        var fight = Fight(RazorCrash.ChestItemId, 3, Aftershock.TalentId);
        fight.Apply(Aftershock.Debuff, on: fight.Enemy);
        fight.Cast<ShieldThrow>(crit: false);
        fight.Wait(0.5);
        var first = fight.Damage<ShieldThrow>()[0].Value;
        var shrapnel = fight.Ticks(2357);
        Assert.Equal(3, shrapnel.Count);
        Assert.All(shrapnel, hit => Assert.Equal(0.4 * first, hit.Value, 6));
    }
}
