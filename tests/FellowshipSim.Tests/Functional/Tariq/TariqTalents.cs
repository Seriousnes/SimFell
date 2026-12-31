using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Tariq;
using FellowshipSim.Core.Heroes.Tariq.Abilities;
using FellowshipSim.Core.Heroes.Tariq.Talents;

namespace FellowshipSim.Tests.Functional;

public class TariqTalents
{
    private static StepDriver WithTalent(int talent, int enemies = 1, double crit = 0)
    {
        var fight = StepFights.Tariq(enemies: enemies, talents: [talent], crit: crit);
        fight.Set(Tariq.Fury, 100);
        fight.SetHealth(0.2);
        return fight;
    }

    private static double PlainHit<T>() where T : Ability
    {
        var fight = StepFights.Tariq().WithoutDamageSpread();
        fight.Set(Tariq.Fury, 100);
        fight.SetHealth(0.2);
        fight.Cast<T>();
        return fight.Damage<T>().First().Value;
    }

    private static double ReadyAt<T>(StepDriver fight) where T : Ability =>
        fight.Seconds() + fight.Hero.GetCooldownRemains(fight.Ability<T>(), fight.Now);

    [Fact]
    public void Left_Hand_Path_Gives_Face_Breaker_40_Percent_Crit_Chance_By_Its_Damage_Effect()
    {
        var fight = WithTalent(LeftHandPath.TalentId, crit: 0.1);

        fight.Cast<FaceBreaker>();
        fight.Cast<SkullCrusher>();

        using var check = new Checks(fight);
        check.Equal(0.5, fight.Damage<FaceBreaker>()[0].CritChance);
        check.Equal(0.1, fight.Damage<SkullCrusher>()[0].CritChance);
    }

    [Fact]
    public void Ride_The_Lightning_Gives_5_Percent_Haste_During_Thunder_Call()
    {
        var fight = WithTalent(RideTheLightning.TalentId);

        fight.Cast<ThunderCall>();
        var end = fight.CompletedAt("Thunder Call") + 21;

        fight.WaitUntil(end - 0.1);
        Assert.Equal(0.05, fight.Haste(), 1e-9);
        fight.WaitUntil(end + 0.1);
        Assert.Equal(0.0, fight.Haste(), 1e-9);
    }

    [Theory]
    [InlineData("Thunder Call", 0.05, 220)]
    [InlineData("Raging Tempest", 0.35, 283)]
    public void Ride_The_Lightning_Ticks_For_21_Seconds_At_The_Haste_Of_The_Cast_By_Its_Effect(string cast, double haste, int ticks)
    {
        var fight = StepFights.Tariq(talents: [RideTheLightning.TalentId]);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast(cast);
        Assert.Equal(haste, fight.Haste(), 1e-9);
        var end = fight.CompletedAt(cast) + 21;
        fight.WaitUntil(end + 0.1);
        var furyAtTheEnd = fight.Amount(Tariq.Fury);
        fight.WaitUntil(end + 4.1);

        using var check = new Checks(fight);
        check.Equal(ticks * 0.143, furyAtTheEnd, 1e-6);
        check.Equal(furyAtTheEnd, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Ride_The_Lightning_Ends_At_The_Death_By_The_RemoveOnDeath_Tag_Of_Its_Effects()
    {
        var fight = WithTalent(RideTheLightning.TalentId);
        fight.Cast<ThunderCall>();
        fight.Wait(5);
        Assert.Equal(0.05, fight.Haste(), 1e-9);

        fight.Hero.TriggerDied(fight.Context);
        var furyAtTheDeath = fight.Amount(Tariq.Fury);
        fight.Wait(5);

        Assert.Equal(0.0, fight.Haste(), 1e-9);
        Assert.Equal(furyAtTheDeath, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Square_Hammer_Stacks_With_Heavy_Strike_Up_To_5_For_20_Seconds()
    {
        var fight = WithTalent(SquareHammer.TalentId);

        fight.Cast<HeavyStrike>();
        Assert.Equal(1, fight.Stacks(SquareHammer.Stacks));

        fight.Apply(SquareHammer.Stacks, stacks: 5);
        fight.CastWhenReady("Heavy Strike");
        var cast = fight.CompletedAt("Heavy Strike");
        Assert.Equal(5, fight.Stacks(SquareHammer.Stacks));

        var end = cast + 20;
        fight.WaitUntil(end - 0.1);
        Assert.Equal(5, fight.Stacks(SquareHammer.Stacks));
        fight.WaitUntil(end + 0.1);
        Assert.Equal(0, fight.Stacks(SquareHammer.Stacks));
    }

    [Theory]
    [InlineData("Skull Crusher")]
    [InlineData("Hammer Storm")]
    public void Square_Hammer_Is_Consumed_By_The_Next_Spender_And_Shortens_Thunder_Call(string spender)
    {
        var fight = WithTalent(SquareHammer.TalentId);

        fight.Cast<ThunderCall>();
        fight.Apply(SquareHammer.Stacks, stacks: 3);

        fight.Cast(spender);

        using var check = new Checks(fight);
        check.Equal(0, fight.Stacks(SquareHammer.Stacks));
        check.Equal(42.0, ReadyAt<ThunderCall>(fight), 0.002);
    }

    [Fact]
    public void Square_Hammer_Gives_8_Percent_Expertise_For_4_Seconds_When_Consumed()
    {
        var plainDamage = PlainHit<SkullCrusher>();
        var fight = WithTalent(SquareHammer.TalentId).WithoutDamageSpread();
        fight.Apply(SquareHammer.Stacks, stacks: 2);
        Assert.Equal(0.0, fight.Expertise(), 1e-9);

        fight.Cast<SkullCrusher>();
        var end = fight.CompletedAt("Skull Crusher") + 4;

        AssertRatio(1.08, fight.Damage<SkullCrusher>().First().Value / plainDamage);
        Assert.Equal(0.08, fight.Expertise(), 1e-9);
        fight.WaitUntil(end - 0.1);
        Assert.Equal(0.08, fight.Expertise(), 1e-9);
        fight.WaitUntil(end + 0.1);
        Assert.Equal(0.0, fight.Expertise(), 1e-9);
    }

    [Fact]
    public void Square_Hammer_Does_Nothing_Without_Stacks()
    {
        var fight = WithTalent(SquareHammer.TalentId);

        fight.Cast<ThunderCall>();

        fight.Cast<SkullCrusher>();

        using var check = new Checks(fight);
        check.Equal(0.0, fight.Expertise());
        check.Equal(45.0, ReadyAt<ThunderCall>(fight), 0.002);
    }

    [Fact]
    public void High_Road_Gives_20_Fury_When_Leap_Smash_Hits()
    {
        var fight = WithTalent(HighRoad.TalentId, enemies: 3);
        fight.Set(Tariq.Fury, 0);

        fight.Cast<LeapSmash>();
        Assert.Equal(0, fight.Amount(Tariq.Fury));
        fight.Wait(0.5);

        Assert.Equal(new[] { 20.0 }, fight.Gains("Fury").Select(gain => gain.Value));
    }

    [Fact]
    public void High_Road_Gives_Leap_Smash_40_Percent_Crit_Chance_By_Its_Damage_Effect_1757()
    {
        var fight = WithTalent(HighRoad.TalentId, crit: 0.1);

        fight.Cast<LeapSmash>();
        fight.Cast<SkullCrusher>();
        fight.Wait(0.5);

        using var check = new Checks(fight);
        check.Equal(0.5, fight.Damage<LeapSmash>().Single().CritChance);
        check.Equal(0.1, fight.Damage<SkullCrusher>().Single().CritChance);
    }

    [Fact]
    public void High_Road_Shortens_Leap_Smash_By_10_Seconds_When_It_Hits_Nothing()
    {
        var fight = WithTalent(HighRoad.TalentId);
        fight.Set(Tariq.Fury, 0);
        fight.Defeat(fight.Enemy);

        fight.Cast<LeapSmash>();
        fight.Wait(0.5);

        using var check = new Checks(fight);
        check.Equal(10.0, ReadyAt<LeapSmash>(fight), 0.002);
        check.Equal(0, fight.Gains("Fury").Count);
    }

    [Fact]
    public void Blood_And_Thunder_Casts_A_Free_Chain_Lightning_With_Heavy_Strike()
    {
        var fight = WithTalent(BloodAndThunder.TalentId);

        fight.Cast<ThunderCall>();
        var procs = fight.ForceProcs(key => key == BloodAndThunder.ProcKey ? true : null);

        fight.Cast<HeavyStrike>();
        fight.Wait(1);

        var chances = procs.ChancesOf(BloodAndThunder.ProcKey);
        using var check = new Checks(fight);
        check.Equal(6, fight.Damage<ChainLightning>().Count);
        check.True(fight.TryCast<ChainLightning>().Succeeded);
        check.Equal(1, chances.Count);
        check.Equal(0.0618246, chances[0], 1e-6);
    }

    [Fact]
    public void Blood_And_Thunders_20_Percent_Rises_With_Each_Heavy_Strike_Without_A_Proc_By_Its_ControlledRandomBool()
    {
        var fight = WithTalent(BloodAndThunder.TalentId);
        var roll = 0;
        var procs = fight.ForceProcs(key => key == BloodAndThunder.ProcKey ? ++roll == 3 : null);

        for (var i = 0; i < 4; i++) fight.CastWhenReady("Heavy Strike");
        fight.Wait(1);

        Assert.Equal([0.0618246, 0.1198269, 0.1742433, 0.0618246], procs.ChancesOf(BloodAndThunder.ProcKey), (expected, actual) => Math.Abs(expected - actual) < 1e-6);
    }

    [Fact]
    public void Blood_And_Thunder_Does_Nothing_When_It_Does_Not_Proc()
    {
        var fight = WithTalent(BloodAndThunder.TalentId);

        fight.Cast<ThunderCall>();
        fight.ForceProcs(key => key == BloodAndThunder.ProcKey ? false : null);

        fight.Cast<HeavyStrike>();
        fight.Wait(1);

        Assert.Empty(fight.Damage<ChainLightning>());
    }

    [Fact]
    public void Blood_And_Thunder_Chain_Lightning_Works_Without_Thunder_Call_By_Its_Graph_And_194_Logged_Chains()
    {
        var fight = WithTalent(BloodAndThunder.TalentId);
        fight.ForceProcs(key => key == BloodAndThunder.ProcKey ? true : null);

        fight.Cast<HeavyStrike>();
        fight.Wait(1);

        Assert.Equal(6, fight.Damage<ChainLightning>().Count);
    }

    [Theory]
    [InlineData("Heavy Strike", BloodAndThunder.TalentId)]
    [InlineData("Skull Crusher", AceOfSpades.TalentId)]
    public void A_Free_Chain_Lightning_Starts_Half_A_Second_Later_On_The_Last_Enemy_Damaged_By_The_Talents_Graphs(string spell, int talent)
    {
        var fight = WithTalent(talent, enemies: 3);
        var last = fight.Context.AllEnemies[2];
        fight.ForceProcs(key => key == BloodAndThunder.ProcKey || key == AceOfSpades.ProcKey ? true : null);

        Assert.True(fight.StartCast(fight.Ability(spell)).Succeeded);
        fight.Context.ApplyDamage(fight.Hero, last, 1.0, canCrit: false);
        fight.Wait(1);

        var chain = fight.Damage<ChainLightning>();
        using var check = new Checks(fight);
        check.Equal(6, chain.Count);
        check.True(chain[0].Target == last.Name, "the first hit is on the last enemy damaged");
        check.Equal(fight.CompletedAt(spell) + 0.5, chain[0].Time.TotalSeconds, 0.002);
    }

    [Fact]
    public void Bloodline_Generates_1_Fury_Every_Second_At_0_Haste()
    {
        var fight = WithTalent(Bloodline.TalentId);
        fight.Set(Tariq.Fury, 0);

        fight.Wait(10.05);

        using var check = new Checks(fight);
        check.Equal(10, fight.Amount(Tariq.Fury));
        foreach (var gain in fight.Gains("Fury")) check.Equal(1.0, gain.Value, what: $"the gain at {gain.Time.TotalSeconds:F3}s");
    }

    [Fact]
    public void Bloodline_Keeps_Its_Period_When_Haste_Changes_In_The_Fight_By_The_Binarys_Dot_And_Hot_Filter()
    {
        var fight = WithTalent(Bloodline.TalentId);
        fight.Set(Tariq.Fury, 0);
        fight.Wait(2.05);

        var before = fight.Hero.GetHaste(fight.Now);
        fight.Apply(Hero.SpiritOfHeroism);
        Assert.True(fight.Hero.GetHaste(fight.Now) > before);
        fight.Wait(8);

        Assert.Equal(10, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Bloodline_Generates_Fury_Out_Of_Combat_By_Its_Infinite_Effect()
    {
        var fight = StepFights.Tariq(enemies: 0, talents: [Bloodline.TalentId]);

        fight.Wait(10.05);

        Assert.Equal(10, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void Bloodline_Starts_Again_At_A_Revive_With_The_Haste_Of_That_Moment_By_34_Logged_Lives()
    {
        var fight = WithTalent(Bloodline.TalentId);
        fight.Set(Tariq.Fury, 0);
        fight.Wait(2.05);
        fight.Hero.TriggerDied(fight.Context);
        fight.Wait(5);
        Assert.Equal(2, fight.Amount(Tariq.Fury));

        fight.Apply(Hero.SpiritOfHeroism);
        Assert.Equal(0.30, fight.Haste(), 1e-9);
        fight.Hero.TriggerRevived(fight.Context);
        fight.Wait(10.05);

        Assert.Equal(15, fight.Amount(Tariq.Fury));
    }

    [Fact]
    public void The_Motherload_Adds_50_Percent_Per_Other_Enemy_By_Its_Tuning_Row_And_3135_Logged_Hits()
    {
        var crowdScenario = WithTalent(TheMotherload.TalentId, enemies: 3).WithoutDamageSpread();

        crowdScenario.Cast<ThunderCall>();
        crowdScenario.Cast<ChainLightning>();
        var crowdHits = crowdScenario.Damage<ChainLightning>();

        var singleScenario = WithTalent(TheMotherload.TalentId).WithoutDamageSpread();

        singleScenario.Cast<ThunderCall>();
        singleScenario.Cast<ChainLightning>();
        var singleHits = singleScenario.Damage<ChainLightning>();

        Assert.Equal(6, crowdHits.Count);
        Assert.Equal(new[] { 1.0, 1.5, 2.0, 2.0, 2.0, 2.0 }, crowdHits.Select(h => h.Value / crowdHits[0].Value).ToArray(),
            (a, b) => Math.Abs(a - b) < RatioTolerance);
        Assert.All(singleHits, h => Assert.Equal(singleHits[0].Value, h.Value, 1e-6));
    }

    [Fact]
    public void Thunderstruck_And_The_Motherload_Add_Up_On_One_Arc_By_The_Motherloads_Graph()
    {
        var fight = StepFights.Tariq(enemies: 3, talents: [Thunderstruck.TalentId, TheMotherload.TalentId]).WithoutDamageSpread();
        fight.Set(Tariq.Fury, 100);

        fight.Cast<ThunderCall>();

        fight.Cast<ChainLightning>();
        var hits = fight.Damage<ChainLightning>();

        Assert.Equal(9, hits.Count);
        Assert.Equal(new[] { 1.0, 1.5, 2.0, 2.0, 2.0, 2.0, 2.0, 2.0, 2.0 }, hits.Select(h => h.Value / hits[0].Value).ToArray(),
            (a, b) => Math.Abs(a - b) < RatioTolerance);
    }

    [Fact]
    public void Mouth_For_War_Gives_A_Stack_Of_Focused_Wrath_Per_Leap_Smash()
    {
        var fight = WithTalent(MouthForWar.TalentId, enemies: 3);

        fight.Cast<LeapSmash>();
        Assert.Equal(0, fight.Stacks(FocusedWrath.Buff));
        fight.Wait(0.5);
        Assert.Equal(1, fight.Stacks(FocusedWrath.Buff));

        fight.ResetCooldown<LeapSmash>();
        fight.Cast<LeapSmash>();
        fight.Wait(0.5);
        Assert.Equal(2, fight.Stacks(FocusedWrath.Buff));
    }

    [Fact]
    public void Thunderstruck_Adds_3_Bounces_To_Chain_Lightning()
    {
        var fight = WithTalent(Thunderstruck.TalentId);
        fight.Set(Tariq.Fury, 0);

        fight.Cast<ThunderCall>();

        fight.Cast<ChainLightning>();
        var hits = fight.Damage<ChainLightning>();

        using var check = new Checks(fight);
        check.Equal(9, hits.Count);
        check.Equal(10.8, fight.Amount(Tariq.Fury), 1e-6);
    }

    [Fact]
    public void Pneuma_Gives_A_Spirit_Point_With_Each_Culling_Strike_By_Its_Graph()
    {
        var fight = WithTalent(Pneuma.TalentId);
        fight.Set(Tariq.Fury, 20);

        var before = fight.Amount(Hero.SpiritPoints);
        fight.Cast<CullingStrike>();
        Assert.Equal(1, fight.Amount(Hero.SpiritPoints) - before, 1e-9);

        fight.Wait(6);
        fight.Set(Tariq.Fury, 0);
        before = fight.Amount(Hero.SpiritPoints);
        fight.Cast<CullingStrike>();
        Assert.Equal(1, fight.Amount(Hero.SpiritPoints) - before, 1e-9);
    }

    [Fact]
    public void Sledgehammer_Deals_10_Percent_Of_Skull_Crusher_To_Enemies_Near()
    {
        var fight = WithTalent(Sledgehammer.TalentId, enemies: 3, crit: 0.5).WithoutDamageSpread();

        fight.Cast<SkullCrusher>();
        var hit = fight.Damage<SkullCrusher>().Single();
        var splashes = fight.Damage("Sledgehammer");

        Assert.Equal(2, splashes.Count);
        Assert.DoesNotContain(splashes, s => s.Target == fight.Enemy.Name);
        Assert.All(splashes, s =>
        {
            AssertRatio(0.1, s.Value / hit.Value);
            Assert.Equal(0.0, s.CritChance, 1e-9);
        });
    }

    [Fact]
    public void Sledgehammer_Does_Not_Splash_The_Thunder_Bolt()
    {
        var fight = WithTalent(Sledgehammer.TalentId, enemies: 3).WithoutDamageSpread();

        fight.Cast<ThunderCall>();

        fight.Cast<SkullCrusher>();
        var physicalHit = fight.Damage<SkullCrusher>().First().Value;
        var splashes = fight.Damage("Sledgehammer");

        Assert.Equal(2, splashes.Count);
        Assert.All(splashes, s => AssertRatio(0.1, s.Value / physicalHit));
    }

    [Fact]
    public void Sledgehammer_Falls_Off_Beyond_8_Enemies_Other_Than_Its_Target_By_Its_Graph_And_335_Logged_Casts()
    {
        double Splash(int enemies)
        {
            var fight = WithTalent(Sledgehammer.TalentId, enemies: enemies).WithoutDamageSpread();
            fight.Cast<SkullCrusher>();
            return fight.Damage("Sledgehammer")[0].Value;
        }

        AssertRatio(Math.Sqrt(8.0 / 12), Splash(13) / Splash(9));
    }

    [Fact]
    public void Sledgehammer_Takes_A_Tenth_Of_The_Boosted_Hit()
    {
        var fight = StepFights.Tariq(enemies: 3, talents: [Sledgehammer.TalentId, ThemBones.TalentId]).WithoutDamageSpread();
        fight.Set(Tariq.Fury, 100);
        fight.ForceProcs(key => key == ThemBones.ProcKey ? true : null);

        fight.Cast<FocusedWrath>();

        fight.Cast<SkullCrusher>();
        var hit = fight.Damage<SkullCrusher>().Single();
        var splashes = fight.Damage("Sledgehammer");

        Assert.Equal(2, splashes.Count);
        Assert.All(splashes, s => AssertRatio(0.1, s.Value / hit.Value));
    }

    [Fact]
    public void Far_Beyond_Driven_Gives_1_5_Percent_Spirit_Per_Heavy_Strike_Up_To_5_For_20_Seconds()
    {
        var fight = WithTalent(FarBeyondDriven.TalentId);

        fight.Cast<HeavyStrike>();
        Assert.Equal(0.015, fight.Spirit(), 1e-9);

        fight.Apply(FarBeyondDriven.Buff, stacks: 5);
        fight.CastWhenReady("Heavy Strike");
        var cast = fight.CompletedAt("Heavy Strike");
        Assert.Equal(5, fight.Stacks(FarBeyondDriven.Buff));
        Assert.Equal(0.075, fight.Spirit(), 1e-9);

        var end = cast + 20;
        fight.WaitUntil(end - 0.1);
        Assert.Equal(0.075, fight.Spirit(), 1e-9);
        fight.WaitUntil(end + 0.1);
        Assert.Equal(0.0, fight.Spirit(), 1e-9);
    }

    [Fact]
    public void Kill_Em_All_Resets_Heavy_Strike_And_Gives_2_Stacks_For_8_Seconds()
    {
        var fight = WithTalent(KillEmAll.TalentId);
        var proc = false;
        var procs = fight.ForceProcs(key => key == KillEmAll.ProcKey ? proc : null);

        fight.Cast<HeavyStrike>();
        Assert.False(fight.TryCast<HeavyStrike>().Succeeded);
        fight.Cast<ThunderCall>();
        fight.Cast<FocusedWrath>();
        Assert.DoesNotContain(procs.Rolls.Skip(1), r => r.Key == KillEmAll.ProcKey);

        proc = true;
        fight.Cast<WildSwing>();

        Assert.Equal(2, fight.Stacks(KillEmAll.Buff));
        Assert.Equal(0.0156419, procs.ChancesOf(KillEmAll.ProcKey).Last(), 1e-6);
        Assert.Equal(0.0, fight.Hero.GetCooldownRemains(fight.Hero.GetAbility("Heavy Strike")!, fight.Now), 1e-9);
        var end = fight.CompletedAt("Wild Swing") + 8;
        fight.WaitUntil(end - 0.1);
        Assert.Equal(2, fight.Stacks(KillEmAll.Buff));
        fight.WaitUntil(end + 0.1);
        Assert.Equal(0, fight.Stacks(KillEmAll.Buff));
    }

    [Fact]
    public void Kill_Em_All_Has_No_Roll_While_Its_Buff_Is_Up_And_A_Rising_10_Percent_By_Its_Graph_And_ControlledRandomBool()
    {
        var fight = WithTalent(KillEmAll.TalentId);
        var roll = 0;
        var procs = fight.ForceProcs(key => key == KillEmAll.ProcKey ? ++roll == 3 : null);

        for (var i = 0; i < 5; i++) fight.CastWhenReady("Wild Swing");
        Assert.Equal([0.0156419, 0.0310392, 0.0461956], procs.ChancesOf(KillEmAll.ProcKey), (expected, actual) => Math.Abs(expected - actual) < 1e-6);

        fight.Remove(KillEmAll.Buff);
        fight.CastWhenReady("Wild Swing");
        Assert.Equal(0.0156419, procs.ChancesOf(KillEmAll.ProcKey).Last(), 1e-6);
        Assert.Equal(4, procs.ChancesOf(KillEmAll.ProcKey).Count);
    }

    [Fact]
    public void Kill_Em_All_Makes_The_Next_Two_Heavy_Strikes_Deal_150_Percent_More()
    {
        var plainDamage = PlainHit<HeavyStrike>();
        var fight = WithTalent(KillEmAll.TalentId).WithoutDamageSpread();
        fight.ForceProcs(key => key == KillEmAll.ProcKey ? false : null);
        fight.Apply(KillEmAll.Buff, stacks: 2);

        fight.Cast<HeavyStrike>();
        Assert.Equal(1, fight.Stacks(KillEmAll.Buff));
        fight.CastWhenReady("Heavy Strike");
        Assert.Equal(0, fight.Stacks(KillEmAll.Buff));
        fight.CastWhenReady("Heavy Strike");

        var hits = fight.Ticks(HeavyStrike.TargetEffectId);
        using var check = new Checks(fight);
        check.Ratio(2.5, hits[0].Value / plainDamage);
        check.Ratio(2.5, hits[1].Value / plainDamage);
        check.Ratio(1.0, hits[2].Value / plainDamage);
    }

    [Fact]
    public void Kill_Em_All_Makes_The_Heavy_Strike_Cooldown_Recover_2_6_Times_As_Fast()
    {
        var fight = WithTalent(KillEmAll.TalentId);
        fight.ForceProcs(key => key == KillEmAll.ProcKey ? false : null);
        fight.Apply(KillEmAll.Buff, stacks: 2);

        fight.Cast<HeavyStrike>();
        Assert.Equal(1, fight.Stacks(KillEmAll.Buff));
        var end = fight.CompletedAt("Heavy Strike") + 8.0 / 2.6;

        fight.WaitUntil(end - 0.1);
        Assert.False(fight.IsReady<HeavyStrike>());
        fight.WaitUntil(end + 0.1);
        Assert.True(fight.IsReady<HeavyStrike>());
    }

    [Fact]
    public void A_Heavy_Strike_Triggers_All_Its_Talents()
    {
        var fight = StepFights.Tariq(talents: [SquareHammer.TalentId, FarBeyondDriven.TalentId, KillEmAll.TalentId, BloodAndThunder.TalentId]);
        fight.Set(Tariq.Fury, 100);
        var procs = fight.ForceProcs(key => key == KillEmAll.ProcKey || key == BloodAndThunder.ProcKey ? false : null);

        fight.Cast<HeavyStrike>();

        using var check = new Checks(fight);
        check.Equal(1, fight.Stacks(SquareHammer.Stacks));
        check.Equal(1, fight.Stacks(FarBeyondDriven.Buff));
        check.Equal(0, procs.ChancesOf(KillEmAll.ProcKey).Count);
        check.Equal(1, procs.ChancesOf(BloodAndThunder.ProcKey).Count);
    }

    [Fact]
    public void Ace_Of_Spades_Gives_Chain_Lightning_2_Charges()
    {
        var fight = WithTalent(AceOfSpades.TalentId);

        fight.Cast<ThunderCall>();
        fight.ForceProcs(key => key == AceOfSpades.ProcKey ? false : null);

        fight.Cast<ChainLightning>();
        var end = fight.CompletedAt("Chain Lightning") + 8;
        fight.Cast<ChainLightning>();
        Assert.False(fight.TryCast<ChainLightning>().Succeeded);

        fight.WaitUntil(end - 0.1);
        Assert.False(fight.TryCast<ChainLightning>().Succeeded);
        fight.WaitUntil(end + 0.1);
        Assert.True(fight.TryCast<ChainLightning>().Succeeded);
    }

    [Fact]
    public void Ace_Of_Spades_Casts_A_Free_Chain_Lightning_At_3_Procs_Per_Minute()
    {
        var fight = WithTalent(AceOfSpades.TalentId);
        var procs = fight.ForceProcs(key => key == AceOfSpades.ProcKey ? true : null);
        fight.Wait(10);

        fight.Cast<SkullCrusher>();
        fight.Wait(1);

        var chances = procs.ChancesOf(AceOfSpades.ProcKey);
        Assert.Single(chances);
        Assert.Equal(3.0 * 10 / 60, chances[0], 1e-9);
        Assert.Equal(6, fight.Damage<ChainLightning>().Count);

        fight.Cast<ThunderCall>();
        fight.Cast<ChainLightning>();
        Assert.True(fight.TryCast<ChainLightning>().Succeeded);
    }

    [Theory]
    [InlineData("Skull Crusher", 1, 1)]
    [InlineData("Hammer Storm", 1, 3)]
    [InlineData("Hammer Storm", 2, 6)]
    public void Ace_Of_Spades_Rolls_For_Each_Physical_Hit_And_No_Thunder_Bolt_By_Its_Graph(string spender, int enemies, int rolls)
    {
        var fight = WithTalent(AceOfSpades.TalentId, enemies: enemies);
        var procs = fight.ForceProcs(key => key == AceOfSpades.ProcKey ? false : null);

        fight.Cast<ThunderCall>();
        fight.Cast(spender);
        fight.Wait(1.5);

        Assert.Equal(rolls, procs.ChancesOf(AceOfSpades.ProcKey).Count);
    }

    [Fact]
    public void Ace_Of_Spades_Rolls_For_Each_Sledgehammer_Splash_By_Its_Damage_Tag()
    {
        var fight = StepFights.Tariq(enemies: 3, talents: [AceOfSpades.TalentId, Sledgehammer.TalentId]);
        fight.Set(Tariq.Fury, 100);
        var procs = fight.ForceProcs(key => key == AceOfSpades.ProcKey ? false : null);

        fight.Cast<SkullCrusher>();

        Assert.Equal(3, procs.ChancesOf(AceOfSpades.ProcKey).Count);
    }

    [Fact]
    public void Schism_Makes_The_Next_Other_Spender_Deal_150_Percent_More()
    {
        var plainStormDamage = PlainHit<HammerStorm>();
        var plainCrusherDamage = PlainHit<SkullCrusher>();
        var fight = WithTalent(Schism.TalentId).WithoutDamageSpread();
        fight.Set(Tariq.Fury, 200);
        var procs = fight.ForceProcs(key => key == Schism.SkullCrusherProcKey || key == Schism.HammerStormProcKey ? true : null);

        fight.Cast<SkullCrusher>();
        Assert.Equal(1, fight.Stacks(Schism.HammerStormBuff));
        fight.Cast<HammerStorm>();
        Assert.Equal(1, fight.Stacks(Schism.SkullCrusherBuff));
        fight.Cast<SkullCrusher>();

        using var check = new Checks(fight);
        check.Ratio(2.5, fight.Damage<HammerStorm>()[0].Value / plainStormDamage);
        check.Ratio(2.5, fight.Damage<SkullCrusher>()[1].Value / plainCrusherDamage);
        check.Equal(3, procs.ChancesOf(Schism.SkullCrusherProcKey).Count + procs.ChancesOf(Schism.HammerStormProcKey).Count);
    }

    [Fact]
    public void Schisms_Third_Skull_Crusher_In_A_Row_Without_A_Proc_Has_A_45_5_Percent_Chance_By_Its_ControlledRandomBool()
    {
        var fight = WithTalent(Schism.TalentId);
        var roll = 0;
        var procs = fight.ForceProcs(key => key == Schism.HammerStormProcKey ? ++roll == 3 : null);

        for (var i = 0; i < 4; i++)
        {
            fight.Set(Tariq.Fury, 100);
            fight.CastWhenReady("Skull Crusher");
        }

        var chances = procs.ChancesOf(Schism.HammerStormProcKey);
        using var check = new Checks(fight);
        check.Equal(4, chances.Count);
        check.Equal(0.18324655, chances[0], 1e-6);
        check.Equal(0.33291380, chances[1], 1e-6);
        check.Equal(0.45515505, chances[2], 1e-6);
        check.Equal(0.18324655, chances[3], 1e-6);
    }

    [Fact]
    public void Schism_Has_One_Stream_For_Skull_Crusher_And_One_For_Hammer_Storm_By_Its_Two_Stream_Tags()
    {
        var fight = WithTalent(Schism.TalentId);
        var procs = fight.ForceProcs(key => key == Schism.SkullCrusherProcKey || key == Schism.HammerStormProcKey ? false : null);

        foreach (var spender in new[] { "Skull Crusher", "Skull Crusher", "Hammer Storm" })
        {
            fight.Set(Tariq.Fury, 100);
            fight.CastWhenReady(spender);
        }
        fight.Wait(3);

        Assert.Equal(0.33291380, procs.ChancesOf(Schism.HammerStormProcKey).Last(), 1e-6);
        Assert.Equal(0.18324655, Assert.Single(procs.ChancesOf(Schism.SkullCrusherProcKey)), 1e-6);
    }

    [Fact]
    public void Schism_Stacks_Up_To_2()
    {
        var fight = WithTalent(Schism.TalentId);
        fight.ForceProcs(key => key == Schism.HammerStormProcKey ? true : null);

        fight.Cast<SkullCrusher>();
        fight.Cast<SkullCrusher>();
        fight.Cast<SkullCrusher>();

        Assert.Equal(2, fight.Stacks(Schism.HammerStormBuff));
    }

    [Fact]
    public void Schism_Does_Not_Boost_The_Same_Spender()
    {
        var fight = WithTalent(Schism.TalentId);
        fight.ForceProcs(key => key == Schism.SkullCrusherProcKey || key == Schism.HammerStormProcKey ? true : null);

        fight.Cast<SkullCrusher>();

        using var check = new Checks(fight);
        check.Equal(0, fight.Stacks(Schism.SkullCrusherBuff));
        check.Equal(1, fight.Stacks(Schism.HammerStormBuff));
    }

    [Fact]
    public void Focused_Wrath_And_Schism_Multiply_On_One_Skull_Crusher()
    {
        var plainDamage = PlainHit<SkullCrusher>();
        var fight = WithTalent(Schism.TalentId).WithoutDamageSpread();
        fight.ForceProcs(key => key == Schism.SkullCrusherProcKey || key == Schism.HammerStormProcKey ? false : null);
        fight.Apply(Schism.SkullCrusherBuff);

        fight.Cast<FocusedWrath>();

        fight.Cast<SkullCrusher>();

        using var check = new Checks(fight);
        check.Ratio(1.1 * 2.5, fight.Damage<SkullCrusher>().First().Value / plainDamage);
        check.Equal(0, fight.Stacks(Schism.SkullCrusherBuff));
        check.Equal(1, fight.Stacks(FocusedWrath.Buff));
    }

    [Fact]
    public void Schism_Boosts_All_Three_Spins_Of_Hammer_Storm()
    {
        var plainScenario = StepFights.Tariq().WithoutDamageSpread();
        plainScenario.Set(Tariq.Fury, 100);

        plainScenario.Cast<HammerStorm>();
        plainScenario.Wait(1.5);
        var plainSpins = plainScenario.Damage<HammerStorm>();

        var schismScenario = StepFights.Tariq(talents: [Schism.TalentId]).WithoutDamageSpread();
        schismScenario.Set(Tariq.Fury, 100);
        schismScenario.ForceProcs(key => key == Schism.SkullCrusherProcKey || key == Schism.HammerStormProcKey ? false : null);
        schismScenario.Apply(Schism.HammerStormBuff);

        schismScenario.Cast<HammerStorm>();
        schismScenario.Wait(1.5);
        var schismSpins = schismScenario.Damage<HammerStorm>();

        using var check = new Checks(schismScenario);
        for (var i = 0; i < 3; i++) check.Ratio(2.5, schismSpins[i].Value / plainSpins[i].Value, what: $"spin {i + 1} over the plain one");
        check.Equal(0, schismScenario.Stacks(Schism.HammerStormBuff));
    }

    [Fact]
    public void Them_Bones_Adds_100_Percent_Crit_Chance_To_Skull_Crusher_And_Its_Thunder_Bolt()
    {
        var fight = WithTalent(ThemBones.TalentId);

        fight.Cast<ThunderCall>();
        var procs = fight.ForceProcs(key => key == ThemBones.ProcKey ? true : null);

        fight.Cast<SkullCrusher>();

        var chances = procs.ChancesOf(ThemBones.ProcKey);
        using var check = new Checks(fight);
        check.Equal(1.0, fight.Damage<SkullCrusher>().Single().CritChance);
        check.Equal(1.0, fight.Damage("Thunder Call: Skull Crusher").Single().CritChance);
        check.Equal(1, chances.Count);
        check.Equal(0.13636714, chances[0], 1e-6);
    }

    [Fact]
    public void Them_Bones_30_Percent_Rises_With_Each_Skull_Crusher_Without_A_Proc_By_Its_ControlledRandomBool()
    {
        var fight = WithTalent(ThemBones.TalentId);
        var roll = 0;
        var procs = fight.ForceProcs(key => key == ThemBones.ProcKey ? ++roll == 3 : null);

        for (var i = 0; i < 4; i++)
        {
            fight.Set(Tariq.Fury, 100);
            fight.CastWhenReady("Skull Crusher");
        }

        Assert.Equal([0.13636714, 0.25413828, 0.35584932, 0.13636714], procs.ChancesOf(ThemBones.ProcKey), (expected, actual) => Math.Abs(expected - actual) < 1e-6);
    }

    [Fact]
    public void Them_Bones_Only_Affects_Skull_Crusher_When_It_Procs()
    {
        var fight = WithTalent(ThemBones.TalentId, crit: 0.1);
        var proc = false;
        fight.ForceProcs(key => key == ThemBones.ProcKey ? proc : null);

        fight.Cast<SkullCrusher>();
        proc = true;
        fight.Cast<FaceBreaker>();

        using var check = new Checks(fight);
        check.Equal(0.1, fight.Damage<SkullCrusher>().Single().CritChance);
        check.Equal(0.1, fight.Damage<FaceBreaker>().First().CritChance);
    }

    [Theory]
    [InlineData("Thunder Call: Skull Crusher")]
    [InlineData("Thunder Call: Hammer Storm")]
    [InlineData("Chain Lightning")]
    [InlineData("Raging Currents")]
    public void Crack_The_Sky_Adds_20_Percent_Crit_Chance_By_Effects_1763_1767_1774_And_1781(string lightning)
    {
        var fight = WithTalent(CrackTheSky.TalentId, crit: 0.1);
        fight.Set(Hero.SpiritPoints, 100);

        if (lightning == "Raging Currents") fight.Cast<RagingTempest>();
        else fight.Cast<ThunderCall>();
        fight.Cast<SkullCrusher>();
        fight.Cast<HeavyStrike>();
        fight.Cast<HammerStorm>();
        fight.Cast<ChainLightning>();
        fight.Wait(2);
        var hits = fight.Damage(lightning);

        Assert.NotEmpty(hits);
        Assert.All(hits, h => Assert.Equal(0.3, h.CritChance, 1e-9));
        Assert.All(fight.Damage<SkullCrusher>(), h => Assert.Equal(0.1, h.CritChance, 1e-9));
        Assert.All(fight.Damage<HammerStorm>(), h => Assert.Equal(0.1, h.CritChance, 1e-9));
    }

    [Fact]
    public void Raging_Tempests_Impact_Does_Not_Gain_Crack_The_Sky_By_Its_Damage_Effect_2173()
    {
        var fight = WithTalent(CrackTheSky.TalentId, crit: 0.1);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast<RagingTempest>();
        fight.Wait(0.5);
        var hits = fight.Damage<RagingTempest>();

        Assert.NotEmpty(hits);
        Assert.All(hits, h => Assert.Equal(0.1, h.CritChance, 1e-9));
    }

    [Fact]
    public void Thunder_Call_Heavy_Strike_Does_Not_Gain_Crack_The_Sky_By_Its_Effect_And_19756_Logged_Hits()
    {
        var fight = WithTalent(CrackTheSky.TalentId, crit: 0.1);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast<ThunderCall>();
        fight.Cast<HeavyStrike>();
        fight.Wait(2);
        var hits = fight.Damage("Thunder Call: Heavy Strike");

        Assert.NotEmpty(hits);
        Assert.All(hits, h => Assert.Equal(0.1, h.CritChance, 1e-9));
    }

    [Fact]
    public void Killing_In_The_Name_Gives_Culling_Strike_50_Percent_Crit_Chance_By_Its_Damage_Effect()
    {
        var fight = WithTalent(KillingInTheName.TalentId, crit: 0.1);

        fight.Cast<CullingStrike>();
        fight.Cast<SkullCrusher>();

        using var check = new Checks(fight);
        check.Equal(0.6, fight.Damage<CullingStrike>()[0].CritChance);
        check.Equal(0.1, fight.Damage<SkullCrusher>()[0].CritChance);
    }
}
