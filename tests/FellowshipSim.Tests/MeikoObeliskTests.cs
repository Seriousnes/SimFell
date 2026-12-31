using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Meiko.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoObeliskTests
{
    private readonly record struct ObeliskFight(SimulationContext Ctx, Meiko Meiko, EnemyTarget Enemy, List<DamageContext> Pulses)
    {
        public double Max => Meiko.GetAbility<TwinSoulsBulwark>()!.SiblingMaxHealth;

        public double Scale => (1 + Meiko.Expertise(Ctx.CurrentTime)) * Meiko.DamageScale(Ctx.CurrentTime);

        public void HitSibling(double share) =>
            Ctx.DealDamageTo(Ctx.HeroMember, new IncomingHit(Enemy, 11, "Strike", share * Max / 0.3, DamageSchool.Magic, TestFlags.NoRoll));

        public List<double> Shares()
        {
            var unit = Max * Scale;
            return [.. Pulses.Select(hit => hit.Amount / unit)];
        }
    }

    private static ObeliskFight Fight(int enemies = 1, int? legendary = null, double expertise = 0.0)
    {
        var hero = (Meiko)HeroImporter.Import(new CharacterBuild
        {
            Hero = "Meiko", PrimaryStat = 200, Stamina = 500, Talents = [ShatteringObelisk.TalentId], LegendaryItemIds = legendary is { } id ? [id] : [],
        });
        var ctx = new SimulationContext(hero) { Deaths = false };
        ctx.MakeParty([]);
        ctx.Outcomes = new ScriptedIncomingHits(new NoDamageSpread(ctx.Outcomes));
        var enemy = ctx.AddEnemy(1_000_000_000, 1, "Enemy");
        for (var i = 1; i < enemies; i++) ctx.AddEnemy(1_000_000_000, i + 1, $"Enemy {i + 1}");
        hero.BeginFight(ctx);
        hero.Auras.Apply(AuraDef.Internal("Test Expertise", 0, 1, StatModifier.Add(StatType.Expertise, expertise)), ctx.CurrentTime);
        var pulses = new List<DamageContext>();
        hero.OnDamageDealtBy(1002261, (in DamageContext hit) => pulses.Add(hit));
        hero.GetAbility<TwinSoulsBulwark>()!.Execute(ctx, enemy);
        return new ObeliskFight(ctx, hero, enemy, pulses);
    }

    private static void AssertShares(ObeliskFight fight, params double[] shares) =>
        Assert.Equal(shares, fight.Shares(), (expected, actual) => Math.Abs(expected - actual) < 1e-6);

    [Fact]
    public void The_Siblings_Pulses_At_65_And_30_Percent_And_At_Death_Are_0_15_Of_The_Damage_Before_By_Do_Damage()
    {
        var fight = Fight();
        fight.HitSibling(0.2);
        Assert.Empty(fight.Pulses);
        fight.HitSibling(0.2);
        AssertShares(fight, 0.15 * 0.4);
        fight.HitSibling(0.35);
        AssertShares(fight, 0.15 * 0.4, 0.15 * 0.35);
        fight.HitSibling(0.1);
        fight.HitSibling(5.0);
        AssertShares(fight, 0.15 * 0.4, 0.15 * 0.35, 0.15 * 0.1);
        Assert.All(fight.Pulses, hit => Assert.False(hit.IsCrit));
    }

    [Fact]
    public void One_Hit_Over_Both_Thresholds_Is_One_Pulse_And_A_Death_With_Nothing_Before_Is_None()
    {
        var fight = Fight();
        fight.HitSibling(0.75);
        AssertShares(fight, 0.15 * 0.75);
        fight.HitSibling(5.0);
        Assert.Single(fight.Pulses);
        var killed = Fight();
        killed.HitSibling(5.0);
        Assert.Empty(killed.Pulses);
    }

    [Fact]
    public void The_Pulse_At_The_30_Seconds_End_Is_0_15_Of_The_Health_Left_By_EstimatedTimeOut()
    {
        var fight = Fight();
        fight.HitSibling(0.2);
        fight.Ctx.RunUntil(SimTime.FromSeconds(29.9));
        Assert.Empty(fight.Pulses);
        fight.Ctx.RunUntil(SimTime.FromSeconds(30.2));
        AssertShares(fight, 0.15 * 0.8);
    }

    [Fact]
    public void A_Pulse_Falls_Off_Beyond_1_Enemy_By_TargetCountDamageScalingThreshold()
    {
        var fight = Fight(enemies: 4);
        fight.HitSibling(0.4);
        AssertShares(fight, 0.15 * 0.4 * 0.5, 0.15 * 0.4 * 0.5, 0.15 * 0.4 * 0.5, 0.15 * 0.4 * 0.5);
    }

    [Fact]
    public void Earthen_Skin_Raises_Each_Pulse_1_2_Times_By_Talents_Meiko_Wind_DamageIncrease()
    {
        var fight = Fight(legendary: EarthenSkin.HeadItemId);
        fight.HitSibling(0.4);
        AssertShares(fight, 0.15 * 1.2 * 0.4);
    }

    [Fact]
    public void Expertise_And_Meikos_Balance_Raise_A_Pulse_And_DamageScale_And_The_Targets_Multipliers_Leave_It_By_Effect_2261s_Override()
    {
        var fight = Fight(expertise: 0.5);
        fight.Meiko.ClassDamageTuning = 1.1;
        fight.Meiko.Auras.Apply(AuraDef.Internal("Test Damage", 0, 1, StatModifier.More(StatType.DamageScale, 1.2)), fight.Ctx.CurrentTime);
        fight.Enemy.Auras.Apply(AuraDef.Internal("Test Vulnerability", 0, 1, StatModifier.More(StatType.IncomingDamageMultiplier, 2.0)), fight.Ctx.CurrentTime);
        fight.HitSibling(0.4);
        Assert.Equal(0.15 * 0.4 * fight.Max * (1.0 + fight.Meiko.Expertise(fight.Ctx.CurrentTime)) * 1.1, Assert.Single(fight.Pulses).Amount, 3);
    }
}
