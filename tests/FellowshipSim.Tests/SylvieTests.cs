using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Customization.Sigils;
using FellowshipSim.Core.Customization.WeaponAbilities;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Sylvie;
using FellowshipSim.Core.Heroes.Sylvie.Abilities;
using FellowshipSim.Core.Heroes.Sylvie.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class SylvieTests
{
    private const double Int = 300;

    private readonly record struct SylvieFight(SimulationContext Ctx, Sylvie Hero, ScriptedHeals Script);

    private static SylvieFight Fight(params int[] talents) => Fight(talents, []);

    private static SylvieFight Fight(int[] talents, int[] legendaries,
        Action<CharacterBuild>? gear = null)
    {
        var build = new CharacterBuild
        {
            Hero = "Sylvie", PrimaryStat = 200, Stamina = 500, Talents = talents.ToList(), LegendaryItemIds = legendaries.ToList(),
        };
        gear?.Invoke(build);
        var hero = (Sylvie)HeroImporter.Import(build);
        var ctx = new SimulationContext(hero) { Deaths = true };
        ctx.MakeParty([
            new PartyMemberSpec("Tanky", Role.Tank, "Helena", 600, 700),
            new PartyMemberSpec("Leafy", Role.Dps, "Rime", 500, 300),
            new PartyMemberSpec("Sparky", Role.Dps, "Ardeos", 500, 300)]);
        var script = new ScriptedHeals(new ScriptedDelays(ctx.Outcomes)) { Outcome = new HealOutcome(false, 1.0) };
        ctx.Outcomes = script;
        ctx.AddEnemy(1, 1, "Enemy");
        hero.CurrentTarget = ctx.ActiveEnemies[0];
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        foreach (var member in ctx.Party) member.Health.Lose(member.Health.Max * 0.9, ctx);
        return new SylvieFight(ctx, hero, script);
    }

    private static void RunTo(SimulationContext ctx, double seconds)
    {
        ctx.Schedule(SimTime.FromSeconds(seconds) - ctx.CurrentTime, _ => { }, "Test");
        ctx.RunUntil(SimTime.FromSeconds(seconds));
    }

    private static List<RecordedHeal> Heals(Sylvie hero)
    {
        var heals = new List<RecordedHeal>();
        hero.OnHealingDone += (done, ability, member, ctx) => heals.Add(new RecordedHeal(((ScriptedHeals)ctx.Outcomes).Requests[^1].AbilityId, done.Raw, member, ctx.CurrentTime.TotalSeconds));
        return heals;
    }

    [Fact]
    public void Sylvie_Has_Her_Record_And_Mana()
    {
        var (ctx, hero, _) = Fight();
        Assert.Equal(Int, hero.PrimaryAttribute(SimTime.Zero));
        Assert.Equal(1440, Sylvie.Mana.Max);
        Assert.Equal(7.2, hero.ManaRegeneration.PerSecond(ctx), 9);
        Assert.True(hero.Auras.HasAura(FluttercallProtect.Embrace, SimTime.Zero));
        Assert.Equal(31.2, hero.FluttercallHeal.ManaCostNow(SimTime.Zero), 9);
        Assert.Equal(48.8, hero.RestoreLife.ManaCostNow(SimTime.Zero), 9);
        Assert.Equal(63.2, hero.LifePetal.ManaCostNow(SimTime.Zero), 9);
        Assert.Equal(4, hero.PinkFlutterflies);
        Assert.Equal(18, Sylvie.TalentTree.Length);
    }

    [Fact]
    public void Fluttercall_Heal_Ticks_Every_3_Seconds_Until_Called_Away()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        var tank = ctx.Party[1];
        hero.FluttercallHeal.Assign(ctx, tank);
        RunTo(ctx, 30.1);
        var ticks = heals.Where(h => h.Id == 1001445).ToList();
        Assert.Equal(10, ticks.Count);
        Assert.All(ticks, t => Assert.Equal(816.75, t.Raw, 6));
        Assert.Equal(3.0, ticks[0].Time, 3);
    }

    [Fact]
    public void Flutterswift_Ticks_Twice_As_Fast_For_12_Seconds_And_Synchronized_Fluttering_Sends_Four()
    {
        var (ctx, hero, _) = Fight(Flutterswift.TalentId, SynchronizedFluttering.TalentId);
        var heals = Heals(hero);
        Assert.Equal(62.4, hero.FluttercallHeal.ManaCostNow(SimTime.Zero), 9);
        hero.FluttercallHeal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(4, hero.FluttercallHeal.AssignedCount);
        RunTo(ctx, 18.1);
        var times = string.Join(" ", heals.Where(h => h.Member == ctx.Party[1] && h.Id == 1001445).Select(h => h.Time.ToString("F2")));
        Assert.All(ctx.Party, m => Assert.True(10 == heals.Count(h => h.Member == m && h.Id == 1001445), times));
    }

    [Fact]
    public void Restore_Life_Heals_After_2_Seconds_And_Over_15_Seconds()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 20);
        var direct = Assert.Single(heals, h => h.Id == 1061);
        Assert.Equal(1600.2, direct.Raw, 6);
        Assert.Equal(2.0, direct.Time, 3);
        var hot = heals.Where(h => h.Id == 1001448).ToList();
        Assert.Equal(10, hot.Count);
        Assert.Equal(409.5, hot[0].Raw, 6);
    }

    [Fact]
    public void Restore_Life_Beckons_Two_Pink_Flutterflies_Idle_Ones_First()
    {
        var (ctx, hero, _) = Fight();
        hero.FluttercallHeal.Assign(ctx, ctx.Party[1]);
        hero.FluttercallHeal.Assign(ctx, ctx.Party[2]);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(2, hero.FluttercallHeal.AssignedCount);
        RunTo(ctx, 2.1);
        hero.FluttercallHeal.Assign(ctx, ctx.Party[0]);
        hero.FluttercallHeal.Assign(ctx, ctx.Party[3]);
        Assert.Equal(4, hero.FluttercallHeal.AssignedCount);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(2, hero.FluttercallHeal.AssignedCount);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(0, hero.FluttercallHeal.AssignedCount);
        Assert.All(ctx.Party, m => Assert.False(m.Actor.Auras.HasAura(FluttercallHeal.Assigned, ctx.CurrentTime)));
    }

    [Fact]
    public void Fluttercall_Heal_On_Its_Own_Target_Takes_The_Flutterfly_Of_The_Highest_Health_Share()
    {
        var (ctx, hero, _) = Fight();
        var party = ctx.Party;
        foreach (var member in party) hero.FluttercallHeal.Assign(ctx, member);
        party[1].Health.Set(party[1].Health.Max, ctx);
        party[3].Health.Set(party[3].Health.Max * 0.8, ctx);
        hero.FluttercallHeal.Assign(ctx, party[1]);
        Assert.Equal([true, true, true, false], party.Select(hero.FluttercallHeal.HasFlutterfly));
        hero.FluttercallHeal.Assign(ctx, party[1]);
        Assert.Equal([true, true, true, false], party.Select(hero.FluttercallHeal.HasFlutterfly));
        hero.FluttercallHeal.Assign(ctx, party[3]);
        Assert.Equal(4, hero.FluttercallHeal.AssignedCount);
    }

    [Fact]
    public void Fluttercalls_Need_1_And_2_Flutterflies_That_Restore_Life_Has_Not_Beckoned()
    {
        var (ctx, hero, _) = Fight();
        double[] shares = [0.2, 0.3, 0.8, 0.9];
        for (var i = 0; i < shares.Length; i++) ctx.Party[i].Health.Set(ctx.Party[i].Health.Max * shares[i], ctx);
        var heal = hero.FluttercallHeal;
        foreach (var member in ctx.Party) heal.Assign(ctx, member);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(2, heal.Available(ctx.CurrentTime));
        foreach (var member in ctx.Party) heal.Assign(ctx, member);
        Assert.Equal(2, heal.AssignedCount);
        Assert.True(hero.RestoreLife.CanCast(ctx));
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(0, heal.AssignedCount);
        Assert.False(heal.CanCast(ctx));
        Assert.False(hero.RestoreLife.CanCast(ctx, out var refusal));
        Assert.Contains("needs 2 available Pink Flutterflies (have 0)", refusal.Reason);
        heal.Assign(ctx, ctx.Party[1]);
        Assert.Equal(0, heal.AssignedCount);
        RunTo(ctx, 2.1);
        Assert.True(heal.CanCast(ctx));
        Assert.True(hero.RestoreLife.CanCast(ctx));
    }

    [Fact]
    public void Synchronized_Fluttering_Sends_None_When_Fewer_Than_4_Flutterflies_Are_Available()
    {
        var (ctx, hero, _) = Fight(SynchronizedFluttering.TalentId);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.FluttercallHeal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(0, hero.FluttercallHeal.AssignedCount);
        RunTo(ctx, 2.1);
        hero.FluttercallHeal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(4, hero.FluttercallHeal.AssignedCount);
    }

    [Fact]
    public void A_Members_Death_Ends_Its_Fluttercalls_And_Frees_Their_Flutterflies()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        var member = ctx.Party[2];
        hero.FluttercallHeal.Assign(ctx, member);
        ctx.BeginCast(hero, hero.RestoreLife, ctx.ActiveEnemies[0], force: true, member: member);
        Assert.Equal(2, hero.FluttercallHeal.Available(ctx.CurrentTime));
        ctx.Kill(member);
        Assert.Equal(0, hero.FluttercallHeal.AssignedCount);
        Assert.Equal(4, hero.FluttercallHeal.Available(ctx.CurrentTime));
        ctx.Revive(member, 0.5);
        RunTo(ctx, 10);
        Assert.Empty(heals);

        ctx.BeginCast(hero, hero.RestoreLife, ctx.ActiveEnemies[0], force: true, member: member);
        RunTo(ctx, 12.1);
        Assert.True(hero.RestoreLife.HasHot(member));
        ctx.Kill(member);
        ctx.Revive(member, 0.5);
        heals.Clear();
        RunTo(ctx, 30);
        Assert.Empty(heals);
    }

    [Fact]
    public void A_Second_Restore_Life_Keeps_The_1_5_Second_Period_Of_The_First()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 4);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 25);
        var ticks = heals.Where(h => h.Id == 1001448).Select(h => Math.Round(h.Time, 1)).ToList();
        Assert.Equal([3.5, 5.0, 6.5, 8.0], ticks.Take(4));
        Assert.Equal(20.0, ticks.Last(time => Math.Abs((time - 2.0) % 1.5) < 0.01));
        Assert.Equal(21.0, ticks[^1], 1);
    }

    [Fact]
    public void Trailing_Restoration_And_Verdant_Restoration_Change_Restore_Life()
    {
        var (ctx, hero, _) = Fight(TrailingRestoration.TalentId, VerdantRestoration.TalentId);
        Assert.Equal(24, hero.RestoreLife.HotSeconds);
        Assert.Equal(0.5, hero.RestoreLife.DirectCritChance);
        var heals = Heals(hero);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 30);
        Assert.Equal(16, heals.Count(h => h.Id == 1001448));
    }

    [Fact]
    public void Life_Petal_Wanes_Linearly_To_0_32_And_Leaves_Two_Boomshrooms()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        hero.LifePetal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 17);
        var ticks = heals.Where(h => h.Id == 1072).ToList();
        Assert.Equal(7, ticks.Count);
        Assert.Equal(5.899 * 300 * (1 - 0.68 * 2 / 14.0), ticks[0].Raw, 6);
        Assert.Equal(5.899 * 300 * 0.32, ticks[^1].Raw, 6);
        Assert.Equal(0.9932, hero.LifePetal.Wane(0), 9);
        Assert.Equal(2, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
        Assert.All(ticks, t => Assert.True(t.Member.IsHero || t.Member.Health.Share > 0));
    }

    [Fact]
    public void Life_Petal_Keeps_The_Heal_Period_Of_2_Seconds_Over_The_Haste_At_Its_Spawn()
    {
        static List<double> Times(double hastedFrom)
        {
            var (ctx, hero, _) = Fight();
            var heals = Heals(hero);
            RunTo(ctx, 1.0);
            if (hastedFrom <= 1.0) hero.ActivateSpiritOfHeroism(ctx);
            hero.LifePetal.Execute(ctx, ctx.ActiveEnemies[0]);
            if (hastedFrom > 1.0)
            {
                RunTo(ctx, hastedFrom);
                hero.ActivateSpiritOfHeroism(ctx);
            }
            RunTo(ctx, 17);
            return heals.Where(h => h.Id == 1072).Select(h => Math.Round(h.Time - 1.0, 2)).ToList();
        }
        Assert.Equal([2, 4, 6, 8, 10, 12, 14], Times(4.0));
        var hasted = Times(1.0);
        Assert.Equal(Math.Round(2 / 1.3, 2), hasted[0]);
        Assert.Equal(9, hasted.Count);
    }

    [Fact]
    public void Life_Petal_1072_Heals_At_Random_Among_Tied_Living_Members_And_Dryads_Havens_Petal_The_First()
    {
        static int[] Healed(bool randomAmongTied)
        {
            var (ctx, hero, _) = Fight();
            ctx.Party[1].Health.Lose(ctx.Party[1].Health.Max, ctx);
            foreach (var member in ctx.Party.Where(m => !m.Health.IsDead)) member.Health.Set(member.Health.Max, ctx);
            var heals = Heals(hero);
            for (var i = 0; i < 40; i++) hero.LifePetal.Sprout(ctx, randomAmongTied);
            RunTo(ctx, 17);
            return ctx.Party.Select(m => heals.Count(h => h.Member == m)).ToArray();
        }
        var random = Healed(true);
        Assert.Equal(280, random.Sum());
        Assert.Equal(0, random[1]);
        Assert.All(new[] { random[0], random[2], random[3] }, healed => Assert.InRange(healed, 60, 130));
        Assert.Equal([280, 0, 0, 0], Healed(false));
    }

    [Fact]
    public void Heart_Bloom_Pulses_Its_Store_Of_Flutterfly_Healing()
    {
        var (ctx, hero, _) = Fight(FlowerPower.TalentId);
        var heals = Heals(hero);
        Assert.Equal(0.08, hero.HeartBloom.StoreScalar);
        hero.HeartBloom.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.FluttercallHeal.Assign(ctx, ctx.Party[1]);
        RunTo(ctx, 16.1);
        var pulses = heals.Where(h => h.Id == 1075).ToList();
        Assert.NotEmpty(pulses);
        Assert.All(pulses.Where(p => Math.Abs(p.Time - 4) < 0.01), p => Assert.Equal(65.34, p.Raw, 6));
        Assert.Equal(4, hero.Garden.MatureBoomshrooms(SimTime.FromSeconds(17.6)));
    }

    [Fact]
    public void Heart_Bloom_Pulses_From_1_Health_And_In_Bloom_Raises_The_First_4_Pulses_That_Heal()
    {
        var (ctx, hero, _) = Fight(InBloom.TalentId);
        var heals = Heals(hero);
        hero.HeartBloom.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 5.5);
        hero.RaiseFlutterflyHealed(ctx, ctx.Party[1], new HealingDone(0.99 / 0.12, 0, false, true));
        RunTo(ctx, 6.5);
        Assert.Empty(heals);
        hero.RaiseFlutterflyHealed(ctx, ctx.Party[1], new HealingDone(99.01 / 0.12, 0, false, true));
        RunTo(ctx, 16.5);
        var pulses = heals.Where(h => h.Id == 1075).GroupBy(h => Math.Round(h.Time)).Select(p => Math.Round(p.First().Raw, 6)).ToList();
        Assert.Equal([150, 150, 150, 150, 100], pulses);
    }

    [Fact]
    public void Heart_Blooms_Last_Pulse_Is_Its_Store_Times_The_Time_Since_The_Pulse_Before_Over_2_Seconds()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        hero.HeartBloom.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 15);
        hero.RaiseFlutterflyHealed(ctx, ctx.Party[1], new HealingDone(100 / 0.12, 0, false, true));
        RunTo(ctx, 16.5);
        Assert.NotEmpty(heals);
        Assert.All(heals, h => Assert.Equal(800, h.Raw, 6));
        Assert.All(heals, h => Assert.Equal(16.0, h.Time, 3));
    }

    [Fact]
    public void Prickly_Vine_Throws_From_1_305_Seconds_And_Raises_Flutterfly_Healing()
    {
        var (ctx, hero, _) = Fight();
        var damage = 0.0;
        var throws = 0;
        hero.OnDamageDealt += (in DamageContext hit) => { if (hit.AbilityId == 1001440) { damage = hit.Amount; throws++; } };
        hero.PricklyVine.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(1, hero.Garden.Vines(ctx.CurrentTime));
        Assert.Equal(1.5 * 1.03, hero.FlutterflyHealing(ctx.Party[1], ctx.CurrentTime), 9);
        RunTo(ctx, 29.0);
        Assert.Equal(10, throws);
        Assert.Equal(1, hero.Garden.UncommandedVines(ctx.CurrentTime));
        RunTo(ctx, 31.0);
        Assert.Equal(0, hero.Garden.UncommandedVines(ctx.CurrentTime));
        Assert.Equal(1.5 * 1.03, hero.FlutterflyHealing(ctx.Party[1], ctx.CurrentTime), 9);
        Assert.Equal(0, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
        RunTo(ctx, 35);
        Assert.Equal(10, throws);
        Assert.True(damage > 0);
        Assert.Equal(1, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
    }

    [Fact]
    public void Enfeebling_Rootsap_Stops_A_Vines_Throws_And_It_Withers_Once_At_The_End_Of_The_Cast()
    {
        var (ctx, hero, _) = Fight(NurturedHaven.TalentId);
        var throws = 0;
        hero.OnDamageDealt += (in DamageContext hit) => { if (hit.AbilityId == 1001440) throws++; };
        hero.SafeHaven.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.PricklyVine.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 5);
        hero.Abilities.OfType<EnfeeblingRootsap>().Single().Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.True(ctx.ActiveEnemies[0].Auras.HasAura(EnfeeblingRootsap.Debuff, ctx.CurrentTime));
        Assert.Equal(1, hero.Garden.Vines(ctx.CurrentTime));
        Assert.Equal(0, hero.Garden.UncommandedVines(ctx.CurrentTime));
        RunTo(ctx, 14.99);
        Assert.Equal(1, hero.Garden.Vines(ctx.CurrentTime));
        RunTo(ctx, 15.01);
        Assert.Equal(2, throws);
        Assert.Equal(0, hero.Garden.UncommandedVines(ctx.CurrentTime));
        Assert.Equal(120 - 15.01 - 1, hero.GetCooldownRemains(hero.SafeHaven, ctx.CurrentTime), 6);
        RunTo(ctx, 16.99);
        Assert.Equal(1, hero.Garden.Vines(ctx.CurrentTime));
        RunTo(ctx, 17.01);
        Assert.Equal(0, hero.Garden.Vines(ctx.CurrentTime));
        RunTo(ctx, 18.49);
        Assert.Equal(0, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
        RunTo(ctx, 30);
        Assert.Equal(2, throws);
        Assert.Equal(1, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
        Assert.Equal(120 - 30 - 1, hero.GetCooldownRemains(hero.SafeHaven, ctx.CurrentTime), 6);
    }

    [Fact]
    public void A_Vine_Commanded_Late_Lives_Past_27_Seconds_To_The_End_Of_The_Cast()
    {
        var (ctx, hero, _) = Fight();
        hero.PricklyVine.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 20);
        hero.Abilities.OfType<EnfeeblingRootsap>().Single().Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 31.99);
        Assert.Equal(1, hero.Garden.Vines(ctx.CurrentTime));
        Assert.Equal(0, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
        RunTo(ctx, 33.6);
        Assert.Equal(0, hero.Garden.Vines(ctx.CurrentTime));
        Assert.Equal(1, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
    }

    [Fact]
    public void Nettlebolt_Spends_Its_Mana_And_Cuts_Life_Petal()
    {
        var (ctx, hero, _) = Fight(NaturalKnowledge.TalentId);
        var crits = new List<bool>();
        hero.OnDamageDealt += (in DamageContext hit) => { if (hit.AbilityId == 1076) crits.Add(hit.IsCrit); };
        hero.LifePetal.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.LifePetal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(60, hero.GetCooldownRemains(hero.LifePetal, ctx.CurrentTime), 9);
        var mana = hero.ManaHeld;
        hero.Nettlebolt.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(mana - 4 + 14.4, hero.ManaHeld, 6);
        Assert.Equal(60 - (crits[0] ? 3 : 1.5), hero.GetCooldownRemains(hero.LifePetal, ctx.CurrentTime), 9);
        var remains = hero.GetCooldownRemains(hero.LifePetal, ctx.CurrentTime);
        hero.Nettlebolt.CritChanceBonus = 1.0;
        hero.Nettlebolt.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.True(crits[1]);
        Assert.Equal(remains - 3, hero.GetCooldownRemains(hero.LifePetal, ctx.CurrentTime), 9);
    }

    [Fact]
    public void Nettle_To_The_Petal_Gives_Each_Nettlebolt_Hit_A_Life_Petal_Tick()
    {
        var (ctx, hero, _) = Fight(NettleToThePetal.TalentId);
        var heals = Heals(hero);
        hero.LifePetal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 1);
        hero.Nettlebolt.Execute(ctx, ctx.ActiveEnemies[0]);
        var tick = Assert.Single(heals, h => h.Id == 1072);
        Assert.Equal(1.0, tick.Time, 9);
        Assert.Equal(5.899 * 300 * (1 - 0.68 / 14.0), tick.Raw, 6);
    }

    [Fact]
    public void Nurtured_Haven_Takes_1_2_And_3_Seconds_Off_Safe_Haven_As_A_Vine_A_Petal_And_A_Bloom_Wither()
    {
        var (ctx, hero, _) = Fight(NurturedHaven.TalentId);
        hero.SafeHaven.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.LifePetal.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.HeartBloom.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.PricklyVine.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 15);
        Assert.Equal(120 - 15 - 2, hero.GetCooldownRemains(hero.SafeHaven, ctx.CurrentTime), 6);
        RunTo(ctx, 20);
        Assert.Equal(120 - 20 - 2 - 3, hero.GetCooldownRemains(hero.SafeHaven, ctx.CurrentTime), 6);
        RunTo(ctx, 40);
        Assert.Equal(120 - 40 - 2 - 3 - 1, hero.GetCooldownRemains(hero.SafeHaven, ctx.CurrentTime), 6);
    }

    [Fact]
    public void Bloomin_Boomshrooms_Heals_The_Ally_Of_The_Cast_For_2_31_With_5_Boomshrooms_And_Leaves_The_Rest_Ready()
    {
        var (ctx, hero, _) = Fight(BloominBoomshrooms.TalentId);
        var heals = Heals(hero);
        var hits = 0;
        hero.OnDamageDealt += (in DamageContext hit) => { if (hit.AbilityId == 1001474) hits++; };
        hero.Shroomsplosion.Bud(ctx, 7);
        RunTo(ctx, 1.6);
        ctx.BeginCast(hero, hero.Shroomsplosion, ctx.ActiveEnemies[0], force: true, member: ctx.Party[2]);
        Assert.Same(ctx.Party[2], hero.Shroomsplosion.HealedAlly);
        Assert.Equal(2, hero.Auras.GetStacks(Shroomsplosion.Mature, ctx.CurrentTime));
        RunTo(ctx, 2.5);
        Assert.Equal(5, hits);
        var shroomHeals = heals.Where(h => h.Id == 1002241).ToList();
        Assert.Equal([1.6, 1.7, 1.8, 1.9, 2.0], shroomHeals.Select(h => Math.Round(h.Time, 3)));
        Assert.All(shroomHeals, h => Assert.Equal(693, h.Raw, 6));
        Assert.All(shroomHeals, h => Assert.Same(ctx.Party[2], h.Member));
        Assert.Equal(2, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
    }

    [Fact]
    public void Bloomin_Boomshrooms_Heals_Nobody_When_Its_7_Boomshrooms_Go_To_An_Enemy_Or_Expire()
    {
        var (ctx, hero, _) = Fight(BloominBoomshrooms.TalentId);
        var heals = Heals(hero);
        var hits = 0;
        hero.OnDamageDealt += (in DamageContext hit) => { if (hit.AbilityId == 1001474) hits++; };
        hero.Shroomsplosion.Bud(ctx, 7);
        RunTo(ctx, 1.6);
        ctx.BeginCast(hero, hero.Shroomsplosion, ctx.ActiveEnemies[0], force: true);
        Assert.Null(hero.Shroomsplosion.HealedAlly);
        hero.Shroomsplosion.Bud(ctx, 2);
        RunTo(ctx, 70);
        Assert.Equal(7, hits);
        Assert.Equal(0, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
        Assert.Empty(heals);
    }

    [Fact]
    public void Bloomin_Boomshrooms_Deals_Its_Damage_And_Heals_Nobody_When_The_Ally_Has_Died()
    {
        var (ctx, hero, _) = Fight(BloominBoomshrooms.TalentId);
        var heals = Heals(hero);
        var hits = 0;
        hero.OnDamageDealt += (in DamageContext hit) => { if (hit.AbilityId == 1001474) hits++; };
        hero.Shroomsplosion.Bud(ctx, 3);
        RunTo(ctx, 1.6);
        var member = ctx.Party[2];
        ctx.BeginCast(hero, hero.Shroomsplosion, ctx.ActiveEnemies[0], force: true, member: member);
        member.Health.Lose(member.Health.Max, ctx);
        Assert.True(member.Health.IsDead);
        RunTo(ctx, 2.5);
        Assert.Equal(3, hits);
        Assert.Single(heals);
    }

    [Fact]
    public void Shroomsplosion_Takes_No_Ally_Without_Bloomin_Boomshrooms()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        hero.Shroomsplosion.Bud(ctx, 7);
        RunTo(ctx, 1.6);
        ctx.BeginCast(hero, hero.Shroomsplosion, ctx.ActiveEnemies[0], force: true, member: ctx.Party[2]);
        Assert.Null(hero.Shroomsplosion.HealedAlly);
        Assert.Equal(0, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
        RunTo(ctx, 2.5);
        Assert.Empty(heals);
    }

    [Fact]
    public void Shroomsplosion_Sends_Every_Mature_Boomshroom()
    {
        var (ctx, hero, _) = Fight();
        hero.Shroomsplosion.Bud(ctx, 3);
        Assert.False(hero.Shroomsplosion.CanCast(ctx));
        RunTo(ctx, 1.6);
        Assert.Equal(3, hero.Auras.GetStacks(Shroomsplosion.Mature, ctx.CurrentTime));
        var hits = 0;
        hero.OnDamageDealt += (in DamageContext hit) => { if (hit.AbilityId == 1001474) hits++; };
        hero.Shroomsplosion.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 2);
        Assert.Equal(3, hits);
        Assert.Equal(0, hero.Garden.MatureBoomshrooms(ctx.CurrentTime));
    }

    [Fact]
    public void Safe_Haven_Gives_40_Percent_Healing_Taken_And_Natural_Protector_Shields()
    {
        var (ctx, hero, _) = Fight(NaturalProtector.TalentId);
        hero.SafeHaven.Execute(ctx, ctx.ActiveEnemies[0]);
        var covered = ctx.Party.Where(m => m.Actor.Auras.HasAura(SafeHaven.Buff, ctx.CurrentTime)).ToList();
        Assert.InRange(covered.Count, 2, 3);
        Assert.All(ctx.Party, m => Assert.Equal(covered.Contains(m) ? 1.4 : 1.0, ctx.MemberStat(m, StatType.IncomingHealMultiplier), 9));
        Assert.All(ctx.Party, m => Assert.Equal(covered.Contains(m) ? 1 : 0, m.Absorbs.Count(a => a.EffectId == NaturalProtector.AbsorbEffectId)));
        var shields = covered.SelectMany(m => m.Absorbs).ToList();
        Assert.All(shields, a => Assert.Equal(5265, a.Amount, 6));
        hero.IronleafWard.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(0.8, ctx.MemberStat(ctx.HeroMember, StatType.IncomingDamageMultiplier), 9);
    }

    [Fact]
    public void A_Second_Natural_Protector_Loses_Its_0_5_Consumption_By_The_Absorption_Hook_At_0x145071042()
    {
        var (ctx, hero, _) = Fight(NaturalProtector.TalentId);
        ctx.Outcomes = new ScriptedIncomingHits(ctx.Outcomes);
        var enemy = ctx.ActiveEnemies[0];
        var tank = ctx.Party[1];
        tank.Health.Restore(tank.Health.Max, ctx);
        ctx.BeginCast(hero, hero.IronleafWard, enemy, force: true, member: tank);
        var shield = Assert.Single(tank.Absorbs);
        Assert.Equal(1000.0, tank.TakeMitigatedDamage(1000, ctx), 6);
        Assert.Equal(17.55 * Int - 500, shield.Amount, 6);
        RunTo(ctx, 5);
        ctx.BeginCast(hero, hero.IronleafWard, enemy, force: true, member: tank);
        Assert.Equal(1000.0, tank.TakeMitigatedDamage(1000, ctx), 6);
        Assert.Equal(17.55 * Int - 1500, shield.Amount, 6);
    }

    [Fact]
    public void A_Second_Natural_Protector_Keeps_The_Pool_And_Has_18_New_Seconds_By_GE_Mosse_Talent_TargetAbsorb_2240()
    {
        var (ctx, hero, _) = Fight(NaturalProtector.TalentId);
        var enemy = ctx.ActiveEnemies[0];
        var tank = ctx.Party[1];
        tank.Health.Restore(tank.Health.Max, ctx);
        ctx.BeginCast(hero, hero.IronleafWard, enemy, force: true, member: tank);
        var shield = Assert.Single(tank.Absorbs);
        Assert.Equal(17.55 * Int, shield.Amount, 6);
        tank.TakeMitigatedDamage(1000, ctx);
        var left = shield.Amount;
        Assert.InRange(left, 1, 17.55 * Int - 1);
        RunTo(ctx, 5);
        ctx.BeginCast(hero, hero.IronleafWard, enemy, force: true, member: tank);
        Assert.Same(shield, Assert.Single(tank.Absorbs));
        Assert.Equal(left, shield.Amount, 6);
        Assert.Equal(18.0, (shield.EndTime - ctx.CurrentTime).TotalSeconds, 6);
        tank.TakeMitigatedDamage(1_000_000, ctx);
        Assert.Empty(tank.Absorbs);
        ctx.Revive(tank, 1.0);
        ctx.BeginCast(hero, hero.IronleafWard, enemy, force: true, member: tank);
        Assert.Equal(17.55 * Int, Assert.Single(tank.Absorbs).Amount, 6);
    }

    [Fact]
    public void Jubilee_Evens_The_Partys_Health_Share()
    {
        var (ctx, hero, _) = Fight();
        ctx.Party[1].Health.Restore(ctx.Party[1].Health.Max, ctx);
        var current = ctx.Party.Sum(m => m.Health.Current);
        var max = ctx.Party.Sum(m => m.Health.Max);
        hero.GetAbility<FluttercallJubilee>()!.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.All(ctx.Party, m => Assert.Equal(current / max, m.Health.Share, 9));
    }

    [Fact]
    public void Jubilee_Evens_The_First_4_Living_Members_At_Its_Start_And_Every_1_5_Seconds_Without_Haste()
    {
        var hero = (Sylvie)HeroImporter.Import(new CharacterBuild { Hero = "Sylvie", PrimaryStat = 200, Stamina = 500 });
        var ctx = new SimulationContext(hero) { Deaths = true };
        ctx.MakeParty([
            new PartyMemberSpec("Tanky", Role.Tank, "Helena", 600, 700),
            new PartyMemberSpec("Fallen", Role.Dps, "Rime", 500, 300),
            new PartyMemberSpec("Leafy", Role.Dps, "Rime", 500, 300),
            new PartyMemberSpec("Sparky", Role.Dps, "Ardeos", 500, 300),
            new PartyMemberSpec("Fifth", Role.Dps, "Ardeos", 500, 300)]);
        ctx.AddEnemy(1, 1, "Enemy");
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        var fallen = ctx.Party[2];
        var fifth = ctx.Party[5];
        fallen.Health.Lose(fallen.Health.Max, ctx);
        var buffed = ctx.Party.Where(m => m != fallen && m != fifth).ToList();
        foreach (var member in buffed) member.Health.Set(member.Health.Max * 0.5, ctx);
        fifth.Health.Set(fifth.Health.Max * 0.25, ctx);
        hero.GetAbility<FluttercallJubilee>()!.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.True(hero.GetHaste(ctx.CurrentTime) > 0);
        Assert.False(fifth.Actor.Auras.HasAura(FluttercallJubilee.Buff, ctx.CurrentTime));
        Assert.All(buffed, m => Assert.Equal(0.5, m.Health.Share, 9));
        buffed[1].Health.Set(buffed[1].Health.Max, ctx);
        RunTo(ctx, 1.49);
        Assert.Equal(1.0, buffed[1].Health.Share, 9);
        var share = buffed.Sum(m => m.Health.Current) / buffed.Sum(m => m.Health.Max);
        RunTo(ctx, 1.51);
        Assert.All(buffed, m => Assert.Equal(share, m.Health.Share, 9));
        Assert.Equal(0.25, fifth.Health.Share, 9);
        Assert.True(fallen.Health.IsDead);
        RunTo(ctx, 11);
        buffed[1].Health.Set(buffed[1].Health.Max, ctx);
        RunTo(ctx, 13);
        Assert.Equal(1.0, buffed[1].Health.Share, 9);
    }

    [Fact]
    public void Jubilee_Sets_A_Health_Share_Of_At_Least_0_0001()
    {
        var (ctx, hero, _) = Fight();
        foreach (var member in ctx.Party) member.Health.Set(1.0, ctx);
        hero.GetAbility<FluttercallJubilee>()!.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.All(ctx.Party, m => Assert.Equal(Math.Max(1.0, 0.0001 * m.Health.Max), m.Health.Current, 9));
    }

    [Fact]
    public void Symbiosis_Shimmering_Wings_And_Every_Other_Flutter_Take_Effect()
    {
        var (ctx, hero, _) = Fight(Symbiosis.TalentId, ShimmeringWings.TalentId, EveryOtherFlutter.TalentId);
        hero.FluttercallHeal.Assign(ctx, ctx.Party[1]);
        hero.FluttercallHeal.Assign(ctx, ctx.Party[2]);
        Assert.Equal(1.24, hero.PricklyVine.ThrowMultipliers.Aggregate(1.0, (f, m) => f * m(ctx)), 9);
        hero.RestoreLife.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(1.24, hero.PricklyVine.ThrowMultipliers.Aggregate(1.0, (f, m) => f * m(ctx)), 9);
        RunTo(ctx, 10);
        Assert.Equal(1.24, hero.PricklyVine.ThrowMultipliers.Aggregate(1.0, (f, m) => f * m(ctx)), 9);
        Assert.Equal(1.0, hero.FluttercallHeal.HealMultipliers[0](ctx.Party[1], ctx.CurrentTime));
        hero.Auras.Apply(EveryOtherFlutter.Buff, ctx.CurrentTime);
        Assert.Equal(36.6, hero.RestoreLife.ManaCostNow(ctx.CurrentTime), 9);
    }

    [Fact]
    public void In_Bloom_Saving_Grace_Sprouting_Nettles_Bluey_And_Rowdy_Rootsap_Bind()
    {
        var (ctx, hero, _) = Fight(InBloom.TalentId, SavingGrace.TalentId, SproutingNettles.TalentId, BlueysGambit.TalentId,
            RowdyRootsap.TalentId);
        Assert.Equal(1.5, hero.HeartBloom.PulseFactor(3));
        Assert.Equal(1.0, hero.HeartBloom.PulseFactor(4));
        Assert.Equal(0.2, hero.Nettlebolt.CritChanceBonus, 9);
        ctx.Party[1].Actor.Auras.Apply(SavingGrace.Buff, ctx.CurrentTime);
        Assert.Equal(2.0, hero.FluttercallHeal.HealMultipliers[0](ctx.Party[1], ctx.CurrentTime), 9);
        Assert.Equal(0.5, SavingGrace.Constants.HealthPercentToTrigger, 9);
        Assert.Equal(0.95, BlueysGambit.OnSylvie.Modifiers[0].Value, 9);
    }

    [Fact]
    public void Rowdy_Rootsap_Halves_Each_Enemys_Attack_Speed_While_Enfeebling_Rootsap_Is_On_Its_Target()
    {
        var (ctx, hero, _) = Fight(RowdyRootsap.TalentId);
        var target = ctx.ActiveEnemies[0];
        var boss = ctx.AddEnemy(2, 1, "Boss");
        boss.CrowdControlImmune = true;
        var rootsap = hero.GetAbility<EnfeeblingRootsap>()!;
        rootsap.Execute(ctx, target);
        Assert.All(ctx.ActiveEnemies, e => Assert.Equal(0.5, e.AttackSpeed(ctx.CurrentTime), 9));
        RunTo(ctx, 9.9);
        Assert.Equal(0.5, boss.AttackSpeed(ctx.CurrentTime), 9);
        RunTo(ctx, 10.1);
        Assert.All(ctx.ActiveEnemies, e => Assert.Equal(1.0, e.AttackSpeed(ctx.CurrentTime), 9));
        rootsap.Execute(ctx, target);
        ctx.RemoveEnemy(target, defeated: true);
        Assert.Equal(1.0, boss.AttackSpeed(ctx.CurrentTime), 9);
        Assert.Equal(1_002_309, RowdyRootsap.Debuff.LogId);
    }

    [Fact]
    public void Unyielding_Bloom_Turns_Half_The_Pulses_Overheal_Into_An_Absorb()
    {
        var (ctx, hero, _) = Fight([FlowerPower.TalentId], [UnyieldingBloom.ChestItemId]);
        foreach (var member in ctx.Party) member.Health.Restore(member.Health.Max, ctx);
        hero.HeartBloom.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.FluttercallHeal.Assign(ctx, ctx.Party[1]);
        var heals = Heals(hero);
        var overheal = new Dictionary<PartyMember, double>();
        hero.HeartBloom.PulseHealed += (_, member, done) => overheal[member] = done.Overheal;
        RunTo(ctx, 4.01);
        Assert.NotEmpty(overheal);
        var tick = Assert.Single(heals, h => h.Id == 1001445).Raw;
        var expertise = 1.0 + hero.Expertise(ctx.CurrentTime);
        foreach (var (member, over) in overheal)
        {
            var absorb = Assert.Single(member.Absorbs, a => a.EffectId == UnyieldingBloom.AbsorbEffectId);
            Assert.Equal(0.5 * over * expertise * ctx.MemberStat(member, StatType.IncomingAbsorptionMultiplier), absorb.Amount, 6);
            Assert.Equal(0.08 * tick * ctx.MemberStat(member, StatType.IncomingHealMultiplier), over, 6);
        }
    }

    [Fact]
    public void Unrelenting_Thicket_And_Dryads_Haven_Take_Effect()
    {
        var (ctx, hero, _) = Fight([], [UnrelentingThicket.HeadItemId, DryadsHaven.LegsItemId]);
        Assert.Equal(2, hero.IronleafWard.MaxCharges);
        hero.IronleafWard.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(4, hero.Garden.Vines(ctx.CurrentTime));
        Assert.Equal(0.3, hero.LifePetal.CritChanceBonus, 9);
        hero.SafeHaven.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.All(ctx.Party, m => Assert.Equal(m.Actor.Auras.HasAura(SafeHaven.Buff, ctx.CurrentTime) ? 0.1 : 0.0, ctx.MemberStat(m, StatType.PhysicalDamageReduction), 9));
        RunTo(ctx, 15.1);
        Assert.Equal(1, hero.LifePetal.Alive);
    }

    [Fact]
    public void Hunters_Focus_Takes_A_Twilight_Skybolt_That_Strikes_An_Enemy_And_Not_One_That_Heals()
    {
        var (ctx, hero, _) = Fight([], [], build =>
        {
            build.WeaponAbilityId = TwilightSkybolt.AbilityId;
            build.Augmentations = [new BuildEntry(HuntersFocus.SigilId)];
        });
        var skybolt = Assert.IsType<TwilightSkybolt>(hero.WeaponAbility);
        var enemy = ctx.ActiveEnemies[0];

        ctx.BeginCast(hero, skybolt, enemy, force: true, member: ctx.Party[1]);
        Assert.Same(ctx.Party[1], skybolt.HealedAlly);
        Assert.Equal(0, hero.Auras.GetStacks(HuntersFocus.Buff, ctx.CurrentTime));

        ctx.BeginCast(hero, skybolt, enemy, force: true);
        Assert.Null(skybolt.HealedAlly);
        Assert.Same(enemy, skybolt.StruckEnemy);
        Assert.Equal(1, hero.Auras.GetStacks(HuntersFocus.Buff, ctx.CurrentTime));
    }
}
