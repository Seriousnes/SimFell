using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Mara;
using FellowshipSim.Core.Heroes.Mara.Abilities;
using FellowshipSim.Core.Heroes.Mara.Talents;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests.Functional;

public class MaraTalents
{
    private static double PlainQueensFang()
    {
        var fight = StepFights.Mara().WithoutDamageSpread();
        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<QueensFang>();
        return fight.Damage<QueensFang>().First().Value;
    }

    private static double PlainArachnidAssault()
    {
        var fight = StepFights.Mara().WithoutDamageSpread();
        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<ArachnidAssault>();
        return fight.Damage<ArachnidAssault>().First().Value;
    }

    [Fact]
    public void Assassins_Guile_Raises_Finisher_Damage_By_40_Percent_For_5_Seconds()
    {
        var plainDamage = PlainQueensFang();
        var fight = StepFights.Mara(talents: [AssassinsGuile.TalentId]).WithoutDamageSpread();

        fight.Cast<BroodingShadows>();
        fight.Cast<StealthSkitteringBlades>();
        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<QueensFang>();
        fight.Wait(6);
        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<QueensFang>();

        var hits = fight.Damage<QueensFang>();
        using var check = new Checks(fight);
        check.Ratio(1.4, hits[0].Value / plainDamage);
        check.Ratio(1.0, hits[1].Value / plainDamage);
    }

    [Fact]
    public void Feed_The_Queen_Raises_The_Next_Queens_Fang_By_12_Percent_Per_Stack()
    {
        var plainDamage = PlainQueensFang();
        var fight = StepFights.Mara(enemies: 3, talents: [FeedTheQueen.TalentId]).WithoutDamageSpread();

        fight.Cast<SkitteringBlades>();
        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<QueensFang>();
        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<QueensFang>();

        var hits = fight.Damage<QueensFang>();
        using var check = new Checks(fight);
        check.Ratio(1.36, hits[0].Value / plainDamage);
        check.Ratio(1.0, hits[1].Value / plainDamage);
    }

    [Fact]
    public void Malevolence_Doubles_The_Other_Finisher_After_Each_Finisher()
    {
        var plainFangDamage = PlainQueensFang();
        var plainAssaultDamage = PlainArachnidAssault();
        var fight = StepFights.Mara(talents: [Malevolence.TalentId]).WithoutDamageSpread();

        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<QueensFang>();
        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<ArachnidAssault>();
        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<QueensFang>();

        using var check = new Checks(fight);
        check.Ratio(1.0, fight.Damage<QueensFang>()[0].Value / plainFangDamage);
        check.Ratio(2.0, fight.Damage<ArachnidAssault>()[0].Value / plainAssaultDamage);
        check.Ratio(2.0, fight.Damage<QueensFang>()[1].Value / plainFangDamage);
    }

    [Fact]
    public void Deadly_Scheme_Gives_The_Next_Finisher_100_Percent_Crit_After_200_Energy_Spent()
    {
        var fight = StepFights.Mara(talents: [DeadlyScheme.TalentId]);

        for (var backstab = 0; backstab < 10; backstab++) fight.Cast<Backstab>();
        fight.Set(Mara.ComboPoints, 3);

        fight.Cast<QueensFang>();
        fight.Set(Mara.ComboPoints, 3);
        fight.Cast<QueensFang>();

        var hits = fight.Damage<QueensFang>();
        using var check = new Checks(fight);
        check.Equal(1.0, hits[0].CritChance, 1e-9);
        check.Equal(0.0, hits[1].CritChance, 1e-9);
    }

    [Fact]
    public void Deadly_Scheme_Needs_40_Stacks()
    {
        var fight = StepFights.Mara(talents: [DeadlyScheme.TalentId]);

        for (var backstab = 0; backstab < 9; backstab++) fight.Cast<Backstab>();
        fight.Set(Mara.ComboPoints, 3);

        fight.Cast<QueensFang>();

        Assert.Equal(0.0, fight.Damage<QueensFang>()[0].CritChance, 1e-9);
    }

    [Fact]
    public void Arachnid_Onslaught_Raises_Arachnid_Assault_By_20_Percent_Against_A_Bleeding_Enemy()
    {
        var plainDamage = PlainArachnidAssault();
        var fight = StepFights.Mara(talents: [ArachnidOnslaught.TalentId]).WithoutDamageSpread();
        fight.Set(Mara.ComboPoints, 1);

        fight.Cast<HemorrhagingStrike>();
        fight.Set(Mara.ComboPoints, 3);

        fight.Cast<ArachnidAssault>();

        AssertRatio(1.2, fight.Damage<ArachnidAssault>().First().Value / plainDamage);
    }

    [Fact]
    public void Maidens_Doom_Raises_Maiden_Of_Deaths_Bonus_To_40_Percent_On_Low_Enemies()
    {
        var fight = StepFights.Mara(enemies: 2, talents: [MaidensDoom.TalentId]).WithoutDamageSpread();
        var weak = fight.Enemies()[1];
        fight.SetHealth(0.2, on: weak);

        fight.Cast<MaidenOfDeath>();

        fight.Cast<SkitteringBlades>();

        var hits = fight.Damage<SkitteringBlades>();
        var healthyDamage = hits.First(hit => hit.Target == fight.Enemy.Name).Value;
        var lowDamage = hits.First(hit => hit.Target == weak.Name).Value;
        AssertRatio(1.4 / 1.2, lowDamage / healthyDamage);
    }

    [Fact]
    public void Puncture_Gives_Widows_Bite_100_Percent_Crit_Chance()
    {
        var fight = StepFights.Mara(talents: [Puncture.TalentId]);

        fight.Cast<WidowsBite>();

        Assert.All(fight.Damage<WidowsBite>(), hit => Assert.Equal(1.0, hit.CritChance, 1e-9));
    }

    [Theory]
    [InlineData(1, 0.05)]
    [InlineData(3, 0.07)]
    [InlineData(7, 0.10)]
    public void Red_Ledger_Gives_5_Percent_Crit_Plus_1_Per_Further_Bleeding_Enemy_Up_To_10(int bleeding, double crit)
    {
        var fight = StepFights.Mara(enemies: bleeding, talents: [RedLedger.TalentId]);

        foreach (var enemy in fight.Enemies())
        {
            fight.Set(Mara.Energy, 200);
            fight.Set(Mara.ComboPoints, 1);
            fight.Cast<HemorrhagingStrike>(enemy);
            fight.Wait(1.1);
        }

        fight.Cast<SkitteringBlades>();

        Assert.Equal(crit, fight.Damage<SkitteringBlades>().Last().CritChance, 1e-9);
    }

    [Fact]
    public void Bloodrush_Makes_The_Bleed_Tick_20_Percent_Faster()
    {
        var fight = StepFights.Mara(talents: [Bloodrush.TalentId]);
        fight.Set(Mara.ComboPoints, 1);

        fight.Cast<HemorrhagingStrike>();

        fight.Wait(8);

        var ticks = fight.Damage("Hemorrhage");
        using var check = new Checks(fight);
        check.True(ticks.Count >= 3);
        check.Seconds(2.5, (ticks[1].Time - ticks[0].Time).TotalSeconds);
    }

    [Theory]
    [InlineData(true, 0, 2.5, 5.0)]
    [InlineData(true, 1, 2.5, 5.0 + 1.0 / 30.0)]
    [InlineData(true, 2, 2.5, 5.0 + 1.0 / 30.0)]
    [InlineData(false, 2, 3.0, 6.0)]
    public void Bloodrushs_Scaler_At_A_Refresh_Delays_The_Bleeds_Tick_By_One_Frame_By_GA_Mara_BleedAttackSpender_2209(bool bloodrush, int refreshes, double first, double second)
    {
        var fight = StepFights.Mara(talents: bloodrush ? [Bloodrush.TalentId] : []);
        var bleed = ((Mara)fight.Hero).Hemorrhage;
        var enemy = fight.Context.ActiveEnemies[0];

        bleed.ApplyFromStrike(fight.Context, enemy, 18.0);
        var start = fight.Now;
        fight.Wait(3.75);
        for (var i = 0; i < refreshes; i++) bleed.ApplyFromStrike(fight.Context, enemy, 18.0);
        fight.Wait(3.0);

        var ticks = fight.Damage("Hemorrhage");
        using var check = new Checks(fight);
        check.Equal(first, (ticks[0].Time - start).TotalSeconds, 0.003);
        check.Equal(second, (ticks[1].Time - start).TotalSeconds, 0.003);
    }

    [Fact]
    public void Gushing_Blood_Spreads_The_Bleed_To_4_More_Enemies_During_Maiden_Of_Death()
    {
        var fight = StepFights.Mara(enemies: 7, talents: [GushingBlood.TalentId]);

        fight.Cast<MaidenOfDeath>();
        fight.Set(Mara.ComboPoints, 1);

        fight.Cast<HemorrhagingStrike>();

        Assert.Equal(5, fight.MaraOf().Hemorrhage.ActiveCount(fight.Context));
    }

    [Fact]
    public void Gushing_Blood_Takes_The_Enemies_Without_The_Bleed_First()
    {
        var fight = StepFights.Mara(enemies: 7, talents: [GushingBlood.TalentId]);
        foreach (var bleeding in fight.Enemies().Skip(1).Take(2).ToList())
        {
            fight.Set(Mara.ComboPoints, 6);
            fight.Cast<HemorrhagingStrike>(bleeding);
        }

        fight.Cast<MaidenOfDeath>();
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>(fight.Enemies()[0]);

        Assert.Equal(7, fight.MaraOf().Hemorrhage.ActiveCount(fight.Context));
    }

    [Fact]
    public void Gushing_Blood_Copies_Last_As_Long_As_The_Struck_Enemys_Bleed()
    {
        var fight = StepFights.Mara(enemies: 3, talents: [GushingBlood.TalentId]);
        var others = fight.Enemies().Where(enemy => enemy != fight.Enemy).ToList();

        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>();
        var firstEnd = fight.CompletedAt("Hemorrhaging Strike") + 15;
        fight.Cast<MaidenOfDeath>();
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>();
        var struck = fight.CompletedAt("Hemorrhaging Strike");
        var end = struck + 15 + Math.Min(firstEnd - struck, 0.3 * 15);

        fight.WaitUntil(end - 0.1);

        using var check = new Checks(fight);
        check.True(fight.HasDebuff("Hemorrhage", on: fight.Enemy));
        foreach (var enemy in others) check.True(fight.HasDebuff("Hemorrhage", on: enemy), what: "a copy before the struck enemy's bleed ends");

        fight.WaitUntil(end + 0.1);

        check.False(fight.HasDebuff("Hemorrhage", on: fight.Enemy));
        foreach (var enemy in others) check.False(fight.HasDebuff("Hemorrhage", on: enemy), what: "a copy after the struck enemy's bleed ends");
    }

    [Fact]
    public void Gushing_Blood_Keeps_The_30_Percent_Carry_Over_On_Every_Bleeding_Enemy()
    {
        var fight = StepFights.Mara(enemies: 2, talents: [GushingBlood.TalentId]);
        var struck = fight.Enemies()[0];
        var other = fight.Enemies()[1];

        fight.Set(Mara.ComboPoints, 6);
        fight.Cast<HemorrhagingStrike>(struck);
        fight.Set(Mara.ComboPoints, 6);
        fight.Cast<HemorrhagingStrike>(other);
        fight.Cast<MaidenOfDeath>();
        fight.Set(Mara.ComboPoints, 6);
        fight.Cast<HemorrhagingStrike>(struck);
        var end = fight.CompletedAt("Hemorrhaging Strike") + 39;

        fight.WaitUntil(end - 0.1);

        using var check = new Checks(fight);
        check.True(fight.HasDebuff("Hemorrhage", on: struck));
        check.True(fight.HasDebuff("Hemorrhage", on: other));

        fight.WaitUntil(end + 0.1);

        check.False(fight.HasDebuff("Hemorrhage", on: struck));
        check.False(fight.HasDebuff("Hemorrhage", on: other));
    }

    [Fact]
    public void Gushing_Blood_Restarts_The_Bleeds_Ticks_On_Each_Strike_During_Maiden_Of_Death()
    {
        var fight = StepFights.Mara(talents: [GushingBlood.TalentId]);

        fight.Cast<MaidenOfDeath>();
        while (fight.Has(MaidenOfDeath.Buff))
        {
            fight.FillResources();
            fight.Cast<HemorrhagingStrike>();
        }
        var last = fight.CompletedAt("Hemorrhaging Strike");
        fight.Wait(3.5);

        var ticks = fight.Damage("Hemorrhage");
        using var check = new Checks(fight);
        check.Equal(1, ticks.Count);
        check.Seconds(last + 3, ticks[0].Time.TotalSeconds);
    }

    [Fact]
    public void Gushing_Blood_Raises_The_Bleed_Of_An_Enemy_With_Seething_Poison_By_50_Percent()
    {
        var plainScenario = StepFights.Mara().WithoutDamageSpread();
        plainScenario.Set(Mara.ComboPoints, 1);

        plainScenario.Cast<HemorrhagingStrike>();
        plainScenario.Wait(4);
        var plainBleedDamage = plainScenario.Damage("Hemorrhage").First().Value;

        var gushingScenario = StepFights.Mara(talents: [GushingBlood.TalentId]).WithoutDamageSpread();

        gushingScenario.Cast<BroodingShadows>();
        gushingScenario.Cast<WidowsBite>();
        gushingScenario.Set(Mara.ComboPoints, 1);
        gushingScenario.Cast<HemorrhagingStrike>();
        gushingScenario.Wait(4);
        var gushingBleedDamage = gushingScenario.Damage("Hemorrhage").First().Value;

        AssertRatio(1.5, gushingBleedDamage / plainBleedDamage);
    }

    [Fact]
    public void Caustic_Wounds_Has_A_30_Percent_Chance_On_A_Bleeding_Enemy()
    {
        var fight = StepFights.Mara(talents: [CausticWounds.TalentId]);
        var procs = fight.ForceProcs(key => key == CausticWounds.ProcKey ? true : null);

        fight.Cast<Backstab>();

        Assert.Empty(procs.ChancesOf(CausticWounds.ProcKey));

        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>();

        fight.Cast<Backstab>();

        using var check = new Checks(fight);
        check.Equal(1 - 0.86363286, procs.ChancesOf(CausticWounds.ProcKey).Single(), 1e-6);
        check.Equal(1, fight.Damage("Caustic Poison").Count);
    }

    [Fact]
    public void Seething_Burst_Has_A_20_Percent_Chance_To_Erupt_For_150_Percent()
    {
        var fight = StepFights.Mara(talents: [SeethingBurst.TalentId]).WithoutDamageSpread();
        var procs = fight.ForceProcs(key => key == SeethingBurst.ProcKey ? true : null);

        fight.Cast<BroodingShadows>();
        fight.Cast<WidowsBite>();

        fight.Wait(2.5);

        var tickDamage = fight.Damage("Seething Poison").First().Value;
        var burstDamage = fight.Damage("Seething Burst").First().Value;
        using var check = new Checks(fight);
        foreach (var chance in procs.ChancesOf(SeethingBurst.ProcKey))
            check.Equal(1 - 0.9381754, chance, 1e-6);
        check.Ratio(1.5 / 1.2276, burstDamage / tickDamage);
    }

    [Fact]
    public void Corrosive_Spill_Rolls_3_Percent_Per_Combo_Point_Until_The_First_Success()
    {
        var fight = StepFights.Mara(talents: [CorrosiveSpill.TalentId]).WithoutDamageSpread();
        var rolled = 0;
        var procs = fight.ForceProcs(key => key == CorrosiveSpill.ProcKey ? ++rolled == 3 : null);
        fight.Set(Mara.ComboPoints, 4);

        fight.Cast<QueensFang>();

        fight.Wait(5);

        var chances = procs.ChancesOf(CorrosiveSpill.ProcKey);
        var ticks = fight.Ticks(CorrosiveSpill.DamageEffectId);
        using var check = new Checks(fight);
        check.Equal(3, chances.Count, what: "Corrosive Spill rolls");
        for (var i = 0; i < chances.Count; i++)
            check.Equal(1 - Math.Pow(0.99858737, i + 1), chances[i], 1e-6);
        check.Equal(2, ticks.Count, what: "spill ticks");
        check.Seconds(1.5, (ticks[1].Time - ticks[0].Time).TotalSeconds);
    }

    [Theory]
    [InlineData(0.0, 2)]
    [InlineData(0.1, 3)]
    [InlineData(0.6, 4)]
    public void Corrosive_Spill_Ticks_On_Application_And_Each_1_5_Seconds_For_3_Seconds_By_Effect_2310(double haste, int ticks)
    {
        var fight = SpillFight(haste);

        fight.Cast<QueensFang>();
        fight.Wait(5);

        using var check = new Checks(fight);
        check.Equal(ticks, fight.Ticks(CorrosiveSpill.DamageEffectId).Count, what: "spill ticks");
    }

    [Fact]
    public void An_Enemy_Has_Its_Own_Corrosive_Spill_Timer_From_Its_Entry_By_Effect_2310()
    {
        var fight = SpillFight(0.0);

        fight.Cast<QueensFang>();
        var start = fight.Ticks(CorrosiveSpill.DamageEffectId)[0].Time.TotalSeconds;
        fight.WaitUntil(start + 1.2);
        var second = fight.AddEnemy();
        fight.Wait(5);

        var ticks = fight.Ticks(CorrosiveSpill.DamageEffectId).Where(t => t.Target == second.Name).ToList();
        using var check = new Checks(fight);
        check.Equal(2, ticks.Count, what: "ticks on the second enemy");
        check.Seconds(start + 1.2, ticks[0].Time.TotalSeconds);
        check.Seconds(start + 2.7, ticks[1].Time.TotalSeconds);
    }

    [Fact]
    public void Two_Corrosive_Spills_Are_One_Effect_Until_The_Last_Area_Ends_By_Effect_2310()
    {
        var fight = SpillFight(0.0);

        fight.Cast<QueensFang>();
        var start = fight.Ticks(CorrosiveSpill.DamageEffectId)[0].Time.TotalSeconds;
        fight.WaitUntil(start + 2);
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<QueensFang>();
        fight.Wait(6);

        var ticks = fight.Ticks(CorrosiveSpill.DamageEffectId);
        using var check = new Checks(fight);
        check.Equal(4, ticks.Count, what: "spill ticks");
        for (var i = 0; i < ticks.Count; i++) check.Seconds(start + 1.5 * i, ticks[i].Time.TotalSeconds);
    }

    [Fact]
    public void A_Corrosive_Spill_Ticks_On_Each_Enemy_From_Its_Entry_Until_It_Leaves_The_Area_By_Effect_2310()
    {
        var fight = SpillFight(0.0);
        var first = fight.Context.AllEnemies[0];
        var second = fight.AddEnemy();
        var start = double.MaxValue;
        fight.Context.Outcomes = new AreaTargets(fight.Context.Outcomes, 1002310, (enemy, now) => enemy == first ? now < start + 1.0 : now >= start + 1.2);

        fight.Cast<QueensFang>();
        start = fight.Ticks(CorrosiveSpill.DamageEffectId)[0].Time.TotalSeconds;
        fight.Wait(5);

        var ticks = fight.Ticks(CorrosiveSpill.DamageEffectId);
        Assert.Single(ticks, t => t.Target == first.Name);
        var later = ticks.Where(t => t.Target == second.Name).Select(t => t.Time.TotalSeconds - start).ToList();
        Assert.Equal(2, later.Count);
        Assert.InRange(later[0], 1.2, 1.24);
        Assert.InRange(later[1], 2.7, 2.74);
    }

    private static StepDriver SpillFight(double haste)
    {
        var fight = StepFights.Mara(haste: haste, talents: [CorrosiveSpill.TalentId]).WithoutDamageSpread();
        fight.ForceProcs(key => key == CorrosiveSpill.ProcKey ? true : null);
        fight.Set(Mara.ComboPoints, 1);
        return fight;
    }

    [Fact]
    public void Hemotoxin_Has_A_12_Percent_Chance_To_Apply_A_Stack()
    {
        var fight = StepFights.Mara(talents: [Hemotoxin.TalentId]).WithoutDamageSpread();
        var procs = fight.ForceProcs(key => key == Hemotoxin.ProcKey ? true : null);

        fight.Cast<Backstab>();
        fight.Wait(4);

        var ticks = fight.Ticks(Hemotoxin.PoisonEffectId);
        using var check = new Checks(fight);
        check.Equal(1 - 0.9775103, procs.ChancesOf(Hemotoxin.ProcKey).First(), 1e-6);
        check.True(ticks.Count >= 2);
        check.Seconds(1.5, (ticks[1].Time - ticks[0].Time).TotalSeconds);
    }

    [Theory]
    [InlineData(1.0, 2.7)]
    [InlineData(8.0, 1.0)]
    public void A_New_Hemotoxin_Stack_Carries_Over_Up_To_30_Percent_Of_The_Poisons_9_Seconds_By_Effect_2337(double wait, double carried)
    {
        var fight = StepFights.Mara(talents: [Hemotoxin.TalentId]);
        var procs = true;
        fight.ForceProcs(key => key == Hemotoxin.ProcKey ? procs : null);

        fight.Cast<Backstab>();
        var first = fight.CompletedAt("Backstab");
        procs = false;
        fight.WaitUntil(first + wait);
        procs = true;
        fight.Cast<Backstab>();
        var refresh = fight.CompletedAt("Backstab");
        procs = false;
        var end = refresh + 9 + Math.Min(first + 9 - refresh, 2.7);

        using var check = new Checks(fight);
        check.Equal(refresh + 9 + carried, end, 0.05, what: "the poison's end");
        fight.WaitUntil(end - 0.1);
        check.True(fight.HasDebuff("Hemotoxin"), what: "the poison before its end");
        fight.WaitUntil(end + 0.1);
        check.False(fight.HasDebuff("Hemotoxin"), what: "the poison after its end");
    }

    [Fact]
    public void Hemotoxins_Poison_Ticks_With_The_Hero_Stats_Of_Its_Latest_Application_By_Effect_2337()
    {
        var fight = StepFights.Mara(talents: [Hemotoxin.TalentId]).WithoutDamageSpread();
        var procs = true;
        fight.ForceProcs(key => key == Hemotoxin.ProcKey ? procs : null);
        var doubled = AuraDef.Internal("Doubled Agility", 0, modifiers: StatModifier.Increased(StatType.PrimaryAttributeMultiplier, 2.0));

        fight.Cast<Backstab>(crit: false);
        procs = false;
        fight.Wait(2);
        fight.Hero.Auras.Apply(doubled, fight.Now);
        fight.Wait(2);
        procs = true;
        fight.Cast<Backstab>(crit: false);
        procs = false;
        fight.Wait(3);

        var ticks = fight.Ticks(Hemotoxin.PoisonEffectId).Select(t => t.Value / (t.IsCrit ? 2.0 : 1.0)).ToList();
        using var check = new Checks(fight);
        check.Ratio(1.0, ticks[2] / ticks[0], what: "a tick after the stat change");
        check.Ratio(4.0, ticks[^1] / ticks[0], what: "a tick of two stacks after the new application");
    }

    private static StepDriver BurstFight(int others = 0, int points = 1, bool seethingPoison = false, double haste = 0, int? talent = null)
    {
        var fight = StepFights.Mara(haste: haste, enemies: 1 + others, talents: talent is { } added ? [Hemotoxin.TalentId, added] : [Hemotoxin.TalentId]).WithoutDamageSpread();
        var rolls = 0;
        fight.ForceProcs(key => key == Hemotoxin.ProcKey ? rolls++ == 0 : null);

        if (seethingPoison)
        {
            fight.Cast<BroodingShadows>();
            fight.Cast<WidowsBite>();
        }
        else fight.Cast<Backstab>();
        fight.Set(Mara.ComboPoints, points);
        fight.Cast<HemorrhagingStrike>();
        fight.Wait(35);
        return fight;
    }

    private static double BleedTotal(StepDriver fight) =>
        fight.Damage("Hemorrhage").Where(hit => hit.Target == fight.Enemy.Name).Sum(hit => hit.Value);

    [Fact]
    public void Hemotoxins_Burst_Deals_75_Percent_Of_The_Bleed_To_The_Target()
    {
        var fight = BurstFight();

        var bursts = fight.Ticks(Hemotoxin.BurstEffectId);

        using var check = new Checks(fight);
        check.Equal(1, bursts.Count);
        check.Ratio(0.75, bursts[0].Value / BleedTotal(fight));
    }

    [Fact]
    public void Hemotoxins_Burst_Consumes_The_Stack()
    {
        var fight = StepFights.Mara(talents: [Hemotoxin.TalentId]).WithoutDamageSpread();
        var rolls = 0;
        fight.ForceProcs(key => key == Hemotoxin.ProcKey ? rolls++ == 0 : null);

        fight.Cast<Backstab>();
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>();
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>();

        Assert.Equal(1, fight.Ticks(Hemotoxin.BurstEffectId).Count);
    }

    [Fact]
    public void Hemorrhaging_Strike_Without_A_Stack_Has_No_Burst()
    {
        var fight = StepFights.Mara(enemies: 2, talents: [Hemotoxin.TalentId]);
        fight.ForceProcs(key => key == Hemotoxin.ProcKey ? false : null);

        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>();

        Assert.Empty(fight.Ticks(Hemotoxin.BurstEffectId));
    }

    [Fact]
    public void Hemotoxins_Burst_Deals_50_Percent_Of_The_Targets_Burst_To_A_Nearby_Enemy()
    {
        var fight = BurstFight(others: 1);

        var bursts = fight.Ticks(Hemotoxin.BurstEffectId);
        var nearby = bursts.Single(hit => hit.Target != fight.Enemy.Name);

        AssertRatio(0.75 * 0.5, nearby.Value / BleedTotal(fight));
    }

    [Fact]
    public void Hemotoxins_Burst_Hits_Every_Enemy_Once()
    {
        var fight = BurstFight(others: 3);

        var bursts = fight.Ticks(Hemotoxin.BurstEffectId);

        using var check = new Checks(fight);
        check.Equal(4, bursts.Count);
        check.Equal(4, bursts.Select(hit => hit.Target).Distinct().Count());
    }

    [Theory]
    [InlineData(4)]
    public void Hemotoxins_Burst_On_Nearby_Enemies_Falls_Off_With_Their_Number(int others)
    {
        var loneFight = BurstFight(others: 1);
        var lone = loneFight.Ticks(Hemotoxin.BurstEffectId).Single(hit => hit.Target != loneFight.Enemy.Name).Value;
        var fight = BurstFight(others);
        var bursts = fight.Ticks(Hemotoxin.BurstEffectId);

        using var check = new Checks(fight);
        foreach (var nearby in bursts.Where(hit => hit.Target != fight.Enemy.Name))
            check.Ratio(1 / Math.Sqrt(others), nearby.Value / lone);
        check.Ratio(1.0, bursts.Single(hit => hit.Target == fight.Enemy.Name).Value / (BleedTotal(fight) * 0.75));
    }

    [Fact]
    public void Hemotoxins_Burst_Grows_With_The_Combo_Points_Spent()
    {
        var atOnePoint = BurstFight(points: 1).Ticks(Hemotoxin.BurstEffectId).Single().Value;
        var atSixPoints = BurstFight(points: 6).Ticks(Hemotoxin.BurstEffectId).Single().Value;

        AssertRatio(2.0, atSixPoints / atOnePoint);
    }

    [Fact]
    public void Hemotoxins_Burst_Has_The_Bleeds_50_Percent_Of_Gushing_Blood()
    {
        var plain = BurstFight().Ticks(Hemotoxin.BurstEffectId).Single().Value;
        var poisoned = BurstFight(seethingPoison: true, talent: GushingBlood.TalentId).Ticks(Hemotoxin.BurstEffectId).Single().Value;

        AssertRatio(1.5, poisoned / plain);
    }

    [Fact]
    public void Hemotoxins_Burst_Has_No_Bonus_From_The_Period_Bloodrush_Sets_After_The_Application()
    {
        var plain = BurstFight().Ticks(Hemotoxin.BurstEffectId).Single().Value;
        var faster = BurstFight(talent: Bloodrush.TalentId).Ticks(Hemotoxin.BurstEffectId).Single().Value;

        AssertRatio(1.0, faster / plain);
    }

    [Theory]
    [InlineData(null, 1.3)]
    [InlineData(Bloodrush.TalentId, 1.56)]
    public void Hemotoxins_Burst_On_A_Refreshed_Bleed_Has_The_30_Percent_Carried_Over_And_The_Last_Casts_Bloodrush_Rate(int? talent, double ratio)
    {
        var plain = BurstFight().Ticks(Hemotoxin.BurstEffectId).Single().Value;
        var fight = StepFights.Mara(talents: talent is { } added ? [Hemotoxin.TalentId, added] : [Hemotoxin.TalentId]).WithoutDamageSpread();
        fight.ForceProcs(key => key == Hemotoxin.ProcKey ? true : null);
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>();
        fight.Cast<Backstab>();
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>();

        AssertRatio(ratio, fight.Ticks(Hemotoxin.BurstEffectId).Single().Value / plain);
    }

    [Fact]
    public void Hemotoxins_Burst_Has_The_New_Copys_Rate_Without_Bloodrush_When_Gushing_Blood_Reapplies_The_Bleed_During_Maiden_Of_Death()
    {
        double Burst(params int[] talents)
        {
            var fight = StepFights.Mara(talents: [Hemotoxin.TalentId, GushingBlood.TalentId, .. talents]).WithoutDamageSpread();
            fight.ForceProcs(key => key == Hemotoxin.ProcKey ? true : null);
            fight.Set(Mara.ComboPoints, 1);
            fight.Cast<HemorrhagingStrike>();
            fight.Cast<Backstab>();
            fight.Cast<MaidenOfDeath>();
            fight.Set(Mara.ComboPoints, 1);
            fight.Cast<HemorrhagingStrike>();
            return fight.Ticks(Hemotoxin.BurstEffectId).Single().Value;
        }

        AssertRatio(1.0, Burst(Bloodrush.TalentId) / Burst());
    }

    [Theory]
    [InlineData(new[] { Hemotoxin.TalentId, GushingBlood.TalentId })]
    [InlineData(new[] { GushingBlood.TalentId, Hemotoxin.TalentId })]
    public void Gushing_Blood_Reacts_Before_Hemotoxin_In_Either_List_Order_And_The_Struck_Enemy_Bursts_Once_From_The_Last_Copy(int[] talents)
    {
        List<StepEvent> Bursts(params int[] others)
        {
            var fight = StepFights.Mara(talents: [.. talents, .. others]).WithoutDamageSpread();
            var rolls = 0;
            fight.ForceProcs(key => key == Hemotoxin.ProcKey ? rolls++ < 2 : null);
            fight.Set(Mara.ComboPoints, 1);
            fight.Cast<HemorrhagingStrike>();
            fight.Cast<Backstab>();
            fight.Cast<Backstab>();
            fight.Cast<MaidenOfDeath>();
            fight.Set(Mara.ComboPoints, 1);
            fight.Cast<HemorrhagingStrike>();
            Assert.True(fight.HasDebuff("Hemotoxin", on: fight.Enemies()[0]));
            return fight.Ticks(Hemotoxin.BurstEffectId).ToList();
        }

        AssertRatio(1.0, Assert.Single(Bursts(Bloodrush.TalentId)).Value / Assert.Single(Bursts()).Value);
    }

    [Fact]
    public void In_An_Exact_Replay_Gushing_Blood_Copies_To_The_Enemies_With_A_Logged_Bleed_Alone_And_No_Other_Enemy_Bursts()
    {
        const int player = 1;
        var fight = StepFights.Mara(enemies: 5, talents: [Hemotoxin.TalentId, GushingBlood.TalentId]).WithoutDamageSpread();
        var rolls = 0;
        fight.ForceProcs(key => key == Hemotoxin.ProcKey ? rolls++ < 2 : null);
        var enemies = fight.Enemies().ToList();
        fight.Cast<MaidenOfDeath>();
        fight.Cast<Backstab>(enemies[1]);
        fight.Cast<Backstab>(enemies[2]);
        LogAura Line(LogAuraType type, EnemyTarget enemy) => new()
        {
            Time = fight.Context.CurrentTime.TotalSeconds, Type = type, AbilityId = 1001724, Source = new UnitRef(player, 1), Target = new UnitRef(enemy.Id, enemy.InstanceId),
        };
        var script = new ReplayScript
        {
            Player = new ReplayPlayer { Id = player },
            Observations = new ReplayObservations
            {
                Auras = [Line(LogAuraType.ApplyDebuff, enemies[0]), Line(LogAuraType.RefreshDebuff, enemies[1]), Line(LogAuraType.RemoveDebuff, enemies[2]), Line(LogAuraType.ApplyDebuff, enemies[3])],
            },
        };
        fight.Context.Outcomes = new LoggedApplicationTargets(fight.Context.Outcomes, script, 1001724);
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>(enemies[0]);

        var bleed = fight.MaraOf().Hemorrhage;
        using var check = new Checks(fight);
        check.Equal(5, fight.Ticks(Hemotoxin.BurstEffectId).Count, what: "burst hits of the one poisoned enemy with a logged bleed");
        Assert.Equal([true, true, false, true, false], enemies.Select(enemy => bleed.IsOn(enemy, fight.Context)));
        check.False(fight.HasDebuff("Hemotoxin", on: enemies[1]), what: "the copy takes the stack");
        check.True(fight.HasDebuff("Hemotoxin", on: enemies[2]), what: "an enemy with no logged bleed keeps its stack");
    }

    [Fact]
    public void Each_Copy_Of_Gushing_Blood_Bursts_On_An_Enemy_With_Hemotoxin_And_The_Struck_Enemys_Copy_Bursts_Last()
    {
        var fight = StepFights.Mara(enemies: 3, talents: [Hemotoxin.TalentId, GushingBlood.TalentId]).WithoutDamageSpread();
        var rolls = 0;
        fight.ForceProcs(key => key == Hemotoxin.ProcKey ? rolls++ < 2 : null);
        var struck = fight.Enemies()[0];
        var poisoned = fight.Enemies()[1];
        var clean = fight.Enemies()[2];
        fight.Cast<MaidenOfDeath>();
        fight.Cast<Backstab>(struck);
        fight.Cast<Backstab>(poisoned);
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>(struck);

        var bursts = fight.Ticks(Hemotoxin.BurstEffectId);

        using var check = new Checks(fight);
        check.Equal(6, bursts.Count, what: "burst hits");
        check.True(bursts[0].Target == poisoned.Name, what: "the other enemy's burst is first");
        check.True(bursts[3].Target == struck.Name, what: "the struck enemy's burst is last");
        check.Ratio(1.0, bursts[0].Value / bursts[3].Value, what: "the copy's burst against the struck enemy's");
        foreach (var hit in bursts.Where(hit => hit.Target == clean.Name))
            check.Ratio(0.5 / Math.Sqrt(2), hit.Value / bursts[0].Value, what: "a nearby hit");
        check.False(fight.HasDebuff("Hemotoxin", on: poisoned), what: "the copy takes the other enemy's stack");
        check.False(fight.HasDebuff("Hemotoxin", on: struck), what: "the burst takes the struck enemy's stack");
    }

    [Fact]
    public void Hemotoxins_Burst_Has_The_Targets_Damage_Taken_In_The_Bleeds_Tick_And_In_The_Explosion()
    {
        var plain = BurstFight().Ticks(Hemotoxin.BurstEffectId).Single().Value;
        var fight = StepFights.Mara(talents: [Hemotoxin.TalentId]).WithoutDamageSpread();
        var rolls = 0;
        fight.ForceProcs(key => key == Hemotoxin.ProcKey ? rolls++ == 0 : null);
        fight.Cast<Backstab>();
        fight.Enemy.Auras.Apply(AuraDef.Internal("Test Damage Taken", 60, 1, StatModifier.More(StatType.IncomingDamageMultiplier, 1.1)), fight.Context.CurrentTime);
        fight.Set(Mara.ComboPoints, 1);
        fight.Cast<HemorrhagingStrike>();

        AssertRatio(1.21, fight.Ticks(Hemotoxin.BurstEffectId).Single().Value / plain);
    }

    [Theory]
    [InlineData(0.4)]
    public void Hemotoxins_Damage_Double_Dips_On_Haste(double haste)
    {
        var baseBurst = BurstFight().Ticks(Hemotoxin.BurstEffectId).Single().Value;
        var expectedBurst = baseBurst * (1 + haste) * (1 + 0.5 * haste);

        var actualBurst = BurstFight(haste: haste).Ticks(Hemotoxin.BurstEffectId).Single().Value;

        AssertRatio(expectedBurst, actualBurst);
    }
}
