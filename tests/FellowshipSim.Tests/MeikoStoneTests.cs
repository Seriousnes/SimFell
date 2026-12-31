using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Meiko.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoStoneTests
{
    private readonly record struct StoneFight(SimulationContext Ctx, Meiko Meiko, EnemyTarget Enemy, StoneShield Shield)
    {
        public double Stone => Shield.MaxStoneHealth;

        public void Wait(double seconds) => Ctx.RunUntil(Ctx.CurrentTime + SimTime.FromSeconds(seconds));

        public void Soak(double loss) =>
            Ctx.DealDamageTo(Ctx.HeroMember, new IncomingHit(Enemy, 11, "Strike", loss / 0.35, DamageSchool.Magic, TestFlags.NoRoll));

        public void Heal(double toStones) => Ctx.ApplyHeal(Meiko, Meiko.GetAbility<Serenity>()!, Ctx.HeroMember, toStones / 0.1, canCrit: false, 0.0, 1.0, 0.0);
    }

    private static StoneFight Fight(params int[] talents)
    {
        var hero = (Meiko)HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200, Stamina = 500, Talents = [.. talents] });
        var ctx = new SimulationContext(hero) { Deaths = false };
        ctx.MakeParty([]);
        ctx.Outcomes = new ScriptedHeals(new ScriptedIncomingHits(ctx.Outcomes)) { Outcome = new HealOutcome(false, 1.0) };
        var enemy = ctx.AddEnemy(1_000_000_000, 1, "Enemy");
        hero.BeginFight(ctx);
        return new StoneFight(ctx, hero, enemy, hero.GetAbility<StoneShield>()!);
    }

    private static StoneFight Shielded(params int[] talents)
    {
        var fight = Fight(talents);
        fight.Shield.Execute(fight.Ctx, fight.Enemy);
        fight.Wait(1.2);
        return fight;
    }

    private static void AssertShares(StoneFight fight, params double[] shares)
    {
        Assert.Equal(shares.Length, fight.Shield.StoneCount);
        for (var i = 0; i < shares.Length; i++) Assert.Equal(shares[i], fight.Shield.StoneHealth[i] / fight.Stone, 6);
    }

    [Fact]
    public void An_Added_Stone_Takes_The_Last_Ones_Share_And_The_Others_Are_Full_By_GA_Meiko_Passive_DamageSoakBuff_Monitor()
    {
        var fight = Shielded();
        fight.Soak(1.7 * fight.Stone);
        AssertShares(fight, 1.0, 0.3);
        fight.Shield.AddStone(fight.Ctx);
        AssertShares(fight, 1.0, 1.0, 0.3);
    }

    [Fact]
    public void A_Stone_Added_At_3_Fills_Each_Stone_By_Should_Last_Health_Be_Applied()
    {
        var fight = Shielded();
        fight.Soak(0.4 * fight.Stone);
        AssertShares(fight, 1.0, 1.0, 0.6);
        fight.Shield.AddStone(fight.Ctx);
        AssertShares(fight, 1.0, 1.0, 1.0);
    }

    [Fact]
    public void An_Added_Stone_Sets_The_Health_Of_Each_To_8_624_Agility_At_Its_Time_By_GA_Meiko_Passive_DamageSoakBuff_Monitor()
    {
        var fight = Shielded();
        var before = fight.Stone;
        fight.Soak(1.5 * before);
        fight.Meiko.Auras.Apply(AuraDef.Internal("Test Haste", 0, 1, StatModifier.Add(StatType.Haste, 0.5)), fight.Ctx.CurrentTime);
        fight.Shield.AddStone(fight.Ctx);
        Assert.Equal(before + 8.624 * fight.Meiko.PrimaryAttribute(fight.Ctx.CurrentTime) * 2 * 0.5, fight.Stone, 6);
        AssertShares(fight, 1.0, 1.0, 0.5);
    }

    [Fact]
    public void A_Stone_Added_In_The_1_1_Seconds_Of_Hits_Ends_Them_And_The_Stones_Soak_By_The_Monitors_Retrigger()
    {
        var fight = Fight();
        var hits = 0;
        fight.Meiko.OnDamageDealtBy(1001572, (in DamageContext _) => hits++);
        fight.Shield.Execute(fight.Ctx, fight.Enemy);
        fight.Wait(0.4);
        Assert.Equal(2, hits);
        fight.Soak(0.5 * fight.Stone);
        AssertShares(fight, 1.0, 1.0, 1.0);
        fight.Shield.AddStone(fight.Ctx);
        fight.Soak(0.5 * fight.Stone);
        AssertShares(fight, 1.0, 1.0, 0.5);
        fight.Wait(2.0);
        Assert.Equal(2, hits);
    }

    [Fact]
    public void Stone_Guard_Heals_The_Stones_By_A_Tenth_Of_A_Heal_And_Its_Overheal_By_Its_TotalHealthChange()
    {
        var fight = Shielded(StoneGuard.TalentId);
        fight.Soak(0.5 * fight.Stone);
        fight.Heal(0.2 * fight.Stone);
        AssertShares(fight, 1.0, 1.0, 0.7);
        Assert.Equal(fight.Ctx.HeroMember.Health.Max, fight.Ctx.HeroMember.Health.Current, 6);
    }

    [Fact]
    public void Stone_Guards_Surplus_Over_The_Last_Stone_Is_A_New_Stone_By_The_Monitors_Modify_Stone_Health()
    {
        var fight = Shielded(StoneGuard.TalentId);
        fight.Soak(1.1 * fight.Stone);
        AssertShares(fight, 1.0, 0.9);
        fight.Heal(0.4 * fight.Stone);
        AssertShares(fight, 1.0, 1.0, 0.3);
    }

    [Fact]
    public void A_Stone_Guard_Heal_Below_The_Last_Stones_Loss_Leaves_Its_Remainder_Whole_By_Update_Health()
    {
        var fight = Shielded(StoneGuard.TalentId);
        fight.Soak(1.5 * fight.Stone);
        fight.Heal(0.2 * fight.Stone);
        AssertShares(fight, 1.0, 0.7);
        fight.Heal(0.2 * fight.Stone);
        AssertShares(fight, 1.0, 1.0, 0.2);
    }

    [Fact]
    public void Stone_Guard_Has_3_Stones_At_Most_And_Needs_One()
    {
        var fight = Shielded(StoneGuard.TalentId);
        fight.Soak(0.1 * fight.Stone);
        fight.Heal(5 * fight.Stone);
        AssertShares(fight, 1.0, 1.0, 1.0);
        fight.Soak(100 * fight.Stone);
        fight.Heal(5 * fight.Stone);
        Assert.Equal(0, fight.Shield.StoneCount);
    }

    [Theory]
    [InlineData(1_000_007)]
    [InlineData(1_000_144)]
    [InlineData(1_000_145)]
    [InlineData(1_000_146)]
    [InlineData(1_000_149)]
    [InlineData(1_000_150)]
    [InlineData(1_000_152)]
    [InlineData(1_002_135)]
    [InlineData(1_002_696)]
    [InlineData(1_003_066)]
    public void The_Stones_Soak_No_Hit_With_EffectType_StaggerDamage_Or_EffectType_Environmental(int logId)
    {
        var fight = Shielded();
        fight.Ctx.DealDamageTo(fight.Ctx.HeroMember, new IncomingHit(fight.Enemy, logId, "Hit", 0.5 * fight.Stone, DamageSchool.Magic, TestFlags.NoRoll));
        AssertShares(fight, 1.0, 1.0, 1.0);
        fight.Soak(0.5 * fight.Stone);
        AssertShares(fight, 1.0, 1.0, 0.5);
    }

    [Theory]
    [InlineData(1.14, 1.0)]
    [InlineData(1.16, 0.5)]
    public void The_Stones_Soak_From_1_15_Seconds_After_The_Cast_By_Can_Take_Damage(double seconds, double share)
    {
        var fight = Fight();
        fight.Shield.Execute(fight.Ctx, fight.Enemy);
        fight.Wait(seconds);
        fight.Soak(0.5 * fight.Stone);
        AssertShares(fight, 1.0, 1.0, share);
    }
}
