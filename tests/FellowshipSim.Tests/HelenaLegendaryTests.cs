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

    private static double Taken(StepDriver fight, EnemyTarget enemy, DamageSchool school)
    {
        SetToughness(fight, 0);
        return fight.Context.DealDamageTo(fight.Context.HeroMember, new IncomingHit(enemy, 1, "Hit", 1000, school, TestFlags.NoRoll)).Amount;
    }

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

    private static StepDriver WoundedFight(bool misses, bool dodges)
    {
        var fight = Fight(RazorCrash.ChestItemId, 2);
        fight.ForceProcs(key => key == Attack.MissedProcKey ? misses : key == Attack.DodgedProcKey ? dodges : null);
        fight.Apply(RazorCrash.AgonizingWound, on: fight.Enemy);
        fight.Ability<Attack>().Execute(fight.Context, fight.Enemy);
        return fight;
    }

    private static double DamageScale(StepDriver fight) => fight.Enemy.DamageScale(fight.Now);

    [Theory]
    [InlineData(true, false, 1 / 1.2)]
    [InlineData(false, true, 1 / 1.2)]
    [InlineData(false, false, 1.0)]
    public void Agonizing_Wound_Divides_An_Enemys_Damage_By_1_2_After_A_Miss_Or_A_Dodge_Alone_As_Effect_3097(bool misses, bool dodges, double scale)
    {
        var fight = WoundedFight(misses, dodges);
        Assert.Equal(scale, DamageScale(fight), 9);
        Assert.Equal(1.0, fight.Enemies().Last().DamageScale(fight.Now), 9);
    }

    [Fact]
    public void Agonizing_Wounds_Reduction_Ends_With_Helenas_Next_Landed_Hit_On_That_Enemy_As_Effect_3097()
    {
        var fight = WoundedFight(misses: true, dodges: false);
        fight.Ability<PowerStrike>().DealDamage(fight.Context, fight.Enemies().Last());
        Assert.Equal(1 / 1.2, DamageScale(fight), 9);
        fight.Ability<PowerStrike>().DealDamage(fight.Context, fight.Enemy);
        Assert.Equal(1.0, DamageScale(fight), 9);
    }

    [Theory]
    [InlineData(1, 1 / 1.2)]
    [InlineData(2, 1 / 1.4)]
    [InlineData(3, 1 / 1.6)]
    [InlineData(10, 1 / 3.0)]
    public void Agonizing_Wound_Adds_0_2_To_The_Divisor_For_Each_Avoided_Attack_In_A_Row_As_Effect_3097_Stacks(int avoided, double scale)
    {
        var fight = WoundedFight(misses: true, dodges: false);
        for (var swing = 1; swing < avoided; swing++) fight.Ability<Attack>().Execute(fight.Context, fight.Enemy);
        Assert.Equal(scale, DamageScale(fight), 9);
    }

    [Fact]
    public void A_Landed_Attack_Ends_All_Of_Agonizing_Wounds_Stacks_And_The_Next_Miss_Leaves_One_As_Effect_3097()
    {
        var misses = true;
        var fight = Fight(RazorCrash.ChestItemId, 1);
        fight.ForceProcs(key => key == Attack.MissedProcKey ? misses : key == Attack.DodgedProcKey ? false : null);
        fight.Apply(RazorCrash.AgonizingWound, on: fight.Enemy);
        void Swing() => fight.Ability<Attack>().Execute(fight.Context, fight.Enemy);
        Swing();
        Swing();
        Assert.Equal(1 / 1.4, DamageScale(fight), 9);
        misses = false;
        Swing();
        Assert.Equal(1.0, DamageScale(fight), 9);
        misses = true;
        Swing();
        Assert.Equal(1 / 1.2, DamageScale(fight), 9);
    }

    [Fact]
    public void Each_Enemy_Has_Its_Own_Stacks_Of_Agonizing_Wounds_Reduction_As_Effect_3097()
    {
        var fight = WoundedFight(misses: true, dodges: false);
        var other = fight.Enemies().Last();
        fight.Apply(RazorCrash.AgonizingWound, on: other);
        fight.Ability<Attack>().Execute(fight.Context, fight.Enemy);
        fight.Ability<Attack>().Execute(fight.Context, other);
        Assert.Equal(1 / 1.4, DamageScale(fight), 9);
        Assert.Equal(1 / 1.2, other.DamageScale(fight.Now), 9);
        fight.Ability<PowerStrike>().DealDamage(fight.Context, fight.Enemy);
        Assert.Equal(1.0, DamageScale(fight), 9);
        Assert.Equal(1 / 1.2, other.DamageScale(fight.Now), 9);
    }

    [Fact]
    public void Two_Stacks_Of_Agonizing_Wounds_Reduction_End_With_Effect_2361()
    {
        var fight = Fight(RazorCrash.ChestItemId, 1);
        fight.ForceProcs(key => key == Attack.MissedProcKey ? true : null);
        fight.Apply(RazorCrash.AgonizingWound, on: fight.Enemy);
        fight.Wait(1.0);
        fight.Ability<Attack>().Execute(fight.Context, fight.Enemy);
        fight.Wait(2.5);
        fight.Ability<Attack>().Execute(fight.Context, fight.Enemy);
        fight.Wait(1.4);
        Assert.Equal(1 / 1.4, DamageScale(fight), 9);
        fight.Wait(0.2);
        Assert.Equal(1.0, DamageScale(fight), 9);
    }

    [Fact]
    public void Agonizing_Wounds_Reduction_Ends_With_Effect_2361_After_5_Seconds()
    {
        var fight = Fight(RazorCrash.ChestItemId, 1);
        fight.ForceProcs(key => key == Attack.MissedProcKey ? true : null);
        fight.Apply(RazorCrash.AgonizingWound, on: fight.Enemy);
        fight.Wait(3.0);
        fight.Ability<Attack>().Execute(fight.Context, fight.Enemy);
        fight.Wait(1.9);
        Assert.Equal(1 / 1.2, DamageScale(fight), 9);
        fight.Wait(0.2);
        Assert.Equal(1.0, DamageScale(fight), 9);
    }

    [Fact]
    public void A_Miss_On_An_Enemy_With_No_Agonizing_Wound_Leaves_No_Reduction()
    {
        var fight = Fight(RazorCrash.ChestItemId, 1);
        fight.ForceProcs(key => key == Attack.MissedProcKey ? true : null);
        fight.Ability<Attack>().Execute(fight.Context, fight.Enemy);
        Assert.Equal(1.0, DamageScale(fight), 9);
    }

    [Fact]
    public void Vanguards_Advances_Shockwave_Raises_Toughness_By_0_25_And_Leaves_The_Cooldown_As_Ability_Graph_ToughnessMonitor()
    {
        var fight = Fight(VanguardsAdvance.LegsItemId, 3);
        SetToughness(fight, 0);
        fight.Cast<Charge>();
        Assert.Equal(3, fight.Ticks(1272).Count);
        Assert.Equal(0.25, HelenaOf(fight).ToughnessShare, 9);
        Assert.True(fight.Hero.CooldownOf(fight.Ability<Shockwave>()).ChargesAt(fight.Now) > 0);
    }

    [Fact]
    public void Vanguards_Advances_Shockwave_Has_Greater_Shockwaves_0_3_At_Full_Toughness()
    {
        static double Hit(double toughness)
        {
            var fight = Fight(VanguardsAdvance.LegsItemId, 1, GreaterShockwave.TalentId);
            SetToughness(fight, toughness);
            fight.Cast<Charge>(crit: false);
            var hit = fight.Ticks(1272).Single();
            return hit.Value / (hit.IsCrit ? fight.Hero.CritMultiplier(fight.Now) : 1.0);
        }
        Assert.Equal(1.3, Hit(1.0) / Hit(0.0), 6);
    }

    [Fact]
    public void Vanguards_Advance_Takes_0_05_Off_Physical_Hits_Of_Each_Struck_Enemy_For_5_Seconds_As_Effect_2433()
    {
        var fight = Fight(VanguardsAdvance.LegsItemId, 2);
        double[] Hits() =>
        [
            .. fight.Enemies().Select(enemy => Taken(fight, enemy, DamageSchool.Physical)),
            Taken(fight, fight.Enemy, DamageSchool.Magic),
        ];
        var before = Hits();
        fight.Cast<Shockwave>();
        var after = Hits();
        Assert.Equal(0.95, after[0] / before[0], 9);
        Assert.Equal(0.95, after[1] / before[1], 9);
        Assert.Equal(1.0, after[2] / before[2], 9);
        fight.Wait(5.1);
        Assert.Equal(before, Hits());
    }
}
