using FellowshipSim.Core.Heroes.Rime.Abilities;
using FellowshipSim.Core.Heroes.Rime.Talents;

namespace FellowshipSim.Tests.Functional;

public class RimeTalents
{
    private static void ColdSnapWhenReady(StepDriver fight)
    {
        while (fight.Charges<ColdSnap>() == 0) fight.Wait(0.5);
        fight.Cast<ColdSnap>();
    }

    [Fact]
    public void Greater_Glacial_Blast_Adds_40_Percent_Damage_To_Glacial_Blast()
    {
        var plainScenario = StepFights.Rime().WithoutDamageSpread();
        plainScenario.RimeOf().WinterOrbs = 2;

        plainScenario.Cast<GlacialBlast>();
        var plainBlastDamage = plainScenario.Damage<GlacialBlast>().First().Value;

        var greaterScenario = StepFights.Rime(talents: [GreaterGlacialBlast.TalentId]).WithoutDamageSpread();
        greaterScenario.RimeOf().WinterOrbs = 2;

        greaterScenario.Cast<GlacialBlast>();
        var greaterBlastDamage = greaterScenario.Damage<GlacialBlast>().First().Value;

        AssertRatio(1.4, greaterBlastDamage / plainBlastDamage);
    }

    [Fact]
    public void Greater_Glacial_Blast_Adds_40_Percent_Damage_To_Talon_Strike()
    {
        var plainScenario = StepFights.Rime(talents: [IcyTalons.TalentId]).WithoutDamageSpread();
        plainScenario.RimeOf().WinterOrbs = 1;

        plainScenario.Cast<TalonStrike>();
        var plainStrikeDamage = plainScenario.Damage<TalonStrike>().First().Value;

        var greaterScenario = StepFights.Rime(talents: [IcyTalons.TalentId, GreaterGlacialBlast.TalentId]).WithoutDamageSpread();
        greaterScenario.RimeOf().WinterOrbs = 1;

        greaterScenario.Cast<TalonStrike>();
        var greaterStrikeDamage = greaterScenario.Damage<TalonStrike>().First().Value;

        AssertRatio(1.4, greaterStrikeDamage / plainStrikeDamage);
    }

    [Fact]
    public void Burstbolter_Adds_30_Percent_Damage_To_Bursting_Ice()
    {
        double FirstPulse(params int[] talents)
        {
            var fight = StepFights.Rime(talents: talents).WithoutDamageSpread();

            fight.Cast<BurstingIce>();
            fight.Wait(4.0);
            return fight.Damage<BurstingIce>().First().Value;
        }

        AssertRatio(1.3, FirstPulse(Burstbolter.TalentId) / FirstPulse());
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    public void Soulfrost_Torrent_Ticks_Are_Certain_Crits_Scaled_Again_By_Crit_Chance(double crit)
    {
        var plainScenario = StepFights.Rime().WithoutDamageSpread();

        plainScenario.Cast<FreezingTorrent>();
        var plainTickDamage = plainScenario.Damage<FreezingTorrent>().First().Value;

        var soulfrostScenario = StepFights.Rime(crit: crit, talents: [SoulfrostTorrent.TalentId]).WithoutDamageSpread();
        soulfrostScenario.Apply(SoulfrostTorrent.Buff);

        soulfrostScenario.Cast<FreezingTorrent>();
        var ticks = soulfrostScenario.Damage<FreezingTorrent>();

        using var check = new Checks(soulfrostScenario);
        check.True(ticks.Count > 0, "the torrent ticked");
        for (var i = 0; i < ticks.Count; i++)
            check.Ratio((2 + crit) * (1 + crit), ticks[i].Value / plainTickDamage, what: $"tick {i + 1}");
    }

    [Fact]
    public void Biting_Cold_Makes_Critical_Strikes_10_Percent_Stronger()
    {
        var plainScenario = StepFights.Rime().WithoutDamageSpread();

        plainScenario.Cast<FrostBolt>(crit: true);
        var plainCritDamage = plainScenario.Damage<FrostBolt>().First().Value;

        var bitingColdScenario = StepFights.Rime(talents: [BitingCold.TalentId]).WithoutDamageSpread();

        bitingColdScenario.Cast<FrostBolt>(crit: true);
        var bitingCritDamage = bitingColdScenario.Damage<FrostBolt>().First().Value;

        AssertRatio(1.1, bitingCritDamage / plainCritDamage);
    }

    [Fact]
    public void Icy_Talons_Replaces_Glacial_Blast_And_Ice_Comet()
    {
        var fight = StepFights.Rime(talents: [IcyTalons.TalentId]);
        fight.RimeOf().WinterOrbs = 5;

        using var check = new Checks(fight);
        check.False(fight.TryCast<GlacialBlast>().Succeeded);
        check.False(fight.TryCast<IceComet>().Succeeded);
        check.Equal(5, fight.RimeOf().WinterOrbs);
    }

    [Fact]
    public void Glacial_Assault_Gains_A_Stack_From_Each_Cold_Snap_Up_To_4()
    {
        var fight = StepFights.Rime(talents: [GlacialAssault.TalentId]);

        using var check = new Checks(fight);
        for (var stacks = 1; stacks <= 5; stacks++)
        {
            ColdSnapWhenReady(fight);
            check.Equal(Math.Min(stacks, 4), fight.Stacks(GlacialAssault.Buff), what: $"stacks after Cold Snap {stacks}");
        }
    }

    [Fact]
    public void Glacial_Assault_Free_Blast_Deals_40_Percent_More_And_Uses_Up_The_Stacks()
    {
        var plainScenario = StepFights.Rime().WithoutDamageSpread();
        plainScenario.RimeOf().WinterOrbs = 2;

        plainScenario.Cast<GlacialBlast>();
        var plainBlastDamage = plainScenario.Damage<GlacialBlast>().First().Value;

        var glacialAssaultScenario = StepFights.Rime(talents: [GlacialAssault.TalentId]).WithoutDamageSpread();
        glacialAssaultScenario.Apply(GlacialAssault.Buff, stacks: 4);
        glacialAssaultScenario.RimeOf().WinterOrbs = 0;

        glacialAssaultScenario.Cast<GlacialBlast>();
        var freeBlastDamage = glacialAssaultScenario.Damage<GlacialBlast>().First().Value;

        using var check = new Checks(glacialAssaultScenario);
        check.Ratio(1.4, freeBlastDamage / plainBlastDamage);
        check.Equal(0, glacialAssaultScenario.Stacks(GlacialAssault.Buff));
        check.False(glacialAssaultScenario.TryCast<GlacialBlast>().Succeeded);
    }

    [Fact]
    public void A_Free_Glacial_Assault_Talon_Strike_Strikes_5_Times()
    {
        var fight = StepFights.Rime(talents: [GlacialAssault.TalentId, IcyTalons.TalentId]);
        fight.Apply(GlacialAssault.Buff, stacks: 4);

        fight.Cast<TalonStrike>();
        fight.Wait(3.0);

        Assert.Equal(5, fight.Damage<TalonStrike>().Count);
    }

    [Fact]
    public void Icy_Flow_Gains_A_Stack_From_Cold_Snap_For_15_Seconds()
    {
        var fight = StepFights.Rime(talents: [IcyFlow.TalentId]);

        fight.Cast<ColdSnap>();
        var start = fight.CompletedAt("Cold Snap");

        using var check = new Checks(fight);
        check.Equal(1, fight.Stacks(IcyFlow.Buff));

        fight.WaitUntil(start + 14.9);
        check.Equal(1, fight.Stacks(IcyFlow.Buff));
        fight.WaitUntil(start + 15.1);
        check.Equal(0, fight.Stacks(IcyFlow.Buff));
    }

    [Theory]
    [InlineData(false, 0.0)]
    [InlineData(true, 0.4)]
    public void Icy_Flow_Hastes_And_Crits_The_Next_Glacial_Blast(bool greater, double haste)
    {
        var fight = StepFights.Rime(haste: haste, talents: greater ? [IcyFlow.TalentId, GreaterGlacialBlast.TalentId] : [IcyFlow.TalentId]);

        fight.Cast<ColdSnap>();
        fight.Cast<ColdSnap>();
        fight.RimeOf().WinterOrbs = 2;

        using var check = new Checks(fight);
        check.Equal(2, fight.Stacks(IcyFlow.Buff));

        fight.Cast<GlacialBlast>();

        check.Seconds((greater ? 2.0 : 1.5) / (1 + haste + 0.5), fight.LastCastDuration("Glacial Blast"));
        check.Equal(0.2, fight.Damage<GlacialBlast>().First().CritChance);
        check.Equal(1, fight.Stacks(IcyFlow.Buff));
    }

    [Fact]
    public void Icy_Flow_Crits_The_Next_Ice_Comet()
    {
        var fight = StepFights.Rime(talents: [IcyFlow.TalentId]);

        fight.Cast<ColdSnap>();
        fight.RimeOf().WinterOrbs = 2;

        fight.Cast<IceComet>();
        fight.Wait(4.0);

        using var check = new Checks(fight);
        check.Equal(0.2, fight.Damage<IceComet>().First().CritChance);
        check.Equal(0, fight.Stacks(IcyFlow.Buff));
    }

    [Fact]
    public void Avalanches_Extra_Comets_Have_The_First_Comets_Icy_Flow_Crit_Chance_And_Use_No_Stack_Of_Their_Own()
    {
        var fight = StepFights.Rime(talents: [IcyFlow.TalentId, ColdShower.TalentId, Avalanche.TalentId]);
        var thrown = false;
        fight.ForceProcs(key => key == ColdShower.ProcKey || key == ColdShower.IcyFlowProcKey ? !thrown && (thrown = true) : key == Avalanche.ProcKey ? true : key == Avalanche.SecondProcKey ? false : null);

        fight.Cast<ColdSnap>();
        fight.Cast<ColdSnap>();
        fight.Cast<FreezingTorrent>();
        fight.Wait(5.0);

        var comets = fight.Damage<IceComet>();

        using var check = new Checks(fight);
        check.Equal(2, comets.Count);
        check.Equal(0.2, comets[0].CritChance, what: "the Cold Shower comet's crit chance");
        check.Equal(0.2, comets[1].CritChance, what: "the Avalanche comet's crit chance");
        check.Equal(1, fight.Stacks(IcyFlow.Buff));
    }

    [Theory]
    [InlineData(false, 0.0, 0.3333)]
    [InlineData(false, 0.5, 0.3333)]
    [InlineData(true, 0.0, 0.8)]
    [InlineData(true, 0.25, 0.7)]
    public void Icy_Flow_Gives_A_Cold_Shower_Comet_The_Impact_Delay_Of_A_Cast_Comet_With_Icy_Flow(bool icyFlow, double haste, double delay)
    {
        var fight = StepFights.Rime(haste: haste, talents: [IcyFlow.TalentId, ColdShower.TalentId]);
        var thrown = false;
        fight.ForceProcs(key => key == ColdShower.ProcKey || key == ColdShower.IcyFlowProcKey ? !thrown && (thrown = true) : null);

        if (icyFlow) fight.Cast<ColdSnap>();
        fight.Cast<FreezingTorrent>();
        fight.Wait(3.0);

        AssertSeconds(fight.Damage<FreezingTorrent>()[0].Time.TotalSeconds + delay, fight.Damage<IceComet>().Single().Time.TotalSeconds);
    }

    [Fact]
    public void Frostweavers_Wrath_Gives_A_Stack_For_20_Seconds_When_An_Orb_Is_Gained()
    {
        var fight = StepFights.Rime(talents: [FrostweaversWrath.TalentId]);
        fight.ForceProcs(key => key == FrostweaversWrath.ProcKey ? true : null);

        fight.Cast<ColdSnap>();
        var start = fight.CompletedAt("Cold Snap");

        using var check = new Checks(fight);
        check.Equal(1, fight.Stacks(FrostweaversWrath.Buff));

        fight.WaitUntil(start + 19.9);
        check.Equal(1, fight.Stacks(FrostweaversWrath.Buff));
        fight.WaitUntil(start + 20.1);
        check.Equal(0, fight.Stacks(FrostweaversWrath.Buff));
    }

    [Fact]
    public void Frostweavers_Wrath_Has_A_20_Percent_Chance_When_Orbs_Are_Gained()
    {
        var fight = StepFights.Rime(talents: [FrostweaversWrath.TalentId]);
        var procs = fight.ForceProcs(key => key == FrostweaversWrath.ProcKey ? false : null);

        fight.Cast<ColdSnap>();

        Assert.Equal([0.2], procs.ChancesOf(FrostweaversWrath.ProcKey));
    }

    [Fact]
    public void Frostweavers_Wrath_Stacks_Up_To_2()
    {
        var fight = StepFights.Rime(talents: [FrostweaversWrath.TalentId]);
        fight.ForceProcs(key => key == FrostweaversWrath.ProcKey ? true : null);

        ColdSnapWhenReady(fight);
        ColdSnapWhenReady(fight);
        ColdSnapWhenReady(fight);

        Assert.Equal(2, fight.Stacks(FrostweaversWrath.Buff));
    }

    [Theory]
    [InlineData("Glacial Blast")]
    [InlineData("Ice Comet")]
    public void Frostweavers_Wrath_Makes_The_Next_Spender_A_Certain_Crit(string spender)
    {
        var fight = StepFights.Rime(talents: [FrostweaversWrath.TalentId]);
        fight.ForceProcs(key => key == FrostweaversWrath.ProcKey ? true : null);

        fight.Cast<ColdSnap>();
        fight.RimeOf().WinterOrbs = 2;

        fight.Cast(spender);
        fight.Wait(4.0);

        using var check = new Checks(fight);
        check.Equal(1.0, fight.Damage(spender).First().CritChance);
        check.Equal(0, fight.Stacks(FrostweaversWrath.Buff));
    }

    [Theory]
    [InlineData("Talon Strike", 1)]
    [InlineData("Talon Strike", 2)]
    [InlineData("Rising Talons", 1)]
    [InlineData("Rising Talons", 2)]
    public void Frostweavers_Wrath_Crits_One_Spike_Or_Wave_For_Each_Stack(string spender, int stacks)
    {
        var fight = StepFights.Rime(talents: [IcyTalons.TalentId, FrostweaversWrath.TalentId]);
        fight.ForceProcs(key => key == FrostweaversWrath.ProcKey ? false : null);
        fight.Apply(FrostweaversWrath.Buff, stacks: stacks);
        fight.RimeOf().WinterOrbs = 3;

        fight.Cast(spender);
        fight.Wait(5.0);

        var hits = fight.Damage(spender);

        using var check = new Checks(fight);
        check.Equal(3, hits.Count);
        for (var i = 0; i < hits.Count; i++)
            check.Equal(i < stacks ? 1.0 : 0.0, hits[i].CritChance, what: $"hit {i + 1}'s crit chance");
        check.Equal(0, fight.Stacks(FrostweaversWrath.Buff));
    }

    [Fact]
    public void Frostweavers_Wrath_Keeps_Its_Stack_When_The_Last_Casts_Enemy_Is_Not_Hit()
    {
        var fight = StepFights.Rime(enemies: 2, talents: [FrostweaversWrath.TalentId]);
        fight.ForceProcs(key => key == FrostweaversWrath.ProcKey ? false : null);
        fight.Apply(FrostweaversWrath.Buff);
        fight.RimeOf().WinterOrbs = 2;

        fight.Context.BeginCast(fight.Hero, fight.Ability<IceComet>(), fight.Enemies()[1]);
        fight.Defeat(fight.Enemies()[1]);
        fight.Wait(4.0);

        using var check = new Checks(fight);
        check.Equal(1.0, fight.Damage<IceComet>().Single().CritChance);
        check.Equal(1, fight.Stacks(FrostweaversWrath.Buff));
    }

    [Fact]
    public void Frostweavers_Wrath_Crits_Only_The_First_Comet_Of_An_Avalanche()
    {
        var fight = StepFights.Rime(talents: [Avalanche.TalentId, FrostweaversWrath.TalentId]);
        fight.ForceProcs(key => key == FrostweaversWrath.ProcKey || key == Avalanche.ProcKey ? true : key == Avalanche.SecondProcKey ? false : null);

        fight.Cast<ColdSnap>();
        fight.RimeOf().WinterOrbs = 2;

        fight.Cast<IceComet>();
        fight.Wait(4.0);

        var comets = fight.Damage<IceComet>();

        using var check = new Checks(fight);
        check.Equal(2, comets.Count);
        check.Equal(1.0, comets[0].CritChance, what: "first comet's crit chance");
        check.Equal(0.0, comets[1].CritChance, what: "extra comet's crit chance");
        check.Equal(0, fight.Stacks(FrostweaversWrath.Buff));
    }

    [Fact]
    public void Navirs_Keeper_Makes_The_Next_2_Cold_Snaps_Free_Of_Charges()
    {
        var fight = StepFights.Rime(talents: [NavirsKeeper.TalentId]);

        fight.Cast<FlightOfTheNavir>();

        fight.Cast<ColdSnap>();
        fight.Cast<ColdSnap>();
        fight.Cast<ColdSnap>();
        fight.Cast<ColdSnap>();

        Assert.False(fight.TryCast<ColdSnap>().Succeeded);
    }

    [Fact]
    public void Cold_Shower_Throws_A_Free_Ice_Comet_From_A_Torrent_Tick()
    {
        var fight = StepFights.Rime(talents: [ColdShower.TalentId]);
        fight.ForceProcs(key => key == ColdShower.ProcKey ? true : null);

        fight.Cast<FreezingTorrent>();
        fight.Wait(4.0);

        using var check = new Checks(fight);
        check.Equal(fight.Damage<FreezingTorrent>().Count, fight.Damage<IceComet>().Count);
        check.Equal(0, fight.Spends("Winter Orbs").Count);
    }

    [Fact]
    public void Cold_Shower_Has_A_7_Percent_Chance_Per_Torrent_Tick()
    {
        var fight = StepFights.Rime(talents: [ColdShower.TalentId]);
        var procs = fight.ForceProcs(key => key == ColdShower.ProcKey ? false : null);

        fight.Cast<FreezingTorrent>();

        using var check = new Checks(fight);
        check.Equal(fight.Damage<FreezingTorrent>().Count, procs.ChancesOf(ColdShower.ProcKey).Count);
        check.True(procs.ChancesOf(ColdShower.ProcKey).All(chance => chance == 0.07));
    }

    [Theory]
    [InlineData(false, 2)]
    public void Avalanche_Follows_An_Ice_Comet_With_1_Or_2_Extra_Comets(bool second, int comets)
    {
        var fight = StepFights.Rime(talents: [Avalanche.TalentId]);
        fight.ForceProcs(key => key == Avalanche.ProcKey ? true : key == Avalanche.SecondProcKey ? second : null);
        fight.RimeOf().WinterOrbs = 2;

        fight.Cast<IceComet>();
        fight.Wait(4.0);

        using var check = new Checks(fight);
        check.Equal(comets, fight.Damage<IceComet>().Count);
        check.Equal(0, fight.RimeOf().WinterOrbs);
    }

    [Fact]
    public void Avalanches_Extra_Comets_Land_5_And_11_Server_Frames_After_The_First()
    {
        var fight = StepFights.Rime(talents: [Avalanche.TalentId]);
        fight.ForceProcs(key => key == Avalanche.ProcKey || key == Avalanche.SecondProcKey ? true : null);
        fight.RimeOf().WinterOrbs = 2;

        fight.Cast<IceComet>();
        fight.Wait(4.0);

        var comets = fight.Damage<IceComet>();
        var first = comets[0].Time.TotalSeconds;

        Assert.Equal(3, comets.Count);
        AssertSeconds(first + 0.1667, comets[1].Time.TotalSeconds);
        AssertSeconds(first + 0.3667, comets[2].Time.TotalSeconds);
    }

    [Fact]
    public void Avalanche_Has_An_18_Percent_Chance_Of_1_Extra_Comet_And_9_Percent_Of_2()
    {
        var fight = StepFights.Rime(talents: [Avalanche.TalentId]);
        var procs = fight.ForceProcs(key => key == Avalanche.ProcKey ? true : key == Avalanche.SecondProcKey ? false : null);
        fight.RimeOf().WinterOrbs = 2;

        fight.Cast<IceComet>();
        fight.Wait(4.0);

        var anyExtra = procs.ChancesOf(Avalanche.ProcKey).Single();
        var twoRatherThanOne = procs.ChancesOf(Avalanche.SecondProcKey).Single();

        using var check = new Checks(fight);
        check.Equal(0.18, anyExtra * (1 - twoRatherThanOne), what: "the chance of 1 extra comet");
        check.Equal(0.09, anyExtra * twoRatherThanOne, what: "the chance of 2 extra comets");
    }

    [Fact]
    public void Avalanche_Extra_Comets_Do_Not_Trigger_Avalanche()
    {
        var fight = StepFights.Rime(talents: [Avalanche.TalentId]);
        fight.ForceProcs(key => key == Avalanche.ProcKey || key == Avalanche.SecondProcKey ? true : null);
        fight.RimeOf().WinterOrbs = 2;

        fight.Cast<IceComet>();
        fight.Wait(4.0);

        Assert.Equal(3, fight.Damage<IceComet>().Count);
    }

    [Theory]
    [InlineData(0, true, 0, 0.0, 0.0, 0.3333)]
    [InlineData(1, true, 0, 0.2, 0.0, 0.3333)]
    [InlineData(2, true, 0, 0.2, 0.2, 0.8)]
    [InlineData(2, false, 1, 0.2, 0.0, 0.0)]
    public void Avalanche_Rolls_At_A_Rising_Talons_Cast_And_Its_Comets_Use_An_Icy_Flow_Stack_Of_Their_Own(
        int stacks, bool procs, int stacksLeft, double waveCrit, double cometCrit, double delay)
    {
        var fight = StepFights.Rime(talents: [IcyTalons.TalentId, Avalanche.TalentId, IcyFlow.TalentId]);
        fight.ForceProcs(key => key == Avalanche.RisingTalonsProcKey || key == Avalanche.RisingTalonsSecondProcKey ? procs : null);
        if (stacks > 0) fight.Apply(IcyFlow.Buff, stacks: stacks);
        fight.RimeOf().WinterOrbs = 1;

        fight.Cast<RisingTalons>();
        var cast = fight.CompletedAt("Rising Talons");
        fight.Wait(5.0);

        var comets = fight.Damage<IceComet>();

        using var check = new Checks(fight);
        check.Equal(stacksLeft, fight.Stacks(IcyFlow.Buff));
        check.Equal(waveCrit, fight.Damage<RisingTalons>().Single().CritChance, what: "the wave's crit chance");
        check.Equal(procs ? 2 : 0, comets.Count);
        for (var i = 0; i < comets.Count; i++)
        {
            check.Equal(cometCrit, comets[i].CritChance, what: $"comet {i + 1}'s crit chance");
            check.Seconds(cast + delay + i * 0.1667, comets[i].Time.TotalSeconds);
        }
    }

    [Fact]
    public void Avalanche_Is_Triggered_By_Cold_Shower_Comets()
    {
        var fight = StepFights.Rime(talents: [ColdShower.TalentId, Avalanche.TalentId]);
        fight.ForceProcs(key => key == ColdShower.ProcKey || key == Avalanche.ProcKey ? true : key == Avalanche.SecondProcKey ? false : null);

        fight.Cast<FreezingTorrent>();
        fight.Wait(5.0);

        Assert.Equal(2 * fight.Damage<FreezingTorrent>().Count, fight.Damage<IceComet>().Count);
    }

    [Fact]
    public void Coalescing_Frost_Erupts_3_Seconds_After_The_Last_Stack()
    {
        var fight = StepFights.Rime(talents: [CoalescingFrost.TalentId]);

        fight.Cast<FreezingTorrent>();
        fight.Wait(6.0);

        AssertSeconds(fight.Damage<FreezingTorrent>().Last().Time.TotalSeconds + 3.0, fight.Damage("Coalescing Frost").Single().Time.TotalSeconds);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void Coalescing_Frost_Erupts_At_Once_On_Its_Enemys_Death_And_Strikes_The_Dying_Enemy_Too(int enemies)
    {
        var fight = StepFights.Rime(enemies: enemies, talents: [CoalescingFrost.TalentId]).WithoutDamageSpread();

        fight.Cast<FreezingTorrent>();
        var stacked = fight.Damage<FreezingTorrent>()[0].Target;
        var death = fight.Now;

        fight.Defeat(fight.Enemy);
        fight.Wait(6.0);
        var eruption = fight.Damage("Coalescing Frost");

        using var check = new Checks(fight);
        check.Equal(enemies, eruption.Count, what: "enemies hit");
        check.Equal(1, eruption.Count(hit => hit.Target == stacked), what: "hits on the dying enemy");
        check.True(eruption.All(hit => hit.Time == death), "the eruption comes at the death");
        for (var i = 1; i < eruption.Count; i++)
            check.Ratio(1.0, eruption[i].Value / eruption[0].Value, what: $"hit {i + 1}");
    }

    [Fact]
    public void Coalescing_Frost_Has_A_50_Percent_Chance_Of_2_Stacks_On_A_Critical_Hit()
    {
        var fight = StepFights.Rime(talents: [CoalescingFrost.TalentId], crit: 1.0);
        var procs = fight.ForceProcs(key => key == CoalescingFrost.DoubleStackProc ? false : null);

        fight.Cast<FreezingTorrent>();

        using var check = new Checks(fight);
        check.Equal(fight.Damage<FreezingTorrent>().Count, procs.ChancesOf(CoalescingFrost.DoubleStackProc).Count);
        check.True(procs.ChancesOf(CoalescingFrost.DoubleStackProc).All(chance => chance == 0.5));
    }

    [Fact]
    public void Coalescing_Frost_Critical_Torrent_Hits_Can_Give_2_Stacks()
    {
        double Eruption(bool doubled)
        {
            var fight = StepFights.Rime(talents: [CoalescingFrost.TalentId], crit: 1.0).WithoutDamageSpread();
            fight.ForceProcs(key => key == CoalescingFrost.DoubleStackProc ? doubled : null);

            fight.Cast<FreezingTorrent>();
            fight.Wait(6.0);
            return fight.Damage("Coalescing Frost").Single().Value;
        }

        AssertRatio(2.0, Eruption(doubled: true) / Eruption(doubled: false));
    }

    [Fact]
    public void Harrowing_Ice_Pulses_Deal_3_Percent_More_For_Each_Earlier_Pulse()
    {
        var fight = StepFights.Rime(talents: [HarrowingIce.TalentId]).WithoutDamageSpread();

        fight.Cast<BurstingIce>();
        fight.Wait(4.0);

        var pulses = fight.Damage<BurstingIce>();

        using var check = new Checks(fight);
        check.Equal(6, pulses.Count);
        for (var k = 1; k < pulses.Count; k++)
            check.Ratio(1 + 0.03 * k, pulses[k].Value / pulses[0].Value, $"pulse {k + 1}");
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 0)]
    public void Cascading_Blitz_Sends_A_Swallow_For_Each_Anima_During_Ice_Blitz(bool blitz, int swallows)
    {
        var fight = StepFights.Rime(talents: [CascadingBlitz.TalentId]);

        if (blitz) fight.Cast<IceBlitz>();

        fight.Cast<FrostBolt>();
        fight.Wait(2.0);

        Assert.Equal(swallows, fight.Damage("Frost Swallows").Count);
    }

    [Theory]
    [InlineData(3)]
    public void Cascading_Blitz_And_Bursting_Swallows_Chain_Until_A_Swallow_Does_Not_Trigger(int triggers)
    {
        var fight = StepFights.Rime(talents: [CascadingBlitz.TalentId, BurstingSwallows.TalentId]);
        var rolls = 0;
        fight.ForceProcs(key => key == BurstingSwallows.ProcKey ? rolls++ < triggers : null);

        fight.Cast<IceBlitz>();

        fight.Cast<ColdSnap>();
        fight.Wait(3.0);

        using var check = new Checks(fight);
        check.Equal(triggers, fight.Damage<BurstingIce>().Count);
        check.Equal(triggers, fight.Gains("Anima").Count);
        check.Equal(3 + triggers, fight.Damage("Frost Swallows").Count);
    }
}
