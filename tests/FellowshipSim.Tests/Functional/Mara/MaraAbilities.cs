using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Mara;
using FellowshipSim.Core.Heroes.Mara.Abilities;
using FellowshipSim.Core.Heroes.Mara.Talents;

namespace FellowshipSim.Tests.Functional;

public class MaraAbilities
{
    [Theory]
    [InlineData("Hemorrhaging Strike")]
    [InlineData("Backstab")]
    public void Damaging_Abilities_Deal_Damage(string ability)
    {
        var fight = StepFights.Mara();
        fight.Set(Mara.ComboPoints, 3);

        fight.Cast(ability);

        Assert.NotEmpty(fight.Damage(ability));
        Assert.All(fight.Damage(ability), hit => Assert.True(hit.Value > 0));
    }

    [Theory]
    [InlineData("Queen's Fang")]
    [InlineData("Hemorrhaging Strike")]
    [InlineData("Widow's Bite")]
    [InlineData("Backstab")]
    public void Single_Target_Abilities_Hit_Only_The_Chosen_Enemy(string ability)
    {
        var fight = StepFights.Mara(enemies: 2);
        fight.Set(Mara.ComboPoints, 3);
        var second = fight.Enemies()[1];

        fight.Cast(ability, target: second);

        Assert.NotEmpty(fight.Damage(ability));
        Assert.All(fight.Damage(ability), hit => Assert.Equal(second.Name, hit.Target));
    }

    [Theory]
    [InlineData("Skittering Blades")]
    [InlineData("Arachnid Assault")]
    public void Area_Abilities_Fall_Off_Beyond_8_Enemies(string ability)
    {
        List<StepEvent> Hits(int enemies)
        {
            var fight = StepFights.Mara(enemies: enemies).WithoutDamageSpread();
            fight.Set(Mara.ComboPoints, 3);
            fight.Cast(ability);
            return fight.Damage(ability);
        }

        var twoEnemyHits = Hits(2);
        var eightEnemyHits = Hits(8);
        var twelveEnemyHits = Hits(12);

        using var check = new Checks();
        check.Equal(8, eightEnemyHits.Count);
        check.Equal(12, twelveEnemyHits.Count);
        check.Ratio(1.0, eightEnemyHits[0].Value / twoEnemyHits[0].Value);
        check.Ratio(Math.Sqrt(8.0 / 12.0), twelveEnemyHits[0].Value / eightEnemyHits[0].Value);
    }

    [Fact]
    public void Widows_Bite_Strikes_Twice_Right_Hand_Then_Left()
    {
        var fight = StepFights.Mara().WithoutDamageSpread();

        fight.Cast<WidowsBite>();
        var hits = fight.Damage<WidowsBite>();

        Assert.Equal(2, hits.Count);
        Assert.True(hits[1].Value < hits[0].Value);
    }

    [Theory]
    [InlineData("Queen's Fang", 6)]
    [InlineData("Arachnid Assault", 6)]
    public void Finishers_Deal_20_Percent_More_Per_Combo_Point(string ability, int points)
    {
        double Hit(int comboPoints)
        {
            var fight = StepFights.Mara().WithoutDamageSpread();
            fight.Set(Mara.ComboPoints, comboPoints);
            fight.Cast(ability);
            return fight.Damage(ability).First().Value;
        }

        AssertRatio((1 + 0.2 * points) / 1.2, Hit(points) / Hit(1));
    }

    [Fact]
    public void Hemorrhaging_Strikes_Hit_Does_Not_Grow_With_Combo_Points()
    {
        double Hit(int comboPoints)
        {
            var fight = StepFights.Mara().WithoutDamageSpread();
            fight.Set(Mara.ComboPoints, comboPoints);
            fight.Cast<HemorrhagingStrike>();
            return fight.Damage<HemorrhagingStrike>().First().Value;
        }

        Assert.Equal(Hit(1), Hit(6), 1e-6);
    }

    [Theory]
    [InlineData(1, 15)]
    [InlineData(6, 30)]
    public void The_Bleed_Lasts_12_Seconds_Plus_3_Per_Combo_Point(int points, double seconds)
    {
        var fight = StepFights.Mara();
        fight.Set(Mara.ComboPoints, points);

        fight.Cast<HemorrhagingStrike>();
        var end = fight.CompletedAt("Hemorrhaging Strike") + seconds;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.HasDebuff("Hemorrhage"));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.HasDebuff("Hemorrhage"));
    }

    [Theory]
    [InlineData(1, 12.0, 6)]
    [InlineData(6, 1.0, 1)]
    public void Refreshing_The_Bleed_Carries_Over_Up_To_30_Percent(int firstPoints, double wait, int points)
    {
        var fight = StepFights.Mara();

        fight.Set(Mara.ComboPoints, firstPoints);
        fight.Cast<HemorrhagingStrike>();
        var firstEnd = fight.CompletedAt("Hemorrhaging Strike") + 12 + 3 * firstPoints;
        fight.Wait(wait);
        fight.Set(Mara.ComboPoints, points);
        fight.Cast<HemorrhagingStrike>();
        var refresh = fight.CompletedAt("Hemorrhaging Strike");
        var duration = 12.0 + 3 * points;
        var end = refresh + duration + Math.Min(firstEnd - refresh, 0.3 * duration);

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.HasDebuff("Hemorrhage"));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.HasDebuff("Hemorrhage"));
    }

    [Fact]
    public void Recasting_Hemorrhaging_Strike_Keeps_The_Bleeds_Ticks_On_Time()
    {
        var fight = StepFights.Mara();

        fight.FillResources();
        fight.Cast<HemorrhagingStrike>();
        var first = fight.CompletedAt("Hemorrhaging Strike");
        while (fight.Seconds() < first + 12)
        {
            fight.FillResources();
            fight.Cast<HemorrhagingStrike>();
        }

        var ticks = fight.Damage("Hemorrhage").Where(tick => tick.Time.TotalSeconds < first + 12.5).ToList();
        using var check = new Checks(fight);
        check.Equal(4, ticks.Count);
        for (var i = 0; i < ticks.Count; i++) check.Seconds(first + 3 * (i + 1), ticks[i].Time.TotalSeconds, what: $"tick {i + 1}");
    }

    [Theory]
    [InlineData("Widow's Bite")]
    [InlineData("Stealth Skittering Blades")]
    public void An_Attack_Ends_Stealth(string ability)
    {
        var fight = StepFights.Mara();

        fight.Cast<BroodingShadows>();
        Assert.True(fight.Has(BroodingShadows.Stealth));

        fight.Cast(ability);
        Assert.False(fight.Has(BroodingShadows.Stealth));
    }

    [Fact]
    public void Stealth_Replaces_Backstab_And_Skittering_Blades_And_Stops_The_Auto_Attack()
    {
        var fight = StepFights.Mara();

        using var check = new Checks(fight);
        check.False(fight.TryCast<StealthBackstab>().Succeeded);
        check.False(fight.TryCast<StealthSkitteringBlades>().Succeeded);

        fight.Cast<BroodingShadows>();

        check.False(fight.TryCast<Backstab>().Succeeded);
        check.False(fight.TryCast<SkitteringBlades>().Succeeded);
        check.False(fight.TryCast<Attack>().Succeeded);
    }

    [Fact]
    public void Stealth_Backstab_Applies_Caustic_Poison()
    {
        var fight = StepFights.Mara();

        fight.Cast<BroodingShadows>();
        fight.Cast<StealthBackstab>();
        var poison = fight.Damage("Caustic Poison").First();

        using var check = new Checks(fight);
        check.True(poison.CritChance >= 1.0, "the poison always crits");
        check.Equal(6, fight.Amount(Mara.ComboPoints), 0.01);
    }

    [Fact]
    public void Widows_Bite_From_Stealth_Applies_Seething_Poison()
    {
        var fight = StepFights.Mara();

        fight.Cast<BroodingShadows>();
        fight.Cast<WidowsBite>();
        var start = fight.CompletedAt("Widow's Bite");
        fight.Wait(5);
        var ticks = fight.Damage("Seething Poison");

        using var check = new Checks(fight);
        check.True(ticks.Count >= 2, "two ticks");
        check.Seconds(start + 2, ticks[0].Time.TotalSeconds);
        check.Seconds(2.0, (ticks[1].Time - ticks[0].Time).TotalSeconds);
        fight.WaitUntil(start + 60 - 0.1);
        check.True(fight.HasDebuff("Seething Poison"), "up until 60 seconds");
        fight.WaitUntil(start + 60 + 0.1);
        check.False(fight.HasDebuff("Seething Poison"), "gone after 60 seconds");
    }

    [Fact]
    public void Seething_Poison_Is_On_One_Enemy_At_A_Time()
    {
        var fight = StepFights.Mara(enemies: 2);
        var first = fight.Enemies()[0];
        var second = fight.Enemies()[1];

        fight.Cast<BroodingShadows>();
        fight.Cast<WidowsBite>(first);
        fight.Cast<BroodingShadows>();
        fight.Cast<WidowsBite>(second);
        fight.Wait(10);
        var ticks = fight.Damage("Seething Poison");

        using var check = new Checks(fight);
        check.Equal(1, ticks.Select(tick => tick.Target).Where(target => target != null).Distinct().Count(target => target == second.Name));
        check.False(ticks.Any(tick => tick.Time > fight.Now - SimTime.FromSeconds(8) && tick.Target == first.Name));
    }

    [Fact]
    public void Renewing_Seething_Poison_Restarts_Its_Ticks()
    {
        var fight = StepFights.Mara();

        fight.Cast<BroodingShadows>();
        fight.Cast<WidowsBite>();
        var first = fight.CompletedAt("Widow's Bite");
        while (fight.Seconds() < first + 10)
        {
            fight.ResetCooldown<BroodingShadows>();
            fight.ResetCooldown<WidowsBite>();
            fight.Cast<BroodingShadows>();
            fight.Cast<WidowsBite>();
        }
        var last = fight.CompletedAt("Widow's Bite");
        fight.WaitUntil(last + 3);

        var ticks = fight.Damage("Seething Poison");
        using var check = new Checks(fight);
        check.Equal(1, ticks.Count);
        check.Seconds(last + 2, ticks[0].Time.TotalSeconds);
    }

    [Fact]
    public void The_Bleed_Has_No_Bonus_From_Seething_Poison_Without_Gushing_Blood()
    {
        var plainScenario = StepFights.Mara().WithoutDamageSpread();
        plainScenario.Set(Mara.ComboPoints, 1);

        plainScenario.Cast<HemorrhagingStrike>();
        plainScenario.Wait(4);
        var plainBleedDamage = plainScenario.Damage("Hemorrhage").First().Value;

        var poisonedScenario = StepFights.Mara().WithoutDamageSpread();

        poisonedScenario.Cast<BroodingShadows>();
        poisonedScenario.Cast<WidowsBite>();
        poisonedScenario.Set(Mara.ComboPoints, 1);
        poisonedScenario.Cast<HemorrhagingStrike>();
        poisonedScenario.Wait(4);
        var poisonedBleedDamage = poisonedScenario.Damage("Hemorrhage").First().Value;

        AssertRatio(1.0, poisonedBleedDamage / plainBleedDamage);
    }

    [Fact]
    public void Skittering_Blades_From_Stealth_Applies_Volatile_Poison_To_Every_Enemy_Hit()
    {
        var fight = StepFights.Mara(enemies: 2).WithoutDamageSpread();

        fight.Cast<BroodingShadows>();
        fight.Cast<StealthSkitteringBlades>();
        fight.Wait(10);
        var ticks = fight.Ticks(VolatilePoison.EffectId);
        var eruptions = fight.Ticks(VolatilePoison.EruptionEffectId);

        using var check = new Checks(fight);
        check.Equal(2, eruptions.Count);
        check.Equal(2, ticks.Select(tick => tick.Target).Distinct().Count());
        foreach (var eruption in eruptions)
            check.Ratio(4.0, eruption.Value / ticks.First(tick => tick.Target == eruption.Target).Value, what: "an eruption over a tick");
    }

    [Fact]
    public void Maiden_Of_Death_Deals_20_Percent_More_Damage_For_10_Seconds()
    {
        var fight = StepFights.Mara().WithoutDamageSpread();
        fight.Set(Mara.Energy, 200);

        fight.Cast<SkitteringBlades>();
        var beforeDamage = fight.Damage<SkitteringBlades>()[0].Value;
        fight.Cast<MaidenOfDeath>();
        var end = fight.CompletedAt("Maiden of Death") + 10;
        fight.Cast<SkitteringBlades>();
        var duringDamage = fight.Damage<SkitteringBlades>()[1].Value;

        using var check = new Checks(fight);
        check.Ratio(1.2, duringDamage / beforeDamage);
        fight.WaitUntil(end - 0.1);
        check.True(fight.Has(MaidenOfDeath.Buff), "up until 10 seconds");
        fight.WaitUntil(end + 0.1);
        check.False(fight.Has(MaidenOfDeath.Buff), "gone after 10 seconds");
        fight.Cast<SkitteringBlades>();
        var afterDamage = fight.Damage<SkitteringBlades>()[2].Value;
        check.Ratio(1.0, afterDamage / beforeDamage);
    }

    [Theory]
    [InlineData("Backstab")]
    [InlineData("Widow's Bite")]
    public void Maiden_Of_Death_Makes_Generators_Generate_6_Combo_Points(string ability)
    {
        var fight = StepFights.Mara();

        fight.Cast<MaidenOfDeath>();

        fight.Cast(ability);

        Assert.Equal(6, fight.Amount(Mara.ComboPoints), 0.01);
    }

    [Fact]
    public void Final_Stratagem_Refills_Resources_And_Resets_Cooldowns()
    {
        var fight = StepFights.Mara();

        fight.Cast<WidowsBite>();
        fight.Cast<WidowsBite>();
        fight.Cast<BroodingShadows>();
        fight.Cast<MaidenOfDeath>();
        fight.Set(Mara.Energy, 50);

        fight.Cast<FinalStratagem>();

        using var check = new Checks(fight);
        check.Equal(200, fight.MaraOf().EnergyAt(fight.Now), 0.01);
        check.Equal(6, fight.Amount(Mara.ComboPoints), 0.01);
        check.Equal(3, fight.Charges<WidowsBite>());
        check.Equal(2, fight.Charges<BroodingShadows>());
        check.True(fight.IsReady<MaidenOfDeath>());
    }

    [Fact]
    public void Macabre_Stratagem_Replaces_Final_Stratagem()
    {
        var plainScenario = StepFights.Mara();
        var talentScenario = StepFights.Mara(talents: [MacabreStratagemTalent.TalentId]);

        using var check = new Checks();
        check.False(plainScenario.TryCast<MacabreStratagem>().Succeeded);
        check.False(talentScenario.TryCast<FinalStratagem>().Succeeded);
        check.True(talentScenario.TryCast<MacabreStratagem>().Succeeded);
    }

    [Fact]
    public void Macabre_Stratagem_Gives_10_Seconds_Of_Matriarch_Macabre()
    {
        var fight = StepFights.Mara(talents: [MacabreStratagemTalent.TalentId]);

        fight.Cast<MacabreStratagem>();
        var end = fight.CompletedAt("Macabre Stratagem") + 10;

        using var check = new Checks(fight);
        check.True(fight.Has(MatriarchMacabre.Buff));
        check.Equal(0.0, fight.Haste(), 0.001);
        fight.WaitUntil(end - 0.1);
        check.True(fight.Has(MatriarchMacabre.Buff));
        fight.WaitUntil(end + 0.1);
        check.False(fight.Has(MatriarchMacabre.Buff));
    }

    [Fact]
    public void Macabre_Stratagem_Extends_Matriarch_Macabre_To_30_Seconds()
    {
        var fight = StepFights.Mara(talents: [MacabreStratagemTalent.TalentId]);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast<MatriarchMacabre>();
        var end = fight.CompletedAt("Matriarch Macabre") + 30;
        fight.Cast<MacabreStratagem>();

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.Has(MatriarchMacabre.Buff));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.Has(MatriarchMacabre.Buff));
    }

    [Fact]
    public void Matriarch_Macabre_Gives_30_Percent_Haste_And_20_Percent_Damage_For_20_Seconds()
    {
        var fight = StepFights.Mara().WithoutDamageSpread();

        using var check = new Checks(fight);
        check.False(fight.TryCast<MatriarchMacabre>().Succeeded);

        fight.Cast<SkitteringBlades>();
        var beforeDamage = fight.Damage<SkitteringBlades>()[0].Value;
        fight.Set(Hero.SpiritPoints, 100);
        fight.Cast<MatriarchMacabre>();
        var end = fight.CompletedAt("Matriarch Macabre") + 20;
        fight.Cast<SkitteringBlades>();
        var duringDamage = fight.Damage<SkitteringBlades>()[1].Value;

        check.Equal(0.3, fight.Haste(), 0.001);
        check.Ratio(1.2, duringDamage / beforeDamage);

        fight.WaitUntil(end - 0.1);
        check.True(fight.Has(MatriarchMacabre.Buff), "up until 20 seconds");
        fight.WaitUntil(end + 0.1);
        check.False(fight.Has(MatriarchMacabre.Buff), "gone after 20 seconds");
        check.Equal(0.0, fight.Haste(), 0.001);
        fight.Cast<SkitteringBlades>();
        var afterDamage = fight.Damage<SkitteringBlades>()[2].Value;
        check.Ratio(1.0, afterDamage / beforeDamage);
    }

    [Fact]
    public void Queens_Fang_Summons_Two_Clones_At_50_Percent()
    {
        var fight = StepFights.Mara().WithoutDamageSpread();
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast<MatriarchMacabre>();
        fight.Set(Mara.ComboPoints, 3);

        fight.Cast<QueensFang>();
        fight.Wait(2);
        var ownHits = fight.Damage<QueensFang>();
        var cloneHits = fight.Damage("Queen's Fang (shadowy clone)");

        using var check = new Checks(fight);
        check.Equal(1, ownHits.Count);
        check.Equal(2, cloneHits.Count);
        foreach (var clone in cloneHits) check.Ratio(0.5, clone.Value / ownHits[0].Value, what: "a clone hit over the cast's own");
    }

    [Fact]
    public void Arachnid_Assaults_Clones_Hit_Every_Enemy_At_50_Percent_With_The_Falloff()
    {
        StepDriver Assault(int enemies)
        {
            var fight = StepFights.Mara(enemies: enemies).WithoutDamageSpread();
            fight.Set(Hero.SpiritPoints, 100);

            fight.Cast<MatriarchMacabre>();
            fight.Set(Mara.ComboPoints, 3);

            fight.Cast<ArachnidAssault>();
            fight.Wait(2);
            return fight;
        }

        var eightEnemyHit = Assault(8).Damage<ArachnidAssault>()[0].Value;
        var tenEnemyScenario = Assault(10);
        var cloneHits = tenEnemyScenario.Damage("Arachnid Assault (shadowy clone)");

        using var check = new Checks(tenEnemyScenario);
        check.Equal(10, tenEnemyScenario.Damage<ArachnidAssault>().Count);
        check.Equal(20, cloneHits.Count);
        foreach (var clone in cloneHits)
            check.Ratio(0.5 * Math.Sqrt(8.0 / 10.0), clone.Value / eightEnemyHit, what: "a clone hit over a cast's hit on 8 enemies");
    }

    private static double FirstDamageOf(string effect, double haste)
    {
        var talents = effect switch
        {
            "Corrosive Spill" => new[] { CorrosiveSpill.TalentId },
            "Seething Burst" => new[] { SeethingBurst.TalentId },
            _ => Array.Empty<int>(),
        };
        var fight = StepFights.Mara(haste: haste, talents: talents).WithoutDamageSpread();
        fight.ForceProcs(key => key == CorrosiveSpill.ProcKey || key == SeethingBurst.ProcKey ? true : null);

        switch (effect)
        {
            case "Hemorrhage":
                fight.Set(Mara.ComboPoints, 1);
                fight.Cast<HemorrhagingStrike>();
                break;
            case "Caustic Poison":
                fight.Cast<BroodingShadows>();
                fight.Cast<StealthBackstab>();
                break;
            case "Seething Poison" or "Seething Burst":
                fight.Cast<BroodingShadows>();
                fight.Cast<WidowsBite>();
                break;
            case "Volatile Poison" or "Volatile Poison eruption":
                fight.Cast<BroodingShadows>();
                fight.Cast<StealthSkitteringBlades>();
                break;
            case "Corrosive Spill":
                fight.Set(Mara.ComboPoints, 3);
                fight.Cast<QueensFang>();
                break;
        }
        fight.Wait(10);

        return effect switch
        {
            "Volatile Poison" => fight.Ticks(VolatilePoison.EffectId)[0].Value,
            "Volatile Poison eruption" => fight.Ticks(VolatilePoison.EruptionEffectId)[0].Value,
            "Corrosive Spill" => fight.Ticks(CorrosiveSpill.DamageEffectId)[0].Value,
            _ => fight.Damage(effect).First().Value,
        };
    }

    [Theory]
    [InlineData("Hemorrhage", 0.4)]
    [InlineData("Caustic Poison", 0.4)]
    [InlineData("Seething Poison", 0.4)]
    [InlineData("Volatile Poison", 0.4)]
    [InlineData("Volatile Poison eruption", 0.4)]
    [InlineData("Corrosive Spill", 0.4)]
    [InlineData("Seething Burst", 0.4)]
    public void Creeping_Death_Raises_Poison_And_Bleed_Damage_By_Half_The_Haste(string effect, double haste)
    {
        AssertRatio(1 + 0.5 * haste, FirstDamageOf(effect, haste) / FirstDamageOf(effect, 0));
    }

    [Theory]
    [InlineData("Queen's Fang")]
    public void Creeping_Death_Leaves_Direct_Hits_Alone(string ability)
    {
        double Hit(double haste)
        {
            var fight = StepFights.Mara(haste: haste).WithoutDamageSpread();
            fight.Set(Mara.ComboPoints, 3);
            fight.Cast(ability);
            return fight.Damage(ability).First().Value;
        }

        AssertRatio(1.0, Hit(0.4) / Hit(0));
    }

    [Fact]
    public void Each_Backstab_Has_A_Flat_63_Percent_Chance_From_Behind_By_The_Facing_Of_1445_Logged_Hits()
    {
        var fight = StepFights.Mara();
        var procs = fight.ForceProcs(key => key == Backstab.FromBehindProcKey || key == StealthBackstab.StealthFromBehindProcKey ? false : null);

        fight.Cast<Backstab>();
        fight.Cast<Backstab>();
        fight.Cast<BroodingShadows>();
        fight.Cast<StealthBackstab>();

        Assert.Equal([0.63, 0.63], procs.ChancesOf(Backstab.FromBehindProcKey));
        Assert.Equal([0.63], procs.ChancesOf(StealthBackstab.StealthFromBehindProcKey));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Backstab_From_Behind_Deals_1_4_Times_One_From_The_Front_By_StrongerBehindAttackBuilder(bool stealth)
    {
        double HitOf(bool behind)
        {
            var fight = StepFights.Mara().WithoutDamageSpread();
            fight.ForceProcs(key => key == Backstab.FromBehindProcKey || key == StealthBackstab.StealthFromBehindProcKey ? behind : null);
            if (!stealth)
            {
                fight.Cast<Backstab>(crit: false);
                return fight.Damage<Backstab>().First().Value;
            }
            fight.Cast<BroodingShadows>();
            fight.Cast<StealthBackstab>(crit: false);
            return fight.Damage<StealthBackstab>().First().Value;
        }

        Assert.Equal(1.4, HitOf(behind: true) / HitOf(behind: false), 6);
    }

    [Fact]
    public void Attack_Misses_5_Percent_And_Is_Dodged_5_Percent_From_The_Front_By_An_Enemy_With_No_Cast()
    {
        var fight = StepFights.Mara();
        var procs = fight.ForceProcs(key => key == Attack.MissedProcKey || key == Attack.DodgedProcKey ? false : null);

        fight.Cast<Attack>();

        Assert.Equal([0.05], procs.ChancesOf(Attack.MissedProcKey));
        Assert.Equal(0.0185, Assert.Single(procs.ChancesOf(Attack.DodgedProcKey)), 9);
    }

    [Fact]
    public void An_Enemy_With_A_Cast_Dodges_No_Attack()
    {
        var fight = StepFights.Mara();
        var procs = fight.ForceProcs(key => key == Attack.MissedProcKey || key == Attack.DodgedProcKey ? false : null);

        fight.Enemy.BeginCast(fight.Context, "Test Cast", 5);
        fight.Cast<Attack>();

        Assert.Equal([0.0], procs.ChancesOf(Attack.DodgedProcKey));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Missed_Or_Dodged_Attack_Deals_0_Damage(bool missed)
    {
        var fight = StepFights.Mara();
        fight.ForceProcs(key => key == Attack.MissedProcKey ? missed : key == Attack.DodgedProcKey ? !missed : null);

        fight.Cast<Attack>();

        Assert.All(fight.Damage<Attack>(), hit => Assert.Equal(0.0, hit.Value));
    }
}
