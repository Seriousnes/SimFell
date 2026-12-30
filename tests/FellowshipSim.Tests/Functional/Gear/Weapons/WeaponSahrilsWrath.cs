using FellowshipSim.Core.Customization.Aspects;
using FellowshipSim.Core.Customization.Gems;
using FellowshipSim.Core.Customization.Glyphs;
using FellowshipSim.Core.Customization.WeaponAbilities;

namespace FellowshipSim.Tests.Functional;

public class WeaponSahrilsWrath
{
    [Theory]
    [InlineData("Gunde", 1.0)]
    public void Sahrils_Wrath_Deals_2109_Percent_Main_Stat(string hero, double balancing)
    {
        var fight = StepFights.Of(hero, weaponAbilityId: SahrilsWrath.AbilityId).WithoutDamageSpread();

        fight.Cast<SahrilsWrath>();

        AssertRatio(21.09 * balancing, fight.Damage<SahrilsWrath>().Single().Value / fight.MainStat());
    }

    [Theory]
    [InlineData("Gunde", 5)]
    public void Sahrils_Wrath_Hits_Every_Enemy_For_Less_Beyond_1(string hero, int enemies)
    {
        List<double> HitOnEachEnemy(int enemies)
        {
            var fight = StepFights.Of(hero, enemies: enemies, weaponAbilityId: SahrilsWrath.AbilityId).WithoutDamageSpread();

            fight.Cast<SahrilsWrath>();

            return fight.FirstHitOnEachEnemy("Sahril's Wrath");
        }

        var aloneHit = HitOnEachEnemy(1).Single();
        var crowdHits = HitOnEachEnemy(enemies);

        using var check = new Checks();
        check.Equal(enemies, crowdHits.Count);
        foreach (var hit in crowdHits) check.Ratio(Math.Sqrt(1.0 / enemies), hit / aloneHit);
    }

    [Theory]
    [InlineData("Gunde", 3)]
    [InlineData("Gunde", 7)]
    public void Sahrils_Wrath_Gives_A_Sundering_Wrath_Stack_Per_Enemy_Hit_Up_To_5_For_6_Percent_Crit_Each(string hero, int enemies)
    {
        var fight = StepFights.Of(hero, enemies: enemies, weaponAbilityId: SahrilsWrath.AbilityId);

        fight.Cast<SahrilsWrath>();

        var stacks = Math.Min(enemies, 5);

        using var check = new Checks(fight);
        check.Equal(stacks, fight.Stacks(SahrilsWrath.SunderingWrath));
        check.Equal(0.06 * stacks, fight.CritChance());
    }

    [Theory]
    [InlineData("Gunde")]
    public void Sundering_Wrath_Lasts_20_Seconds(string hero)
    {
        var fight = StepFights.Of(hero, weaponAbilityId: SahrilsWrath.AbilityId);

        fight.Cast<SahrilsWrath>();
        var start = fight.CompletedAt("Sahril's Wrath");

        fight.WaitUntil(start + 20 - 0.1);
        Assert.True(fight.Has(SahrilsWrath.SunderingWrath));
        fight.WaitUntil(start + 20 + 0.1);
        Assert.False(fight.Has(SahrilsWrath.SunderingWrath));
    }

    [Fact]
    public void Sahrils_Wraths_Hits_Lack_The_Crit_Chance_Of_The_Sundering_Wrath_Its_Graph_Applies_After_Them()
    {
        var fight = StepFights.Of("Gunde", enemies: 3, weaponAbilityId: SahrilsWrath.AbilityId);
        fight.Context.Outcomes = new LateLanding(fight.Context.Outcomes, seconds: 0.001);

        fight.Cast<SahrilsWrath>();
        fight.Wait(1);

        using var check = new Checks(fight);
        check.Equal(3, fight.Stacks(SahrilsWrath.SunderingWrath));
        check.Equal(3, fight.Damage<SahrilsWrath>().Count);
        foreach (var hit in fight.Damage<SahrilsWrath>()) check.Equal(0.0, hit.CritChance);
    }

    [Fact]
    public void Sahrils_Wrath_Has_Brave_Machinations_88_And_Sealed_Fate_2483_On_Targets_Above_Half_Health_But_Not_The_Sinister_3182()
    {
        var fight = StepFights.Of("Gunde", crit: 0.05, enemies: 2, weaponAbilityId: SahrilsWrath.AbilityId, glyphs: [new(TheSinister.GlyphId, 4)],
            augmentations: [new(BraveMachinations.AspectId, 4)], gemPower: new() { [GemColor.Amethyst] = 1250 });
        var healthy = fight.Enemies()[0];
        var wounded = fight.Enemies()[1];
        fight.SetHealth(0.6, healthy);
        fight.SetHealth(0.4, wounded);
        var againstWounded = fight.Hero.CritChanceAgainst(wounded, fight.Now);

        fight.Cast<SahrilsWrath>();

        var chances = fight.Damage<SahrilsWrath>().Select(hit => hit.CritChance).Order().ToList();
        using var check = new Checks(fight);
        check.Equal(2, chances.Count);
        check.Equal(againstWounded + 0.32, chances[0]);
        check.Equal(againstWounded + 0.32 + 0.15, chances[1]);
    }
}
