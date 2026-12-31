using System.Text.Json;
using FellowshipSim.Core.APL;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Dungeons;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Tariq;
using FellowshipSim.Core.Heroes.Tariq.Abilities;
using FellowshipSim.Core.Heroes.Tariq.Talents;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests.Functional;

public class TariqResourceEconomy
{
    [Fact]
    public void Fury_Does_Not_Drain_While_In_Combat()
    {
        var fight = StepFights.Tariq();
        fight.Set(Tariq.Fury, 50);

        fight.Wait(30);

        Assert.Equal(50, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Fury_Drains_By_2_A_Second_Between_Pulls_From_A_Second_After_Combat_By_Ability_1223()
    {
        var fight = StepFights.Tariq();
        fight.Set(Tariq.Fury, 50);

        fight.Wait(0.4);
        fight.Defeat(fight.Enemy);
        fight.Wait(0.95);
        var beforeTheFirstTick = fight.Amount(Tariq.Fury);
        fight.Wait(0.1);
        var afterTheFirstTick = fight.Amount(Tariq.Fury);
        fight.Wait(9);
        var betweenPulls = fight.Amount(Tariq.Fury);
        fight.AddEnemy();
        fight.Wait(10);

        using var check = new Checks(fight);
        check.Equal(50, beforeTheFirstTick);
        check.Equal(48, afterTheFirstTick);
        check.Equal(30, betweenPulls);
        check.Equal(30, fight.Amount(Tariq.Fury));
    }

    [Theory]
    [InlineData(new int[0], 80.0)]
    [InlineData(new[] { Bloodline.TalentId }, 100.0)]
    public void Fury_Drains_By_2_A_Second_Between_Two_Pulls_Of_A_Dungeon_By_Ability_1223(int[] talents, double atTheSecondPull)
    {
        var build = JsonSerializer.Deserialize<CharacterBuild>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "tariq_character.json")))!;
        build.Talents = [.. talents];
        var dungeon = new DungeonProfile("Test", 600,
            [
                new DungeonPull("1", [new EnemyGroup(1, "Trash Mob", 3, HitPoints: 10_000)], 90),
                new DungeonPull("2", [new EnemyGroup(1, "Trash Mob", 3, HitPoints: 10_000)], 30, DowntimeSeconds: 10.5),
            ], DifficultyScaling.Levels[0].Eternal);
        var furyAtSpawn = new List<double>();
        var furyAtDeath = new List<double>();
        var simulator = new MonteCarloSimulator(() =>
        {
            var hero = HeroImporter.Import(build);
            hero.FightBegun += ctx => ctx.EnemySpawned += _ => furyAtSpawn.Add(hero.Resources.Get(Tariq.Fury).Current);
            hero.OnEnemyDefeated += (_, _) => furyAtDeath.Add(hero.Resources.Get(Tariq.Fury).Current);
            return hero;
        }, AplParser.ParseScript("actions+=/wild_swing"));
        furyAtSpawn.Clear();
        furyAtDeath.Clear();

        simulator.Run(SimTime.FromSeconds(600), iterations: 1, seeds: FightSeeds.Of(1), degreeOfParallelism: 1, fight: new FightOptions(Dungeon: dungeon));

        using var check = new Checks();
        check.Equal(100, furyAtDeath[0]);
        check.Equal(atTheSecondPull, furyAtSpawn[1]);
    }

    [Fact]
    public void Fury_Drains_To_0_And_No_Further()
    {
        var fight = StepFights.Tariq();
        fight.Set(Tariq.Fury, 5);

        fight.Defeat(fight.Enemy);
        fight.Wait(10);

        Assert.Equal(0, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Bloodline_Keeps_Fury_Out_Of_Combat_By_Its_No_Decay_Tag_And_Adds_1_A_Tick_By_Its_Infinite_Effect()
    {
        var fight = StepFights.Tariq(talents: [Bloodline.TalentId]);
        fight.Set(Tariq.Fury, 50);

        fight.Defeat(fight.Enemy);
        fight.Wait(10.05);

        Assert.Equal(60, fight.Amount(Tariq.Fury));
    }

    [Theory]
    [InlineData("Wild Swing", 3)]
    [InlineData("Face Breaker", 7)]
    [InlineData("Heavy Strike", 12)]
    public void Generators_Give_Their_Fury(string ability, double fury)
    {
        var fight = StepFights.Tariq();

        fight.Cast(ability);

        using var check = new Checks(fight);
        check.True(fight.Gains("Fury").Select(gain => gain.Value).SequenceEqual([fury]), "one gain of the generator's Fury");
        check.Equal(fury, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Generators_Give_Fury_Once_Per_Cast_Whatever_The_Enemy_Count()
    {
        var fight = StepFights.Tariq(enemies: 5);

        fight.Cast<WildSwing>();
        fight.Cast<FaceBreaker>();
        fight.Cast<HeavyStrike>();

        Assert.Equal([3.0, 7.0, 12.0], fight.Gains("Fury").Select(gain => gain.Value));
    }

    [Fact]
    public void Chain_Lightning_Gives_1_2_Fury_Per_Hit()
    {
        var fight = StepFights.Tariq();

        fight.Cast<ThunderCall>();

        fight.Cast<ChainLightning>();

        using var check = new Checks(fight);
        check.Equal(6, fight.Gains("Fury").Count);
        foreach (var gain in fight.Gains("Fury")) check.Equal(1.2, gain.Value, what: "a Chain Lightning hit's Fury");
        check.Equal(7.2, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Fury_Is_Capped_At_100()
    {
        var fight = StepFights.Tariq();
        fight.Set(Tariq.Fury, 98);

        fight.Cast<WildSwing>();

        using var check = new Checks(fight);
        check.Equal(100, fight.Amount(Tariq.Fury));
        check.Equal(1.0, fight.Overflows("Fury").Sum(overflow => overflow.Value));
    }

    [Fact]
    public void Skull_Crusher_Costs_25_Fury_And_Hammer_Storm_50()
    {
        var fight = StepFights.Tariq();
        fight.Set(Tariq.Fury, 100);

        fight.Cast<SkullCrusher>();
        fight.Cast<HammerStorm>();

        using var check = new Checks(fight);
        check.True(fight.Spends("Fury").Select(spend => spend.Value).SequenceEqual([25.0, 50.0]), "spends of 25 then 50");
        check.Equal(25, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Spenders_Need_Their_Fury()
    {
        var fight = StepFights.Tariq();

        using var check = new Checks(fight);
        fight.Set(Tariq.Fury, 24);
        check.False(fight.TryCast<SkullCrusher>().Succeeded);
        fight.Set(Tariq.Fury, 49);
        check.False(fight.TryCast<HammerStorm>().Succeeded);
        check.Equal(49, fight.Amount(Tariq.Fury));

        fight.Set(Tariq.Fury, 25);
        check.True(fight.TryCast<SkullCrusher>().Succeeded);
        fight.Set(Tariq.Fury, 50);
        check.True(fight.TryCast<HammerStorm>().Succeeded);
    }

    [Fact]
    public void Culling_Strike_Spends_Up_To_10_Fury()
    {
        var fight = StepFights.Tariq();
        fight.SetHealth(0.2);

        fight.Set(Tariq.Fury, 100);
        fight.Cast<CullingStrike>();
        fight.Wait(6);
        fight.Set(Tariq.Fury, 6);
        fight.Cast<CullingStrike>();
        fight.Wait(6);
        fight.Set(Tariq.Fury, 0);
        fight.Cast<CullingStrike>();

        using var check = new Checks(fight);
        check.True(fight.Spends("Fury").Select(spend => spend.Value).SequenceEqual([10.0, 6.0]), "spends of 10 then 6, and none for the last");
        check.Equal(0, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Focused_Wrath_Makes_The_Next_Two_Spenders_52_Percent_Cheaper()
    {
        var fight = StepFights.Tariq();
        fight.Set(Tariq.Fury, 100);

        fight.Cast<FocusedWrath>();

        fight.Cast<SkullCrusher>();
        fight.Cast<HammerStorm>();
        fight.Cast<SkullCrusher>();

        Assert.Equal([12.0, 24.0, 25.0], fight.Spends("Fury").Select(spend => spend.Value));
    }

    [Fact]
    public void Focused_Wrath_Lets_You_Cast_With_The_Reduced_Cost_Alone()
    {
        var fight = StepFights.Tariq();

        fight.Cast<FocusedWrath>();
        fight.Set(Tariq.Fury, 12);

        fight.Cast<SkullCrusher>();

        Assert.Equal([12.0], fight.Spends("Fury").Select(spend => spend.Value));
    }

    [Fact]
    public void Focused_Wrath_Lasts_15_Seconds()
    {
        var fight = StepFights.Tariq();

        fight.Cast<FocusedWrath>();
        var end = fight.CompletedAt("Focused Wrath") + 15;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.Stacks(FocusedWrath.Buff) > 0);
        fight.WaitUntil(end + 0.1);
        Assert.Equal(0, fight.Stacks(FocusedWrath.Buff));
    }

    [Fact]
    public void Each_Spender_Cast_Rolls_One_Spirit_Refund_At_1_Minus_The_17_Percent_Miss_Factor_To_The_Roll_Count_By_HeroUtils_RollForSpiritProc()
    {
        var fight = StepFights.Tariq(spirit: 0.2);
        var procs = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? false : null);
        fight.Set(Tariq.Fury, 100);

        using var check = new Checks(fight);
        fight.Cast<SkullCrusher>();
        check.Equal(1, procs.ChancesOf(Hero.SpiritRefundProc).Count, what: "rolls after Skull Crusher");
        fight.Cast<HammerStorm>();
        var rolls = procs.ChancesOf(Hero.SpiritRefundProc);
        check.Equal(2, rolls.Count, what: "rolls after Hammer Storm");
        check.Equal(1 - 0.9551357, rolls[0], 1e-6, what: "the first Spirit Refund roll's chance");
        check.Equal(1 - 0.9551357 * 0.9551357, rolls[1], 1e-6, what: "the second Spirit Refund roll's chance");
    }

    [Fact]
    public void Spirit_Refund_Is_Not_Rolled_For_Builders_Or_A_Culling_Strike_With_No_Fury()
    {
        var fight = StepFights.Tariq(spirit: 0.2);
        var procs = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? false : null);
        fight.SetHealth(0.2);

        using var check = new Checks(fight);
        fight.Cast<WildSwing>();
        fight.Cast<FaceBreaker>();
        fight.Cast<HeavyStrike>();
        check.Equal(0, procs.ChancesOf(Hero.SpiritRefundProc).Count, what: "Spirit Refund rolls after the builders");

        fight.Set(Tariq.Fury, 0);
        fight.Cast<CullingStrike>();
        check.Equal(0, procs.ChancesOf(Hero.SpiritRefundProc).Count, what: "Spirit Refund rolls after Culling Strike");
    }

    [Fact]
    public void A_Spirit_Refund_Gives_Back_The_Discounted_Fury()
    {
        var fight = StepFights.Tariq(spirit: 0.2);
        fight.ForceProcs(key => key == Hero.SpiritRefundProc ? true : null);
        fight.Set(Tariq.Fury, 100);

        fight.Cast<FocusedWrath>();

        fight.Cast<SkullCrusher>();

        using var check = new Checks(fight);
        check.True(fight.Spends("Fury").Select(spend => spend.Value).SequenceEqual([12.0]), "one spend of 12");
        check.Equal(100, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void A_Spirit_Refund_Gives_Back_The_Fury_A_Culling_Strike_Spent()
    {
        var fight = StepFights.Tariq(spirit: 0.2);
        fight.ForceProcs(key => key == Hero.SpiritRefundProc ? true : null);
        fight.SetHealth(0.2);
        fight.Set(Tariq.Fury, 10);

        fight.Cast<CullingStrike>();
        fight.Wait(1);

        using var check = new Checks(fight);
        check.True(fight.Spends("Fury").Select(spend => spend.Value).SequenceEqual([10.0]), "one spend of 10");
        check.Equal(10, fight.Amount(Tariq.Fury));
    }
}
