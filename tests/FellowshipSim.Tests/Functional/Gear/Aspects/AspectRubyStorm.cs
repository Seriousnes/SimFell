using FellowshipSim.Core.Customization.Aspects;
using FellowshipSim.Core.Customization.WeaponAbilities;
using FellowshipSim.Core.Heroes.Rime.Abilities;

namespace FellowshipSim.Tests.Functional;

public class AspectRubyStorm
{
    private const string Storm = "Ruby Storm";

    private static StepDriver Fight(string hero, int rank, double crit = 0, double mainStat = 0, double expertise = 0, int enemies = 1)
    {
        return StepFights.Of(hero, crit: crit, mainStat: mainStat, expertise: expertise, enemies: enemies,
            augmentations: [new(RubyStorm.AspectId, rank)]).WithoutDamageSpread();
    }

    [Theory]
    [InlineData("Rime", "Frost Bolt", 1, 0.024)]
    [InlineData("Rime", "Frost Bolt", 2, 0.040)]
    [InlineData("Rime", "Frost Bolt", 3, 0.054)]
    [InlineData("Rime", "Frost Bolt", 4, 0.070)]
    public void A_Ruby_Storm_Deals_A_Share_Of_Your_Health(string hero, string ability, int rank, double share)
    {
        var fight = Fight(hero, rank);
        fight.ForceProcs(key => key == RubyStorm.ProcKey ? true : null);

        fight.Cast(ability);
        fight.Wait(1);

        AssertRatio(share * fight.Hero.ClassDamageTuning, fight.Damage(Storm)[0].Value / fight.Health());
    }

    [Fact]
    public void A_Ruby_Storm_Deals_Its_Share_Of_Max_Health_At_Half_Health()
    {
        var fight = Fight("Rime", rank: 1);
        fight.ForceProcs(key => key == RubyStorm.ProcKey ? true : null);
        var health = fight.Context.HeroMember.Health;
        health.Lose(0.5 * health.Max, fight.Context);

        fight.Cast("Frost Bolt");
        fight.Wait(1);

        AssertRatio(0.024 * fight.Hero.ClassDamageTuning, fight.Damage(Storm)[0].Value / health.Max);
    }

    [Fact]
    public void A_Ruby_Storm_Gets_Bonus_Damage_From_Expertise()
    {
        double FirstStormDamage(double expertise)
        {
            var fight = Fight("Rime", rank: 4, expertise: expertise);
            fight.ForceProcs(key => key == RubyStorm.ProcKey ? true : null);
            fight.Cast("Frost Bolt");
            fight.Wait(1);
            return fight.Damage(Storm)[0].Value;
        }

        AssertRatio(1.5, FirstStormDamage(0.5) / FirstStormDamage(0));
    }

    [Fact]
    public void A_Ruby_Storm_Can_Crit()
    {
        var fight = Fight("Rime", rank: 4, crit: 1.0);
        fight.ForceProcs(key => key == RubyStorm.ProcKey ? true : null);

        fight.Cast("Frost Bolt");
        fight.Wait(1);

        Assert.Equal(1.0, fight.Damage(Storm)[0].CritChance);
    }

    [Fact]
    public void A_Ruby_Storm_Gets_Bonus_Damage_From_Other_Effects()
    {
        double FirstStormDamage(bool blitz)
        {
            var fight = Fight("Rime", rank: 4);
            fight.ForceProcs(key => key == RubyStorm.ProcKey ? true : null);
            if (blitz) fight.Apply(IceBlitz.Buff);
            fight.Cast("Frost Bolt");
            fight.Wait(1);
            return fight.Damage(Storm)[0].Value;
        }

        AssertRatio(IceBlitz.BuffDamage, FirstStormDamage(true) / FirstStormDamage(false));
    }

    [Fact]
    public void A_Cast_Rolls_Once_For_A_Ruby_Storm()
    {
        var fight = Fight("Rime", rank: 1);
        var procs = fight.ForceProcs(key => key == RubyStorm.ProcKey ? false : null);

        fight.Cast("Bursting Ice");
        fight.Wait(4);

        Assert.Single(procs.ChancesOf(RubyStorm.ProcKey));
    }

    [Theory]
    [InlineData("Power Strike", 1)]
    [InlineData("Sweeping Strike", 0)]
    public void Helenas_Sweeping_Strike_Rolls_No_Ruby_Storm_As_Ability_981_Has_No_Targeted_Tag(string ability, int rolls)
    {
        var fight = Fight("Helena", rank: 1);
        fight.FillResources();
        var procs = fight.ForceProcs(key => key == RubyStorm.ProcKey ? false : null);

        fight.Cast(ability);

        Assert.Equal(rolls, procs.ChancesOf(RubyStorm.ProcKey).Count);
    }

    [Fact]
    public void A_Ruby_Storm_Hits_Every_Enemy()
    {
        var fight = Fight("Rime", rank: 4, enemies: 3);
        fight.ForceProcs(key => key == RubyStorm.ProcKey ? true : null);

        fight.Cast("Frost Bolt");
        fight.Wait(1);

        var storms = fight.FirstHitOnEachEnemy(Storm);

        using var check = new Checks(fight);
        check.Equal(3, storms.Count);
        foreach (var storm in storms) check.Ratio(0.07 * fight.Hero.ClassDamageTuning, storm / fight.Health());
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public void Ruby_Storm_Rolls_On_A_Commit_Whose_Target_Has_Another_Faction_Than_1(bool onAlly, int rolls)
    {
        var fight = StepFights.Of("Rime", weaponAbilityId: TwilightSkybolt.AbilityId, augmentations: [new(RubyStorm.AspectId, 1)]);
        var procs = fight.ForceProcs(key => key == RubyStorm.ProcKey ? false : null);

        fight.Context.BeginCast(fight.Hero, fight.Ability<TwilightSkybolt>(), fight.Enemy, force: true,
            member: onAlly ? fight.Context.HeroMember : null);

        Assert.Equal(rolls, procs.ChancesOf(RubyStorm.ProcKey).Count);
    }

    [Fact]
    public void A_Commit_Outside_Ruby_Storms_Tag_Query_Keeps_The_Seconds_Since_The_Last_Roll()
    {
        var fight = Fight("Rime", rank: 1);
        var procs = fight.ForceProcs(key => key == RubyStorm.ProcKey ? true : null);

        fight.Cast("Frost Bolt");
        var first = fight.CompletedAt("Frost Bolt");
        fight.Cast("Ice Blitz");
        fight.WaitUntil(first + 10);
        fight.Cast("Cold Snap");

        var chances = procs.ChancesOf(RubyStorm.ProcKey);
        Assert.Equal(2, chances.Count);
        Assert.Equal(1.3 * (fight.CompletedAt("Cold Snap") - first) / 60, chances[1], 1e-6);
    }
}
