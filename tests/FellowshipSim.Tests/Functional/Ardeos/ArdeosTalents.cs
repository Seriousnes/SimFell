using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Ardeos;
using FellowshipSim.Core.Heroes.Ardeos.Abilities;
using FellowshipSim.Core.Heroes.Ardeos.Talents;

namespace FellowshipSim.Tests.Functional;

public class ArdeosTalents
{
    [Theory]
    [InlineData(true, 0.2)]
    public void Spamming_Searing_Blaze_Ticks_Every_2_Hasted_Seconds_With_Or_Without_Agonizing_Blaze(bool agonizingBlaze, double haste)
    {
        var fight = StepFights.Ardeos(haste: haste, talents: agonizingBlaze ? [AgonizingBlaze.TalentId] : null);

        for (var i = 0; i < 59; i++) fight.Cast<SearingBlaze>();

        Assert.Equal((int)Math.Floor(fight.Seconds() / 2 * (1 + haste)), fight.Ticks(agonizingBlaze ? 1819 : 1820).Count);
    }

    [Theory]
    [InlineData(false, 0.2)]
    [InlineData(true, 0.2)]
    public void Apocalyptic_Surge_Takes_1_5_Seconds_Off_Apocalypse_Cast(bool apocalypticSurge, double haste)
    {
        var fight = StepFights.Ardeos(haste: haste, talents: apocalypticSurge ? [ApocalypticSurge.TalentId] : null);

        fight.Cast<Apocalypse>();

        AssertSeconds((apocalypticSurge ? 1.5 : 3.0) / (1 + haste), fight.LastCastDuration("Apocalypse"));
    }

    [Fact]
    public void Apocalyptic_Surge_Gives_2_Stacks_For_18_Seconds()
    {
        var fight = StepFights.Ardeos(talents: [ApocalypticSurge.TalentId]);

        fight.Cast<Apocalypse>();
        var end = fight.CompletedAt("Apocalypse") + 18.0;

        Assert.Equal(2, fight.Stacks(ApocalypticSurge.Buff));
        fight.WaitUntil(end - 0.1);
        Assert.Equal(2, fight.Stacks(ApocalypticSurge.Buff));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.Has(ApocalypticSurge.Buff));
    }

    [Fact]
    public void Apocalyptic_Surge_Stacks_Up_To_4()
    {
        var fight = StepFights.Ardeos(talents: [ApocalypticSurge.TalentId]);

        fight.Cast<Apocalypse>();
        fight.ResetCooldown<Apocalypse>();
        fight.Cast<Apocalypse>();

        using var check = new Checks(fight);
        check.Equal(4, fight.Stacks(ApocalypticSurge.Buff));
        fight.ResetCooldown<Apocalypse>();
        fight.Cast<Apocalypse>();
        check.Equal(4, fight.Stacks(ApocalypticSurge.Buff));
    }

    [Fact]
    public void Apocalyptic_Surge_Makes_The_Next_Detonate_Free_For_A_Stack()
    {
        var fight = StepFights.Ardeos(talents: [ApocalypticSurge.TalentId]);
        var procs = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? false : null);

        fight.Cast<Apocalypse>();
        fight.Set(Ardeos.Cinders, 0);
        var refundRollsBefore = procs.ChancesOf(Hero.SpiritRefundProc).Count;

        fight.Cast<Detonate>();

        using var check = new Checks(fight);
        check.Equal(1, fight.Stacks(ApocalypticSurge.Buff));
        check.Equal(0, fight.Spends("Cinders").Count);
        check.Equal(refundRollsBefore, procs.ChancesOf(Hero.SpiritRefundProc).Count, what: "Spirit Refund rolls of the free Detonate");

        fight.Remove(ApocalypticSurge.Buff);
        fight.Set(Ardeos.Cinders, 100);
        fight.Cast<Detonate>();
        check.Equal(refundRollsBefore + 1, procs.ChancesOf(Hero.SpiritRefundProc).Count, what: "Spirit Refund rolls once a Detonate spends");
    }

    [Theory]
    [InlineData(false, 200.0)]
    [InlineData(true, 400.0)]
    public void Burning_Initiative_Starts_The_Fight_With_2_Burning_Embers(bool burningInitiative, double cinders)
    {
        var fight = StepFights.Ardeos(talents: burningInitiative ? [BurningInitiative.TalentId] : null);

        Assert.Equal(cinders, fight.Amount(Ardeos.Cinders));
    }

    [Fact]
    public void Burning_Initiative_Gives_No_Spirit_Points()
    {
        var plainScenario = StepFights.Ardeos();
        var burningInitiativeScenario = StepFights.Ardeos(talents: [BurningInitiative.TalentId]);

        Assert.Equal(plainScenario.Amount(Hero.SpiritPoints), burningInitiativeScenario.Amount(Hero.SpiritPoints));
    }

    [Fact]
    public void Cascading_Inferno_Gives_A_Stack_For_Each_Detonate_Up_To_12()
    {
        var fight = StepFights.Ardeos(talents: [CascadingInferno.TalentId]);

        fight.Cast<SearingBlaze>();

        using var check = new Checks(fight);
        for (var cast = 1; cast <= 13; cast++)
        {
            fight.Set(Ardeos.Cinders, 100);
            fight.Cast<Detonate>();
            check.Equal(Math.Min(cast, 12), fight.Stacks(CascadingInferno.Buff), what: $"stacks after Detonate {cast}");
        }
    }

    [Theory]
    [InlineData(3, 1.5)]
    [InlineData(4, 0.0)]
    public void Cascading_Inferno_Makes_Infernal_Wave_Instant_At_4_Stacks(int stacks, double castTime)
    {
        var fight = StepFights.Ardeos(talents: [CascadingInferno.TalentId]);
        fight.Apply(CascadingInferno.Buff, stacks: stacks);

        fight.Cast<InfernalWave>();

        AssertSeconds(castTime, fight.LastCastDuration("Infernal Wave"));
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(7, 3)]
    public void Cascading_Inferno_Instant_Infernal_Wave_Takes_4_Stacks(int stacks, int stacksLeft)
    {
        var fight = StepFights.Ardeos(talents: [CascadingInferno.TalentId]);
        fight.Apply(CascadingInferno.Buff, stacks: stacks);

        fight.Cast<InfernalWave>();

        Assert.Equal(stacksLeft, fight.Stacks(CascadingInferno.Buff));
    }

    [Theory]
    [InlineData(3, 0.0)]
    [InlineData(4, 1.0)]
    public void Cascading_Inferno_Gives_Infernal_Wave_100_Percent_Crit_Chance_At_4_Stacks(int stacks, double critChance)
    {
        var fight = StepFights.Ardeos(talents: [CascadingInferno.TalentId]);
        fight.Apply(CascadingInferno.Buff, stacks: stacks);

        fight.Cast<InfernalWave>();
        fight.Wait(1.0);

        Assert.Equal(critChance, fight.Damage<InfernalWave>().Single().CritChance, 6);
    }

    [Theory]
    [InlineData(3, 40.0)]
    [InlineData(4, 80.0)]
    public void Cascading_Inferno_Doubles_Infernal_Wave_Cinders_At_4_Stacks(int stacks, double cinders)
    {
        var fight = StepFights.Ardeos(talents: [CascadingInferno.TalentId]);
        fight.Apply(CascadingInferno.Buff, stacks: stacks);

        fight.Cast<InfernalWave>();

        Assert.Equal(cinders, fight.Gains("Cinders").Single().Value, 6);
    }

    [Fact]
    public void Crash_And_Burn_Takes_Fire_Ball_Recharge_Down_In_A_Step_At_Each_Searing_Blaze_Tick()
    {
        var fight = StepFights.Ardeos(enemies: 4, talents: [CrashAndBurn.TalentId]);

        fight.Cast<Apocalypse>();
        var applied = fight.CompletedAt("Apocalypse");
        fight.Cast<FireBall>();

        using var check = new Checks(fight);
        var previousAfter = fight.RechargeRemaining<FireBall>();
        var previousTime = fight.Seconds();
        for (var tick = 1; tick <= 4; tick++)
        {
            var tickTime = applied + 2.0 * tick;
            fight.WaitUntil(tickTime - 0.05);
            var before = fight.RechargeRemaining<FireBall>();
            fight.WaitUntil(tickTime + 0.05);
            var after = fight.RechargeRemaining<FireBall>();

            check.Seconds(previousAfter - (fight.Seconds() - 0.1 - previousTime), before, what: $"nothing but time passing before tick {tick}");
            check.Seconds(before - (4 * 0.05 + 0.1), after, what: $"step at tick {tick}: 4 x 0.05s, and the 0.1s that passed");
            previousAfter = after;
            previousTime = fight.Seconds();
        }
    }

    [Theory]
    [InlineData("Searing Blaze", 30.0)]
    [InlineData("Engulfing Flames", 9.0)]
    public void Slow_Burn_Extends_An_Effect_Past_Its_Full_Duration(string effect, double duration)
    {
        var fight = StepFights.Ardeos(talents: [SlowBurn.TalentId]);

        fight.Cast<FireBall>();
        fight.Wait(1.0);
        var landed = fight.DirectHits<FireBall>().Single().Time.TotalSeconds;
        fight.WaitUntil(landed + 2.1);

        fight.Cast(effect);
        var end = fight.CompletedAt(effect) + duration + 0.5 * 5;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.HasDebuff(effect));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.HasDebuff(effect));
    }

    [Fact]
    public void Slow_Burn_Extends_By_The_Full_Half_Second_On_A_Partial_Fire_Ball_Tick()
    {
        var fight = StepFights.Ardeos(talents: [SlowBurn.TalentId]).WithoutDamageSpread();

        fight.Cast<SearingBlaze>();

        fight.Cast<FireBall>();
        fight.Cast<FireBall>();
        fight.Wait(16);

        var burnTicks = fight.Ticks(FireBallDot.EffectId);
        var end = fight.CompletedAt("Searing Blaze") + 30.0 + 0.5 * burnTicks.Count;

        Assert.Equal(7, burnTicks.Count);
        Assert.True(burnTicks[^1].Value < burnTicks[0].Value);
        fight.WaitUntil(end - 0.05);
        Assert.True(fight.HasDebuff("Searing Blaze"));
        fight.WaitUntil(end + 0.05);
        Assert.False(fight.HasDebuff("Searing Blaze"));
    }

    [Theory]
    [InlineData(false, 0.0)]
    [InlineData(true, 0.2)]
    public void Firestarter_Adds_20_Percent_Crit_Chance_To_Every_Dot_From_A_Zero_Baseline_For_Those_Of_An_Impact(bool firestarter, double added)
    {
        int[] talents = firestarter ? [CracklingInferno.TalentId, Firestarter.TalentId] : [CracklingInferno.TalentId];
        var fight = StepFights.Ardeos(talents: talents, crit: 0.35, legendaries: [Explosivo.ChestItemId]).WithoutDamageSpread();
        var heroCrit = fight.Hero.CritChanceAgainst(fight.Enemy, fight.Now);

        fight.Cast<SearingBlaze>();
        fight.Cast<EngulfingFlames>();
        fight.Cast<InfernalWave>(crit: true);
        fight.Cast<Apocalypse>();
        fight.Cast<FireBall>();
        fight.HitWith(fight.Ability<FireFrogs>().Attack, fight.Enemy);
        fight.Wait(15);

        using var check = new Checks(fight);
        Assert.True(heroCrit > 0.3);
        void TicksHave(double expected, int effectId, string what)
        {
            var ticks = fight.Ticks(effectId);
            check.True(ticks.Count > 0, $"{what} has ticks");
            foreach (var tick in ticks) check.Equal(expected, tick.CritChance, what: $"crit chance of a {what} tick");
        }
        TicksHave(heroCrit + added, SearingBlazeDot.EffectId, "Searing Blaze");
        TicksHave(heroCrit + added, EngulfingFlamesDot.EffectId, "Engulfing Flames");
        TicksHave(added, FireBallDot.EffectId, "Fire Ball");
        TicksHave(added, FireFrogsDot.EffectId, "Fire Frogs");
        TicksHave(added, Explosivo.DamageEffectId, "Explosivo");
        TicksHave(added, CracklingInferno.EffectId, "Crackling Inferno");
    }

    [Theory]
    [InlineData(true, true)]
    public void Firestarter_And_Spontaneous_Combustion_Do_Not_Change_Detonate_Damage(bool firestarter, bool spontaneousCombustion)
    {
        List<StepEvent> DetonateHits(params int[] talents)
        {
            var fight = StepFights.Ardeos(talents: talents).WithoutDamageSpread();
            fight.ForceProcs(key => key == SpontaneousCombustion.SearingBlazeProcKey || key == SpontaneousCombustion.EngulfingFlamesProcKey
                ? false : null);

            fight.Cast<SearingBlaze>();
            fight.Cast<EngulfingFlames>();
            fight.Cast<FireBall>();
            fight.Wait(1.0);
            fight.Set(Ardeos.Cinders, 100);

            fight.Cast<Detonate>(crit: false);
            fight.Wait(2);

            return fight.Damage<Detonate>();
        }

        var talents = new List<int>();
        if (firestarter) talents.Add(Firestarter.TalentId);
        if (spontaneousCombustion) talents.Add(SpontaneousCombustion.TalentId);
        var plainHits = DetonateHits();
        var talentHits = DetonateHits([.. talents]);

        using var check = new Checks();
        check.Equal(3, talentHits.Count);
        for (var i = 0; i < Math.Min(plainHits.Count, talentHits.Count); i++)
        {
            check.Ratio(1.0, talentHits[i].Value / plainHits[i].Value, what: $"hit {i + 1}");
            check.Equal(plainHits[i].CritChance, talentHits[i].CritChance, what: $"crit chance of hit {i + 1}");
        }
    }

    [Fact]
    public void Flare_Up_Deals_50_Percent_Of_The_Wave_Hit_To_Enemies_With_Searing_Blaze()
    {
        var fight = StepFights.Ardeos(enemies: 4, talents: [FlareUp.TalentId]).WithoutDamageSpread();
        var enemies = fight.Enemies();

        fight.Cast<SearingBlaze>(target: enemies[1]);
        fight.Cast<SearingBlaze>(target: enemies[2]);

        fight.Cast<InfernalWave>(target: enemies[0]);
        fight.Wait(1.0);
        var waveDamage = fight.Damage<InfernalWave>().Single().Value;
        var flares = fight.Damage("Flare Up");

        using var check = new Checks(fight);
        check.Equal(2, flares.Count);
        check.True(flares.Select(flare => flare.Target).Order().SequenceEqual([enemies[1].Name, enemies[2].Name]));
        foreach (var flare in flares) check.Ratio(0.5, flare.Value / waveDamage, what: flare.Target ?? "no target");
    }

    [Theory]
    [InlineData(3)]
    [InlineData(8)]
    public void Flare_Up_Falls_Off_Past_3_Enemies(int burning)
    {
        var fight = StepFights.Ardeos(enemies: burning + 1, talents: [FlareUp.TalentId]).WithoutDamageSpread();
        var enemies = fight.Enemies();

        for (var i = 1; i <= burning; i++) fight.Cast<SearingBlaze>(target: enemies[i]);

        fight.Cast<InfernalWave>(target: enemies[0]);
        fight.Wait(1.0);
        var waveDamage = fight.Damage<InfernalWave>().Single().Value;
        var flares = fight.Damage("Flare Up");
        var share = 0.5 * (burning > 3 ? Math.Sqrt(3.0 / burning) : 1.0);

        using var check = new Checks(fight);
        check.Equal(burning, flares.Count);
        foreach (var flare in flares) check.Ratio(share, flare.Value / waveDamage, what: flare.Target ?? "no target");
    }

    [Fact]
    public void Flare_Up_Counts_The_Waves_Burning_Target_In_The_Falloff()
    {
        var fight = StepFights.Ardeos(enemies: 4, talents: [FlareUp.TalentId]).WithoutDamageSpread();
        var enemies = fight.Enemies();

        foreach (var enemy in enemies) fight.Cast<SearingBlaze>(target: enemy);

        fight.Cast<InfernalWave>(target: enemies[0]);
        fight.Wait(1.0);
        var waveDamage = fight.Damage<InfernalWave>().Single().Value;
        var flares = fight.Damage("Flare Up");

        using var check = new Checks(fight);
        check.Equal(4, flares.Count);
        check.Equal(4, flares.Select(flare => flare.Target).Distinct().Count(), what: "enemies flaring up");
        foreach (var flare in flares) check.Ratio(0.5 * Math.Sqrt(3.0 / 4), flare.Value / waveDamage, what: flare.Target ?? "no target");
    }

    [Theory]
    [InlineData(true, 7)]
    public void Frog_Squad_Conjures_2_More_Frogs(bool frogSquad, int frogs)
    {
        var fight = StepFights.Ardeos(talents: frogSquad ? [FrogSquad.TalentId] : null);
        var procs = fight.ForceProcs(_ => null);

        fight.Cast<FireFrogs>();

        Assert.Equal(frogs, procs.ChancesOf(FireFrogs.ConjuredProcKey).Count);
    }

    [Theory]
    [InlineData(true, 7 * 4)]
    public void Frog_Squad_Makes_Every_Frog_Leap_One_More_Time(bool frogSquad, int hits)
    {
        var fight = StepFights.Ardeos(talents: frogSquad ? [FrogSquad.TalentId] : null);

        fight.Cast<FireFrogs>();
        fight.Wait(10);

        Assert.Equal(hits, fight.Ticks(FireFrogAttack.DamageEffectId).Count);
    }

    [Fact]
    public void Frog_Squad_Makes_Frog_Hits_Deal_20_Percent_More()
    {
        double FirstFrogHit(params int[] talents)
        {
            var fight = StepFights.Ardeos(talents: talents).WithoutDamageSpread();

            fight.Cast<FireFrogs>();
            fight.Wait(10);

            return fight.Ticks(FireFrogAttack.DamageEffectId)[0].Value;
        }

        AssertRatio(1.2, FirstFrogHit(FrogSquad.TalentId) / FirstFrogHit());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Frogs_Burn_Deals_100_Percent_Of_The_Hit_With_Or_Without_Frog_Squad(bool frogSquad)
    {
        var fight = StepFights.Ardeos(talents: frogSquad ? [FrogSquad.TalentId] : null).WithoutDamageSpread();

        fight.HitWith(fight.Ability<FireFrogs>().Attack, fight.Enemy);
        fight.Wait(30);
        var hit = fight.Ticks(FireFrogAttack.DamageEffectId).Single().Value;
        var burn = fight.Ticks(FireFrogsDot.EffectId).Sum(tick => tick.Value);

        AssertRatio(1.0, burn / hit);
    }

    [Fact]
    public void Great_Balls_Of_Fire_Makes_Fire_Ball_Deal_50_Percent_More()
    {
        double BallHit(params int[] talents)
        {
            var fight = StepFights.Ardeos(talents: talents).WithoutDamageSpread();

            fight.Cast<FireBall>();
            fight.Wait(1.0);

            return fight.DirectHits<FireBall>().Single().Value;
        }

        AssertRatio(1.5, BallHit(GreatBallsOfFire.TalentId) / BallHit());
    }

    [Fact]
    public void Pyrophibian_Frenzy_Has_A_Controlled_Roll_Of_5_Percent_For_Crits_And_One_Of_2_5_Percent_For_Other_Ticks()
    {
        List<double> Chances(bool crit)
        {
            var fight = StepFights.Ardeos(talents: [PyrophibianFrenzy.TalentId], crit: crit ? 1.0 : 0.0);
            var procs = fight.ForceProcs(key => key == PyrophibianFrenzy.ProcKey ? false : null);

            fight.Cast<SearingBlaze>();
            fight.Wait(5);

            return [.. procs.ChancesOf(PyrophibianFrenzy.ProcKey)];
        }

        using var check = new Checks();
        var crits = Chances(crit: true);
        var others = Chances(crit: false);
        check.Equal(3, crits.Count);
        check.Equal(3, others.Count);
        check.Equal(1.0 - 0.9960795, crits[0], 1e-6);
        check.Equal(1.0 - 0.9960795 * 0.9960795, crits[1], 1e-6);
        check.Equal(1.0 - 0.99858737, others[0], 1e-6);
        check.Equal(1.0 - 0.99858737 * 0.99858737, others[1], 1e-6);
    }

    [Theory]
    [InlineData(false, 0.2)]
    [InlineData(true, 0.3)]
    public void Great_Balls_Of_Fire_Adds_10_Percent_Of_The_Hit_To_The_Burn(bool greatBallsOfFire, double burnShare)
    {
        var fight = StepFights.Ardeos(talents: greatBallsOfFire ? [GreatBallsOfFire.TalentId] : null).WithoutDamageSpread();

        fight.Cast<FireBall>();
        fight.Wait(20);
        var ballDamage = fight.DirectHits<FireBall>().Single().Value;
        var burnDamage = fight.Ticks(FireBallDot.EffectId).Sum(tick => tick.Value);

        AssertRatio(burnShare, burnDamage / ballDamage);
    }

    [Theory]
    [InlineData(2, true)]
    public void Intensifying_Inferno_Adds_15_Percent_Per_Effect_Counting_Each_Engulfing_Flames(int engulfingFlames, bool searingBlaze)
    {
        double WaveDamage(bool intensifyingInferno)
        {
            var fight = StepFights.Ardeos(talents: intensifyingInferno ? [IntensifyingInferno.TalentId] : null).WithoutDamageSpread();

            if (searingBlaze) fight.Cast<SearingBlaze>();
            for (var i = 0; i < engulfingFlames; i++) fight.Cast<EngulfingFlames>();

            fight.Cast<InfernalWave>();
            fight.Wait(1.0);

            return fight.Damage<InfernalWave>().Single().Value;
        }

        var effects = engulfingFlames + (searingBlaze ? 1 : 0);
        AssertRatio(1 + 0.15 * effects, WaveDamage(intensifyingInferno: true) / WaveDamage(intensifyingInferno: false));
    }

    [Fact]
    public void Reign_Of_Fire_Procs_From_Detonate_At_1_5_Procs_Per_Minute()
    {
        var fight = StepFights.Ardeos(talents: [ReignOfFire.TalentId]);
        var procs = fight.ForceProcs(key => key == ReignOfFire.ProcKey ? false : null);

        fight.Cast<SearingBlaze>();
        fight.Set(Ardeos.Cinders, 100);
        fight.WaitUntil(10.0);

        fight.Cast<Detonate>();

        Assert.Equal(1.5 * fight.CompletedAt("Detonate") / 60, procs.ChancesOf(ReignOfFire.ProcKey).Single(), 9);
    }

    [Fact]
    public void Reign_Of_Fire_Grants_A_Fire_Ball_Charge()
    {
        var fight = StepFights.Ardeos(talents: [ReignOfFire.TalentId]);
        fight.ForceProcs(key => key == ReignOfFire.ProcKey ? true : null);

        fight.Cast<SearingBlaze>();
        fight.Cast<FireBall>();
        var end = fight.CompletedAt("Fire Ball") + 30.0;
        fight.Cast<FireBall>();
        fight.Set(Ardeos.Cinders, 100);
        Assert.Equal(0, fight.Charges<FireBall>());

        fight.Cast<Detonate>();

        Assert.Equal(1, fight.Charges<FireBall>());
        fight.WaitUntil(end - 0.1);
        Assert.Equal(1, fight.Charges<FireBall>());
        fight.WaitUntil(end + 0.1);
        Assert.Equal(2, fight.Charges<FireBall>());
    }

    [Fact]
    public void Reign_Of_Fire_Gives_The_Next_Fire_Ball_200_Percent_Crit_Chance()
    {
        var fight = StepFights.Ardeos(talents: [ReignOfFire.TalentId]);
        fight.ForceProcs(key => key == ReignOfFire.ProcKey ? true : null);

        fight.Cast<SearingBlaze>();
        fight.Set(Ardeos.Cinders, 100);
        fight.Cast<Detonate>();

        fight.Cast<FireBall>();
        fight.Cast<FireBall>();
        fight.Wait(1.0);
        var balls = fight.DirectHits<FireBall>();

        using var check = new Checks(fight);
        check.Equal(2, balls.Count);
        check.Equal(2.0, balls[0].CritChance, 6);
        check.Equal(0.0, balls[^1].CritChance, 6);
    }

    [Fact]
    public void Reign_Of_Fire_Lasts_12_Seconds()
    {
        var fight = StepFights.Ardeos(talents: [ReignOfFire.TalentId]);
        fight.ForceProcs(key => key == ReignOfFire.ProcKey ? true : null);

        fight.Cast<SearingBlaze>();
        fight.Set(Ardeos.Cinders, 100);
        fight.Cast<Detonate>();
        var end = fight.CompletedAt("Detonate") + 12.0;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.Has(ReignOfFire.Buff));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.Has(ReignOfFire.Buff));
    }

    [Fact]
    public void Reign_Of_Fire_Stacks_Up_To_2()
    {
        var fight = StepFights.Ardeos(talents: [ReignOfFire.TalentId]);
        fight.ForceProcs(key => key == ReignOfFire.ProcKey ? true : null);

        fight.Cast<SearingBlaze>();
        fight.Set(Ardeos.Cinders, 300);
        fight.Cast<Detonate>();
        fight.Cast<Detonate>();
        fight.Cast<Detonate>();

        using var check = new Checks(fight);
        check.Equal(2, fight.Stacks(ReignOfFire.Buff));

        fight.Cast<FireBall>();

        check.Equal(1, fight.Stacks(ReignOfFire.Buff));
    }

    [Fact]
    public void Rolling_Flames_Takes_0_25_Seconds_Off_Engulfing_Flames_For_Each_Searing_Blaze_Tick()
    {
        var fight = StepFights.Ardeos(enemies: 4, talents: [RollingFlames.TalentId]);

        fight.Cast<Apocalypse>();
        var applied = fight.CompletedAt("Apocalypse");
        fight.Cast<EngulfingFlames>();

        using var check = new Checks(fight);
        var previousAfter = fight.RechargeRemaining<EngulfingFlames>();
        var previousTime = fight.Seconds();
        for (var tick = 1; tick <= 4; tick++)
        {
            var tickTime = applied + 2.0 * tick;
            fight.WaitUntil(tickTime - 0.05);
            var before = fight.RechargeRemaining<EngulfingFlames>();
            fight.WaitUntil(tickTime + 0.05);
            var after = fight.RechargeRemaining<EngulfingFlames>();

            check.Seconds(previousAfter - (fight.Seconds() - 0.1 - previousTime), before, what: $"nothing but time passing before tick {tick}");
            check.Seconds(before - (4 * 0.25 + 0.1), after, what: $"step at tick {tick}: 4 x 0.25s, and the 0.1s that passed");
            previousAfter = after;
            previousTime = fight.Seconds();
        }
    }

    [Fact]
    public void Rolling_Flames_Takes_1_Second_Off_Engulfing_Flames_For_Each_Infernal_Wave()
    {
        var fight = StepFights.Ardeos(talents: [RollingFlames.TalentId]);

        fight.Cast<EngulfingFlames>();
        var end = fight.CompletedAt("Engulfing Flames") + 20.0 - 1.0;

        fight.Cast<InfernalWave>();

        fight.WaitUntil(end - 0.1);
        Assert.Equal(1, fight.Charges<EngulfingFlames>());
        fight.WaitUntil(end + 0.1);
        Assert.Equal(2, fight.Charges<EngulfingFlames>());
    }

    [Fact]
    public void Agonizing_Blaze_Tick_Deals_4_Percent_More_Per_Stack_From_1_Stack_Up_To_10()
    {
        List<StepEvent> Ticks(params int[] talents)
        {
            var fight = StepFights.Ardeos(talents: talents).WithoutDamageSpread();

            fight.Cast<SearingBlaze>();
            fight.Wait(29);

            return fight.Ticks(talents.Length > 0 ? 1819 : 1820);
        }

        var plain = Ticks()[0].Value;
        var ticks = Ticks(AgonizingBlaze.TalentId);

        using var check = new Checks();
        check.Equal(15, ticks.Count);
        for (var i = 0; i < ticks.Count; i++) check.Ratio((1.0 + 0.04 * Math.Min(i + 1, 10)) / 1.04, ticks[i].Value / plain, what: $"tick {i + 1}");
    }

    [Theory]
    [InlineData(14, 3.1)]
    [InlineData(16, 3.2)]
    public void Intensifying_Inferno_Adds_Up_To_220_Percent(int engulfingFlames, double multiplier)
    {
        double WaveDamage(bool intensifyingInferno)
        {
            var fight = StepFights.Ardeos(talents: intensifyingInferno ? [IntensifyingInferno.TalentId] : null).WithoutDamageSpread();
            for (var i = 0; i < engulfingFlames; i++) fight.ArdeosOf().Dots.Apply(fight.Context, fight.Ability<EngulfingFlames>().Dot, fight.Enemy);

            fight.Cast<InfernalWave>();
            fight.Wait(1.0);

            return fight.Damage<InfernalWave>().Single().Value;
        }

        AssertRatio(multiplier, WaveDamage(intensifyingInferno: true) / WaveDamage(intensifyingInferno: false));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.4)]
    public void Spontaneous_Combustion_Has_One_Controlled_Roll_Of_11_Percent_For_Both_Dots(double crit)
    {
        var fight = StepFights.Ardeos(talents: [SpontaneousCombustion.TalentId], crit: crit);
        var procs = fight.ForceProcs(key =>
            key == SpontaneousCombustion.SearingBlazeProcKey || key == SpontaneousCombustion.EngulfingFlamesProcKey ? false : null);

        fight.Cast<SearingBlaze>();
        fight.Cast<EngulfingFlames>();
        fight.Wait(8);
        var chances = procs.ChancesOf(SpontaneousCombustion.SearingBlazeProcKey).Concat(procs.ChancesOf(SpontaneousCombustion.EngulfingFlamesProcKey))
            .Order().ToList();

        using var check = new Checks(fight);
        check.True(chances.Count > 4);
        for (var i = 0; i < chances.Count; i++) check.Equal(1.0 - Math.Pow(0.98108995, i + 1), chances[i], 1e-6, what: $"roll {i + 1}");
    }
}
