using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Elarion;
using FellowshipSim.Core.Heroes.Elarion.Abilities;
using FellowshipSim.Core.Heroes.Elarion.Talents;

namespace FellowshipSim.Tests.Functional;

public class ElarionTalents
{
    private static double PlainMultishotArrow()
    {
        var fight = StepFights.Elarion().WithoutDamageSpread().WithMultishotCharges();

        fight.Cast<Multishot>();
        return fight.Damage<Multishot>().First().Value;
    }

    private static List<StepEvent> EmpoweredMultishotArrows(params int[] talents)
    {
        var fight = StepFights.Elarion(talents: talents).WithoutDamageSpread();

        fight.Cast<SkystridersSupremacy>();
        fight.Cast<Multishot>();
        return fight.Damage<Multishot>();
    }

    [Fact]
    public void Impending_Heartseeker_Raises_Each_Barrage_Arrow_By_10_Percent_Starting_With_The_Second()
    {
        var plainScenario = StepFights.Elarion().WithoutDamageSpread();

        plainScenario.Cast<HeartseekerBarrage>();
        var plainArrowDamage = plainScenario.Damage<HeartseekerBarrage>().First().Value;

        var impendingScenario = StepFights.Elarion().WithoutDamageSpread();
        impendingScenario.Apply(ImpendingHeartseeker.Buff);

        impendingScenario.Cast<HeartseekerBarrage>();
        var arrows = impendingScenario.Damage<HeartseekerBarrage>();

        using var check = new Checks(impendingScenario);
        check.Equal(10, arrows.Count);
        for (var k = 0; k < arrows.Count; k++) check.Ratio(1 + 0.1 * k, arrows[k].Value / plainArrowDamage, what: $"arrow {k + 1}");
        check.Ratio(14.5, arrows.Sum(arrow => arrow.Value) / plainArrowDamage);
    }

    [Fact]
    public void Impending_Heartseeker_Is_Used_Up_By_One_Barrage()
    {
        var fight = StepFights.Elarion().WithoutDamageSpread();
        fight.Apply(ImpendingHeartseeker.Buff);

        fight.Cast<HeartseekerBarrage>();

        using var check = new Checks(fight);
        check.False(fight.Has(ImpendingHeartseeker.Buff));

        fight.ResetCooldown<HeartseekerBarrage>();
        fight.Cast<HeartseekerBarrage>();
        var secondArrows = fight.Damage<HeartseekerBarrage>().Skip(10).ToList();
        check.Equal(10, secondArrows.Count);
        for (var i = 1; i < secondArrows.Count; i++) check.Ratio(1.0, secondArrows[i].Value / secondArrows[0].Value, what: $"arrow {i + 1}");
    }

    [Fact]
    public void The_Barrage_Resets_And_Impending_Heartseeker_Starts_At_The_Celestial_Shots_Cast()
    {
        var fight = StepFights.Elarion(talents: [ImpendingHeartseeker.TalentId]);
        fight.Cast<HeartseekerBarrage>();
        fight.Apply(CelestialShot.Impetus);

        fight.Cast<CelestialShot>();
        var cast = fight.CompletedAt("Celestial Shot");

        using var check = new Checks(fight);
        check.True(fight.IsReady<HeartseekerBarrage>());
        fight.WaitUntil(cast + 15.0 - 0.1);
        check.True(fight.Has(ImpendingHeartseeker.Buff));
        fight.WaitUntil(cast + 15.0 + 0.1);
        check.False(fight.Has(ImpendingHeartseeker.Buff));
    }

    [Theory]
    [InlineData("Focused Shot", 1)]
    [InlineData("Celestial Shot", 1)]
    [InlineData("Multishot", 1)]
    [InlineData("Heartseeker Barrage", 1)]
    [InlineData("Starfall Volley", 1)]
    [InlineData("Highwind Arrow", 0)]
    [InlineData("Shoot", 0)]
    [InlineData("Event Horizon", 0)]
    [InlineData("Skystrider's Grace", 0)]
    [InlineData("Skystrider's Supremacy", 0)]
    [InlineData("Lunarlight Mark", 0)]
    public void Resurgent_Winds_Rolls_On_The_5_Abilities_Its_Monitor_Waits_For(string ability, int rolls)
    {
        var fight = StepFights.Elarion(talents: [ResurgentWinds.TalentId]).WithMultishotCharges();
        var procs = fight.ForceProcs(key => key == ResurgentWinds.ProcKey ? false : null);
        fight.Set(Elarion.Focus, 100);
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast(ability);
        fight.Wait(3.0);

        Assert.Equal(rolls, procs.ChancesOf(ResurgentWinds.ProcKey).Count);
    }

    [Fact]
    public void Resurgent_Winds_5_Percent_Roll_Rises_With_Each_Miss_And_Starts_Again_At_A_Gain()
    {
        var fight = StepFights.Elarion(talents: [ResurgentWinds.TalentId]);
        var casts = 0;
        var procs = fight.ForceProcs(key => key == ResurgentWinds.ProcKey ? ++casts == 3 : null);

        for (var i = 0; i < 4; i++) fight.Cast<FocusedShot>();

        var chances = procs.ChancesOf(ResurgentWinds.ProcKey);
        double[] expected = [1 - 0.9960795, 1 - Math.Pow(0.9960795, 2), 1 - Math.Pow(0.9960795, 3), 1 - 0.9960795];
        Assert.Equal(expected, chances, (one, other) => Math.Abs(one - other) < 1e-6);
    }

    [Fact]
    public void Resurgent_Winds_Roll_Starts_Again_With_Each_Iteration()
    {
        var fight = StepFights.Elarion(talents: [ResurgentWinds.TalentId]);
        var procs = fight.ForceProcs(key => key == ResurgentWinds.ProcKey ? false : null);
        fight.Cast<FocusedShot>();
        fight.Cast<FocusedShot>();

        fight.Hero.ResetForIteration();
        fight.Cast<FocusedShot>();

        Assert.Equal(1 - 0.9960795, procs.ChancesOf(ResurgentWinds.ProcKey).Last(), 1e-6);
    }

    [Fact]
    public void Fusillade_Adds_20_Percent_Crit_Chance_To_Heartseeker_Barrage_Only()
    {
        var fight = StepFights.Elarion(crit: 0.15, talents: [Fusillade.TalentId]);

        fight.Cast<FocusedShot>();
        fight.Cast<HeartseekerBarrage>();

        using var check = new Checks(fight);
        check.Equal(0.15, fight.Damage<FocusedShot>().First().CritChance);
        check.Equal(0.35, fight.Damage<HeartseekerBarrage>().First().CritChance);
    }

    [Theory]
    [InlineData(false, 2, 0)]
    [InlineData(true, 1, 0)]
    [InlineData(true, 3, 1)]
    public void Piercing_Seekers_Makes_Each_Barrage_Arrow_Ricochet_To_1_More_Enemy(bool piercing, int enemies, int ricochetsPerArrow)
    {
        var fight = StepFights.Elarion(enemies: enemies, talents: piercing ? [PiercingSeekers.TalentId] : []);

        fight.Cast<HeartseekerBarrage>();
        fight.Wait(0.5);
        var hits = fight.Damage<HeartseekerBarrage>();
        var arrows = hits.Count(hit => hit.Target == fight.Enemy.Name);

        using var check = new Checks(fight);
        check.Equal(10, arrows);
        check.Equal(arrows * ricochetsPerArrow, hits.Count - arrows, what: "ricochets");
    }

    [Fact]
    public void Piercing_Seekers_Ricochets_Deal_70_Percent_Of_The_Arrow()
    {
        var fight = StepFights.Elarion(enemies: 2, talents: [PiercingSeekers.TalentId]).WithoutDamageSpread();

        fight.Cast<HeartseekerBarrage>();
        fight.Wait(0.5);
        var arrows = fight.Damage<HeartseekerBarrage>().Where(hit => hit.Target == fight.Enemy.Name).ToList();
        var ricochets = fight.Damage<HeartseekerBarrage>().Where(hit => hit.Target != fight.Enemy.Name).ToList();

        using var check = new Checks(fight);
        check.Equal(arrows.Count, ricochets.Count);
        for (var k = 0; k < ricochets.Count; k++) check.Ratio(0.7, ricochets[k].Value / arrows[k].Value, what: $"ricochet {k + 1}");
    }

    [Theory]
    [InlineData(true, 1 - 0.64523506)]
    public void Lunar_Fury_Doubles_Heartseeker_Barrages_Salvo_Chance_To_50_Percent(bool lunarFury, double chance)
    {
        var fight = StepFights.Elarion(talents: lunarFury ? [LunarFury.TalentId] : []);
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? false : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 1, on: fight.Enemy);

        fight.Cast<HeartseekerBarrage>();

        Assert.Equal(chance, procs.ChancesOf(LunarlightSalvo.ProcKey)[0], 1e-6);
    }

    [Fact]
    public void Lethal_Shots_Gives_Highwind_Arrow_A_40_Percent_Chance_Of_100_Percent_More_Crit_Chance()
    {
        var missScenario = StepFights.Elarion(talents: [LethalShots.TalentId]);
        var missProcs = missScenario.ForceProcs(key => key == LethalShots.ProcKey ? false : null);

        missScenario.Cast<HighwindArrow>();

        var procScenario = StepFights.Elarion(talents: [LethalShots.TalentId]);
        procScenario.ForceProcs(key => key == LethalShots.ProcKey ? true : null);

        procScenario.Cast<HighwindArrow>();

        using var check = new Checks(procScenario);
        check.Equal(1 - 0.7642751, missProcs.ChancesOf(LethalShots.ProcKey).Single(), 1e-6);
        check.Equal(0.0, missScenario.Damage<HighwindArrow>().First().CritChance);
        check.Equal(1.0, procScenario.Damage<HighwindArrow>().First().CritChance);
    }

    [Fact]
    public void Lethal_Shots_100_Percent_Crit_Chance_Is_The_Same_For_Each_Ricochet()
    {
        var fight = StepFights.Elarion(enemies: 3, talents: [LethalShots.TalentId]);
        fight.ForceProcs(key => key == LethalShots.ProcKey ? true : null);

        fight.Cast<HighwindArrow>();
        fight.Wait(1.0);

        Assert.Equal([1.0, 1.0, 1.0], fight.Damage<HighwindArrow>().Select(hit => hit.CritChance));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.2)]
    public void Highwind_Arrow_And_Its_Ricochets_Have_The_Casts_Damage_And_Crit_Bonuses_Once(double flightSeconds)
    {
        var plain = Arrow(1.0, 0.0);
        var boosted = Arrow(2.0, 0.3);

        using var check = new Checks();
        check.Equal(3, plain.Count);
        check.Equal(3, boosted.Count);
        for (var i = 0; i < 3; i++)
        {
            check.Ratio(2.0, boosted[i].Value / plain[i].Value, what: $"damage of hit {i + 1}");
            check.Equal(0.1, plain[i].CritChance, what: $"crit chance of hit {i + 1}");
            check.Equal(0.4, boosted[i].CritChance, what: $"crit chance of hit {i + 1} with the bonus");
        }

        IReadOnlyList<StepEvent> Arrow(double castDamage, double castCrit)
        {
            var fight = StepFights.Elarion(enemies: 3, crit: 0.1).WithoutDamageSpread();
            if (flightSeconds > 0) fight.Context.Outcomes = new LateHits(fight.Context.Outcomes, flightSeconds);
            fight.Hero.OnCastResolving += cast =>
            {
                cast.DamageMultiplier *= castDamage;
                cast.CritChance += castCrit;
            };
            fight.Cast<HighwindArrow>(crit: false);
            fight.Wait(2.0);
            return fight.Damage<HighwindArrow>().ToList();
        }
    }

    private sealed class LateHits(IOutcomeSource inner, double seconds) : OutcomeSourceDecorator(inner)
    {
        public override HitOutcome ResolveHit(in HitRequest hit, SimulationContext ctx) =>
            Inner.ResolveHit(hit, ctx) with { LandingDelay = SimTime.FromSeconds(seconds) };
    }

    [Fact]
    public void Lethal_Shots_40_Percent_Roll_Rises_With_Each_Miss_And_Starts_Again_At_A_Proc_And_With_Each_Fight()
    {
        var fight = StepFights.Elarion(talents: [LethalShots.TalentId]);
        var casts = 0;
        var procs = fight.ForceProcs(key => key == LethalShots.ProcKey ? ++casts == 3 : null);

        for (var i = 0; i < 5; i++) Arrow();
        fight.Hero.BeginFight(fight.Hero.SimContext!);
        Arrow();

        double[] expected = [1 - 0.7642751, 1 - Math.Pow(0.7642751, 2), 1 - Math.Pow(0.7642751, 3), 1 - 0.7642751, 1 - Math.Pow(0.7642751, 2), 1 - 0.7642751];
        Assert.Equal(expected, procs.ChancesOf(LethalShots.ProcKey), (one, other) => Math.Abs(one - other) < 1e-6);

        void Arrow()
        {
            fight.Wait(60.0);
            fight.Set(Elarion.Focus, 100);
            fight.Cast<HighwindArrow>();
        }
    }

    [Fact]
    public void Resurgent_Winds_Makes_The_Next_Highwind_Arrow_Deal_50_Percent_More()
    {
        var plainScenario = StepFights.Elarion().WithoutDamageSpread();

        plainScenario.Cast<HighwindArrow>();
        plainScenario.Wait(1.0);
        var plainArrowDamage = plainScenario.Damage<HighwindArrow>().Single().Value;

        var windsScenario = StepFights.Elarion(talents: [ResurgentWinds.TalentId]).WithoutDamageSpread();
        windsScenario.ForceProcs(key => key == ResurgentWinds.ProcKey ? false : null);
        windsScenario.Apply(ResurgentWinds.Buff);

        windsScenario.Cast<HighwindArrow>();
        windsScenario.Cast<HighwindArrow>();
        windsScenario.Wait(1.0);
        var windsArrows = windsScenario.Damage<HighwindArrow>();

        using var check = new Checks(windsScenario);
        check.Equal(2, windsArrows.Count);
        check.Ratio(1.5, windsArrows[0].Value / plainArrowDamage);
        check.Ratio(1.0, windsArrows[1].Value / plainArrowDamage);
    }

    [Fact]
    public void Final_Crescendo_Makes_Every_3rd_Highwind_Arrow_Deal_Double_And_Strike_9_Enemies()
    {
        var fight = StepFights.Elarion(enemies: 10, talents: [FinalCrescendo.TalentId]).WithoutDamageSpread();
        var hitsPerCast = new List<int>();

        for (var i = 0; i < 3; i++)
        {
            var before = fight.Damage<HighwindArrow>().Count;
            fight.Cast<HighwindArrow>();
            fight.Wait(1.0);
            hitsPerCast.Add(fight.Damage<HighwindArrow>().Count - before);
        }
        var hits = fight.Damage<HighwindArrow>();

        using var check = new Checks(fight);
        check.Equal(3, hitsPerCast[0]);
        check.Equal(3, hitsPerCast[1]);
        check.Equal(9, hitsPerCast[2]);
        check.Ratio(2.0, hits[6].Value / hits[0].Value);
        for (var i = 7; i < hits.Count; i++) check.Ratio(0.5, hits[i].Value / hits[6].Value, what: $"ricochet {i - 6} of the empowered arrow");
    }

    [Fact]
    public void Final_Crescendo_Starts_Again_After_The_Empowered_Arrow()
    {
        var fight = StepFights.Elarion(talents: [FinalCrescendo.TalentId]);

        using var check = new Checks(fight);
        for (var i = 0; i < 3; i++)
        {
            check.Equal(i, fight.Stacks(FinalCrescendo.Buff), what: $"stacks before cast {i + 1}");
            fight.Cast<HighwindArrow>();
        }
        check.Equal(0, fight.Stacks(FinalCrescendo.Buff));
    }

    [Fact]
    public void Resurgent_Winds_And_Final_Crescendo_Multiply()
    {
        var plainScenario = StepFights.Elarion().WithoutDamageSpread();

        plainScenario.Cast<HighwindArrow>();
        plainScenario.Wait(1.0);
        var plainArrowDamage = plainScenario.Damage<HighwindArrow>().Single().Value;

        var bothScenario = StepFights.Elarion(talents: [ResurgentWinds.TalentId, FinalCrescendo.TalentId]).WithoutDamageSpread();
        bothScenario.ForceProcs(key => key == ResurgentWinds.ProcKey ? false : null);

        bothScenario.Cast<HighwindArrow>();
        bothScenario.Cast<HighwindArrow>();
        bothScenario.Apply(ResurgentWinds.Buff);
        bothScenario.Cast<HighwindArrow>();
        bothScenario.Wait(1.0);
        var bothArrowDamage = bothScenario.Damage<HighwindArrow>().Last().Value;

        AssertRatio(3.0, bothArrowDamage / plainArrowDamage);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 0)]
    public void Strikers_Aim_Gives_2_Percent_Expertise_Per_Ricochet_That_Finds_No_Enemy(int enemies, int stacks)
    {
        var fight = StepFights.Elarion(enemies: enemies, talents: [StrikersAim.TalentId]);
        var expertiseBefore = fight.Expertise();

        fight.Cast<HighwindArrow>();
        fight.Wait(0.5);

        using var check = new Checks(fight);
        check.Equal(stacks, fight.Stacks(StrikersAim.Buff));
        check.Equal(0.02 * stacks, fight.Expertise() - expertiseBefore);
    }

    [Fact]
    public void Strikers_Aim_Gives_A_Stack_For_Each_Of_Final_Crescendos_8_Ricochets()
    {
        var fight = StepFights.Elarion(talents: [StrikersAim.TalentId, FinalCrescendo.TalentId]);
        fight.Apply(FinalCrescendo.Buff, stacks: 2);
        var expertiseBefore = fight.Expertise();

        fight.Cast<HighwindArrow>();
        fight.Wait(0.5);

        using var check = new Checks(fight);
        check.Equal(8, fight.Stacks(StrikersAim.Buff));
        check.Equal(0.16, fight.Expertise() - expertiseBefore);
    }

    [Fact]
    public void Strikers_Aim_Loses_1_Stack_Every_2_Seconds()
    {
        var fight = StepFights.Elarion(talents: [StrikersAim.TalentId]);

        fight.Cast<HighwindArrow>();
        fight.Wait(0.5);
        var gained = fight.Damage<HighwindArrow>().Single().Time.TotalSeconds;

        using var check = new Checks(fight);
        fight.WaitUntil(gained + 2.0 - 0.1);
        check.Equal(2, fight.Stacks(StrikersAim.Buff));
        fight.WaitUntil(gained + 2.0 + 0.1);
        check.Equal(1, fight.Stacks(StrikersAim.Buff));
        fight.WaitUntil(gained + 4.0 - 0.1);
        check.Equal(1, fight.Stacks(StrikersAim.Buff));
        fight.WaitUntil(gained + 4.0 + 0.1);
        check.Equal(0, fight.Stacks(StrikersAim.Buff));
    }

    [Fact]
    public void Strikers_Aim_Is_Reapplied_When_The_Missed_Ricochets_Equal_The_Stacks()
    {
        var fight = StepFights.Elarion(haste: 0.5, talents: [StrikersAim.TalentId]);

        fight.Cast<HighwindArrow>();
        fight.Cast<HighwindArrow>();
        fight.Wait(0.5);
        var arrows = fight.Damage<HighwindArrow>();
        var firstGained = arrows[0].Time.TotalSeconds;
        var secondGained = arrows[1].Time.TotalSeconds;

        using var check = new Checks(fight);
        check.True(secondGained < firstGained + 2.0, "the second arrow lands before a stack goes");
        fight.WaitUntil(secondGained + 2.0 - 0.1);
        check.Equal(2, fight.Stacks(StrikersAim.Buff));
        fight.WaitUntil(secondGained + 2.0 + 0.1);
        check.Equal(1, fight.Stacks(StrikersAim.Buff));
    }

    [Fact]
    public void Strikers_Aim_Is_Not_Reapplied_When_Fewer_Ricochets_Miss_Than_The_Stacks_Held()
    {
        var fight = StepFights.Elarion(haste: 0.5, talents: [StrikersAim.TalentId, FinalCrescendo.TalentId]);
        fight.Apply(FinalCrescendo.Buff, stacks: 2);

        fight.Cast<HighwindArrow>();
        fight.Cast<HighwindArrow>();
        fight.Wait(0.1);
        var firstGained = fight.Damage<HighwindArrow>()[0].Time.TotalSeconds;

        using var check = new Checks(fight);
        check.Equal(8, fight.Stacks(StrikersAim.Buff));
        fight.WaitUntil(firstGained + 2.0 + 0.1);
        check.Equal(7, fight.Stacks(StrikersAim.Buff));
    }

    [Fact]
    public void Strikers_Aim_Is_Reapplied_When_The_Missed_Ricochets_Exceed_The_Stacks()
    {
        var fight = StepFights.Elarion(haste: 0.5, talents: [StrikersAim.TalentId]);

        fight.Cast<HighwindArrow>();
        fight.WaitUntil(fight.Damage<HighwindArrow>().Single().Time.TotalSeconds + 2.1);
        fight.Cast<HighwindArrow>();
        fight.Wait(0.5);
        var secondGained = fight.Damage<HighwindArrow>()[1].Time.TotalSeconds;

        using var check = new Checks(fight);
        check.Equal(2, fight.Stacks(StrikersAim.Buff));
        fight.WaitUntil(secondGained + 2.0 - 0.1);
        check.Equal(2, fight.Stacks(StrikersAim.Buff));
        fight.WaitUntil(secondGained + 2.0 + 0.1);
        check.Equal(1, fight.Stacks(StrikersAim.Buff));
    }

    [Fact]
    public void Fervent_Supremacy_Gives_4_Empowered_Multishots_One_Used_By_Each()
    {
        var fight = StepFights.Elarion(talents: [FerventSupremacy.TalentId]);

        fight.Cast<SkystridersSupremacy>();

        using var check = new Checks(fight);
        check.Equal(4, fight.Stacks(FerventSupremacy.Buff));
        foreach (var left in new[] { 3, 2, 1, 0 })
        {
            fight.Cast<Multishot>();
            check.Equal(left, fight.Stacks(FerventSupremacy.Buff), what: $"charges after a Multishot, {left} expected");
        }
    }

    [Fact]
    public void Fervent_Supremacy_Makes_Multishot_Deal_50_Percent_More()
    {
        var plainArrowDamage = PlainMultishotArrow();
        var ferventArrows = EmpoweredMultishotArrows(FerventSupremacy.TalentId);

        using var check = new Checks();
        check.Equal(3, ferventArrows.Count);
        for (var k = 0; k < ferventArrows.Count; k++) check.Ratio(1.5, ferventArrows[k].Value / plainArrowDamage, what: $"arrow {k + 1}");
    }

    [Theory]
    [InlineData(false, 1.2)]
    [InlineData(true, 1.8)]
    public void Focused_Expanse_Makes_Empowered_Multishots_Deal_20_Percent_More(bool fervent, double ratio)
    {
        int[] talents = fervent ? [FocusedExpanse.TalentId, FerventSupremacy.TalentId] : [FocusedExpanse.TalentId];

        var plainArrowDamage = PlainMultishotArrow();
        var empoweredArrows = EmpoweredMultishotArrows(talents);

        using var check = new Checks();
        check.Equal(3, empoweredArrows.Count);
        for (var k = 0; k < empoweredArrows.Count; k++) check.Ratio(ratio, empoweredArrows[k].Value / plainArrowDamage, what: $"arrow {k + 1}");
    }

    [Fact]
    public void Focused_Expanse_20_Percent_Roll_Rises_With_Each_Miss_And_Starts_Again_At_A_Gain_And_With_Each_Fight()
    {
        var fight = StepFights.Elarion(talents: [FocusedExpanse.TalentId]);
        var casts = 0;
        var procs = fight.ForceProcs(key => key == FocusedExpanse.ProcKey ? ++casts == 3 : null);

        for (var i = 0; i < 5; i++) fight.Cast<FocusedShot>();
        fight.Hero.BeginFight(fight.Hero.SimContext!);
        fight.Cast<FocusedShot>();

        double[] expected = [1 - 0.9381754, 1 - Math.Pow(0.9381754, 2), 1 - Math.Pow(0.9381754, 3), 1 - 0.9381754, 1 - Math.Pow(0.9381754, 2), 1 - 0.9381754];
        Assert.Equal(expected, procs.ChancesOf(FocusedExpanse.ProcKey), (one, other) => Math.Abs(one - other) < 1e-6);
    }

    [Theory]
    [InlineData(true)]
    public void A_Supremacy_Empowers_A_Multishot_Before_A_Focused_Expanse_Charge(bool fervent)
    {
        int[] talents = fervent ? [FocusedExpanse.TalentId, FerventSupremacy.TalentId] : [FocusedExpanse.TalentId];
        var fight = StepFights.Elarion(talents: talents);
        fight.Apply(FocusedExpanse.Buff);
        fight.Cast<SkystridersSupremacy>();

        using var check = new Checks(fight);
        for (var i = 0; i < (fervent ? 4 : 1); i++)
        {
            fight.Cast<Multishot>();
            check.Equal(1, fight.Stacks(FocusedExpanse.Buff), what: $"Focused Expanse charges after Multishot {i + 1}");
        }
        check.Equal(fervent ? 0 : 1, fight.Stacks(fervent ? FerventSupremacy.Buff : SkystridersSupremacy.Buff), what: "Supremacy stacks left");

        if (!fervent) return;
        fight.Cast<Multishot>();
        check.Equal(0, fight.Stacks(FocusedExpanse.Buff), what: "Focused Expanse charges after the fifth Multishot");
    }

    [Theory]
    [InlineData("Focused Shot")]
    [InlineData("Celestial Shot")]
    public void Deadly_Focus_Doubles_Focused_Shot_And_Celestial_Shot_Damage(string shot)
    {
        AssertRatio(2.0, ShotDamage(DeadlyFocus.TalentId) / ShotDamage());

        double ShotDamage(params int[] talents)
        {
            var fight = StepFights.Elarion(talents: talents).WithoutDamageSpread();

            fight.Cast(shot);
            return fight.Damage(shot).Single().Value;
        }
    }

    [Fact]
    public void Lunarlight_Affinity_Adds_20_Percent_Crit_Chance_To_Lunarlight_Salvo()
    {
        var fight = StepFights.Elarion(crit: 0.15, talents: [LunarlightAffinity.TalentId]);
        fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? true : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 3, on: fight.Enemy);

        fight.Cast<FocusedShot>();

        Assert.Equal(0.35, fight.Damage("Lunarlight Salvo").First().CritChance, 1e-9);
    }

    [Theory]
    [InlineData(false, 0.15)]
    [InlineData(true, 0.35)]
    public void Lunarlight_Affinity_Adds_20_Percent_Crit_Chance_To_Erupt(bool affinity, double critChance)
    {
        var fight = StepFights.Elarion(enemies: 3, crit: 0.15, talents: affinity ? [LunarlightAffinity.TalentId] : []);
        fight.ForceProcs(key => key == LunarlightSalvo.ProcKey || key == LunarlightSalvo.EruptProcKey ? true : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 3, on: fight.Enemy);

        fight.Cast<HeartseekerBarrage>();

        Assert.Equal(critChance, fight.Damage(LunarlightSalvo.EruptName).First().CritChance, 1e-9);
    }

    [Fact]
    public void Lunarlight_Affinity_Starfall_Volley_Salvos_Do_Not_Take_A_Stack()
    {
        var fight = StepFights.Elarion(talents: [LunarlightAffinity.TalentId]);
        fight.ForceProcs(key => key == LunarlightSalvo.KeptMarkProcKey ? true : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 1, on: fight.Enemy);

        fight.Cast<StarfallVolley>();
        fight.Wait(10.0);

        using var check = new Checks(fight);
        check.True(fight.Damage("Lunarlight Salvo").Count > 1);
        check.Equal(1, fight.Stacks(LunarlightMark.Debuff, on: fight.Enemy));
    }

    [Theory]
    [InlineData(0.29, 0.35)]
    [InlineData(0.31, 0.15)]
    public void Last_Lights_Adds_20_Percent_Crit_Chance_Below_30_Percent_Health(double health, double critChance)
    {
        var fight = StepFights.Elarion(crit: 0.15, talents: [LastLights.TalentId]);
        fight.SetHealth(health);

        fight.Cast<FocusedShot>();

        Assert.Equal(critChance, fight.Damage<FocusedShot>().First().CritChance, 1e-9);
    }
}
