using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Helena;
using FellowshipSim.Core.Heroes.Helena.Abilities;
using FellowshipSim.Core.Heroes.Helena.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class HelenaDefensiveTests
{
    private const double Passive = 0.9;

    private const double SimTimeGrain = 0.001;

    private readonly record struct FightSetup(SimulationContext Ctx, Helena Hero, EnemyTarget Enemy, ScriptedIncomingHits Hits);

    private static FightSetup Fight(params int[] talents)
    {
        var build = new CharacterBuild { Hero = "Helena", Stamina = 500, PrimaryStat = 200, Talents = [.. talents] };
        var hero = (Helena)HeroImporter.Import(build);
        hero.ResetForIteration();
        var ctx = new SimulationContext(hero) { Deaths = true };
        var hits = new ScriptedIncomingHits(ctx.Outcomes);
        ctx.Outcomes = hits;
        hero.BeginFight(ctx);
        return new(ctx, hero, ctx.AddEnemy(1, 1, "Enemy"), hits);
    }

    private static IncomingHit Magic(EnemyTarget enemy, double amount) => new(enemy, 1, "Bolt", amount, DamageSchool.Magic, TestFlags.NoRoll);

    private static void SetToughness(Helena hero, double share) => hero.Resources.Get(Helena.Toughness).Current = share * Helena.Toughness.Max;

    private static void Cast(SimulationContext ctx, Ability ability, EnemyTarget enemy)
    {
        ctx.BeginCast(ctx.Player, ability, enemy, force: true);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(0.001));
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(0.01, 0.95)]
    [InlineData(0.8, 0.65)]
    public void Toughness_Reduces_Damage_By_Its_Tier_And_Loses_The_Damage_It_Prevented(double share, double multiplier)
    {
        var (ctx, hero, enemy, _) = Fight();
        SetToughness(hero, share);
        var taken = ctx.DealDamageTo(ctx.HeroMember, Magic(enemy, 1000));
        Assert.Equal(1000 * Passive * multiplier, taken.Amount, 6);
        var reduction = 1 - multiplier;
        var cost = taken.Amount * (reduction == 0 ? 0 : reduction / (1 - reduction));
        Assert.Equal(Math.Max(0, share - cost / hero.ToughnessMaximum(ctx.CurrentTime)), hero.ToughnessShare, 9);
    }

    [Fact]
    public void Front_Line_Defender_Adds_5_Percent_To_The_Reduction_And_Not_To_The_Cost()
    {
        var (ctx, hero, enemy, _) = Fight(FrontLineDefender.TalentId);
        SetToughness(hero, 0.8);
        var taken = ctx.DealDamageTo(ctx.HeroMember, Magic(enemy, 1000));
        Assert.Equal(1000 * Passive * 0.60, taken.Amount, 6);
        Assert.Equal(0.8 - taken.Amount * 0.35 / 0.65 / hero.ToughnessMaximum(ctx.CurrentTime), hero.ToughnessShare, 9);
    }

    [Fact]
    public void Toughness_Loses_The_Damage_It_Prevented_From_A_Hit_Less_Its_Hook_Reduction()
    {
        var (ctx, hero, enemy, _) = Fight();
        SetToughness(hero, 0.8);
        ctx.HeroMember.HitReductions += (_, _, _) => 200;
        var mitigated = 0.0;
        hero.HealthLossMitigated += (amount, _) => mitigated += amount;
        var taken = ctx.DealDamageTo(ctx.HeroMember, Magic(enemy, 1000));
        Assert.Equal(200, taken.HitReduced, 6);
        Assert.Equal(1000 * Passive * 0.65 - 200, taken.Amount, 6);
        Assert.Equal(385 * 0.35 / 0.65, mitigated, 6);
        Assert.Equal(0.8 - mitigated / hero.ToughnessMaximum(ctx.CurrentTime), hero.ToughnessShare, 9);
    }

    [Fact]
    public void A_Blocked_Hit_And_Iron_Wall_And_Shields_Ups_First_1_1_Seconds_Cost_No_Toughness()
    {
        var (ctx, hero, enemy, hits) = Fight();
        SetToughness(hero, 0.8);
        hits.Outcome = IncomingHitOutcome.Block;
        ctx.DealDamageTo(ctx.HeroMember, new IncomingHit(enemy, 1, "Attack", 1000, DamageSchool.Physical, EffectCalculationPresets.EnemyPhysicalAutoAttack.Flags));
        Assert.Equal(0.8, hero.ToughnessShare, 9);
        hits.Outcome = IncomingHitOutcome.Hit;
        hero.Auras.Apply(IronWall.Buff, ctx.CurrentTime);
        ctx.DealDamageTo(ctx.HeroMember, Magic(enemy, 1000));
        Assert.Equal(0.8, hero.ToughnessShare, 9);
        hero.Auras.Remove(IronWall.Buff, ctx.CurrentTime);
        Assert.Equal(1.1, Helena.ToughnessLossProtection.Duration.TotalSeconds, 9);
        Assert.Equal(12.0, IronWall.Buff.Duration.TotalSeconds);
    }

    [Theory]
    [InlineData(6)]
    public void Shield_Slam_Shockwave_And_Shields_Up_Raise_Toughness_By_A_Share_Of_Its_Maximum_Once_A_Cast(int enemies)
    {
        var (ctx, hero, enemy, _) = Fight();
        for (var i = 1; i < enemies; i++) ctx.AddEnemy(i + 1, 1, "Enemy");
        SetToughness(hero, 0);
        Cast(ctx, hero.GetAbility<ShieldSlam>()!, enemy);
        Assert.Equal(0.15, hero.ToughnessShare, 9);
        SetToughness(hero, 0);
        Cast(ctx, hero.GetAbility<Shockwave>()!, enemy);
        Assert.Equal(0.25, hero.ToughnessShare, 9);
        SetToughness(hero, 0);
        Cast(ctx, hero.GetAbility<ShieldsUp>()!, enemy);
        Assert.Equal(0.30, hero.ToughnessShare, 9);
        var (greaterContext, greaterHero, greaterEnemy, _) = Fight(GreaterShockwave.TalentId);
        SetToughness(greaterHero, 0);
        Cast(greaterContext, greaterHero.GetAbility<Shockwave>()!, greaterEnemy);
        Assert.Equal(0.35, greaterHero.ToughnessShare, 9);
    }

    [Fact]
    public void Master_Of_War_Takes_0_2_Seconds_Off_Grand_Melees_Cooldown_A_Block()
    {
        var (ctx, hero, enemy, hits) = Fight(MasterOfWar.TalentId);
        var grandMelee = hero.GetAbility<GrandMelee>()!;
        Cast(ctx, grandMelee, enemy);
        var ready = hero.CooldownOf(grandMelee).NextChargeAt;
        Assert.Equal(150.0, (ready - ctx.CurrentTime).TotalSeconds, 2);
        hits.Outcome = IncomingHitOutcome.Block;
        for (var i = 0; i < 5; i++) ctx.DealDamageTo(ctx.HeroMember, new IncomingHit(enemy, 1, "Attack", 1000, DamageSchool.Physical, EffectCalculationPresets.EnemyPhysicalAutoAttack.Flags));
        hits.Outcome = IncomingHitOutcome.Hit;
        ctx.DealDamageTo(ctx.HeroMember, new IncomingHit(enemy, 1, "Attack", 1000, DamageSchool.Physical, EffectCalculationPresets.EnemyPhysicalAutoAttack.Flags));
        Assert.Equal(1.0, (ready - hero.CooldownOf(grandMelee).NextChargeAt).TotalSeconds, 6);
    }

    [Fact]
    public void Shields_Up_And_Guarded_Veteran_Raise_Block_Chance()
    {
        var (ctx, hero, enemy, _) = Fight(GuardedVeteran.TalentId);
        Assert.Equal(0.15 + 0.05, ctx.MemberStat(ctx.HeroMember, StatType.BlockChance), 9);
        Cast(ctx, hero.GetAbility<ShieldsUp>()!, enemy);
        Assert.Equal(0.15 + 0.05 + 0.25 + 0.05, ctx.MemberStat(ctx.HeroMember, StatType.BlockChance), 9);
        Assert.Equal(12.0, ShieldsUp.Buff.Duration.TotalSeconds);
    }

    [Fact]
    public void Siegebreaker_Grand_Melee_And_Lingering_Concussion_Reduce_A_Hit()
    {
        var (ctx, hero, enemy, _) = Fight();
        hero.Auras.Apply(Siegebreaker.Buff, ctx.CurrentTime);
        Assert.Equal(1000 * Passive * 0.75, ctx.DealDamageTo(ctx.HeroMember, Magic(enemy, 1000)).Amount, 6);
        hero.Auras.Remove(Siegebreaker.Buff, ctx.CurrentTime);
        Cast(ctx, hero.GetAbility<GrandMelee>()!, enemy);
        Assert.Equal(10.0, GrandMelee.FriendlyAura.Duration.TotalSeconds);
        Assert.Equal(1000 * Passive * 0.8, ctx.DealDamageTo(ctx.HeroMember, Magic(enemy, 1000)).Amount, 6);
        hero.Auras.Remove(GrandMelee.FriendlyAura, ctx.CurrentTime);
        enemy.Auras.Apply(ShieldSlam.LingeringConcussion, ctx.CurrentTime);
        enemy.Auras.Apply(ShieldSlam.LingeringConcussion, ctx.CurrentTime);
        Assert.Equal(1000 * Passive * 0.97 * 0.97, ctx.DealDamageTo(ctx.HeroMember, Magic(enemy, 1000)).Amount, 6);
    }

    [Fact]
    public void The_Empowered_Shield_Slam_Barrier_Absorbs_17_43_Strength_For_12_Seconds()
    {
        var (ctx, hero, _, _) = Fight();
        var barrier = hero.GetAbility<HoldTheLine>()!.ApplyBarrier(ctx)!;
        var expected = 17.43 * hero.PrimaryAttribute(ctx.CurrentTime) * (1 + hero.Expertise(ctx.CurrentTime));
        Assert.Equal(expected, barrier.Amount, 6);
        Assert.Equal(12.0, (barrier.EndTime - ctx.CurrentTime).TotalSeconds, 6);
        Assert.Equal(1.0, barrier.ConsumptionScaler);
        var (secondContext, secondHero, _, _) = Fight(UnscarredSoul.TalentId);
        Assert.Equal(0.8, secondHero.GetAbility<HoldTheLine>()!.ApplyBarrier(secondContext)!.ConsumptionScaler, 9);
    }

    private static Absorb BarrierLeftWith(SimulationContext ctx, HoldTheLine holdTheLine, double left)
    {
        var barrier = holdTheLine.ApplyBarrier(ctx)!;
        while (barrier.Amount > left + 1) ctx.HeroMember.TakeMitigatedDamage((barrier.Amount - left) / 2, ctx);
        return barrier;
    }

    [Theory]
    [InlineData(1.0, 1.5)]
    [InlineData(0.4, 0.9)]
    public void A_Barrier_On_A_Running_Barrier_Adds_A_Quarter_Of_Twice_The_Pool_By_GA_Warmaster_MeleeCleave_2200_To_4230(double left, double after)
    {
        var (ctx, hero, _, _) = Fight();
        var holdTheLine = hero.GetAbility<HoldTheLine>()!;
        var pool = holdTheLine.BarrierAmount(ctx.CurrentTime);
        var barrier = BarrierLeftWith(ctx, holdTheLine, left * pool);
        ctx.RunUntil(SimTime.FromSeconds(5));
        Assert.Same(barrier, holdTheLine.ApplyBarrier(ctx));
        Assert.Same(barrier, Assert.Single(ctx.HeroMember.Absorbs));
        Assert.Equal(after * pool, barrier.Amount, 1.5);
        Assert.Equal(17.0, barrier.EndTime.TotalSeconds, 6);
    }

    [Fact]
    public void A_Renewed_Barrier_Loses_Unscarred_Souls_0_8_Consumption_By_The_Absorption_Hook_At_0x145071042()
    {
        var (ctx, hero, _, _) = Fight(UnscarredSoul.TalentId);
        var holdTheLine = hero.GetAbility<HoldTheLine>()!;
        var barrier = holdTheLine.ApplyBarrier(ctx)!;
        Assert.Equal(0.8, ConsumedOf1000());
        holdTheLine.ApplyBarrier(ctx);
        Assert.Equal(1.0, ConsumedOf1000());
        ctx.RunUntil(SimTime.FromSeconds(13));
        barrier = holdTheLine.ApplyBarrier(ctx)!;
        Assert.Equal(0.8, ConsumedOf1000());

        double ConsumedOf1000()
        {
            var before = barrier.Amount;
            ctx.HeroMember.TakeMitigatedDamage(1000, ctx);
            return Math.Round((before - barrier.Amount) / 1000, 6);
        }
    }

    [Fact]
    public void Barriers_Stop_At_The_Rounded_Double_Of_The_Pool_By_GA_Warmaster_MeleeCleave_3709_To_4146()
    {
        var (ctx, hero, _, _) = Fight();
        var holdTheLine = hero.GetAbility<HoldTheLine>()!;
        var cap = Math.Round(2 * holdTheLine.BarrierAmount(ctx.CurrentTime));
        var barrier = holdTheLine.ApplyBarrier(ctx)!;
        for (var i = 0; i < 4; i++) holdTheLine.ApplyBarrier(ctx);
        Assert.Equal(cap, barrier.Amount, 6);
        hero.Auras.Apply(AuraDef.Internal("Test Weakness", 0, 1, StatModifier.More(StatType.PrimaryAttribute, 0.5)), ctx.CurrentTime);
        holdTheLine.ApplyBarrier(ctx);
        Assert.Equal(cap, barrier.Amount, 6);
    }

    [Fact]
    public void The_Added_Barrier_Has_The_Incoming_Absorption_Multiplier_Alone_By_GA_Warmaster_MeleeCleave_3065()
    {
        var (ctx, hero, _, _) = Fight();
        var holdTheLine = hero.GetAbility<HoldTheLine>()!;
        hero.Auras.Apply(AuraDef.Internal("Test Absorption", 0, 1, StatModifier.More(StatType.IncomingAbsorptionMultiplier, 0.5),
            StatModifier.More(StatType.OutgoingAbsorptionMultiplier, 1.15)), ctx.CurrentTime);
        var pool = holdTheLine.BarrierAmount(ctx.CurrentTime);
        var barrier = holdTheLine.ApplyBarrier(ctx)!;
        Assert.Equal(0.5 * 1.15 * pool, barrier.Amount, 6);
        holdTheLine.ApplyBarrier(ctx);
        Assert.Equal(0.5 * 1.15 * pool + 0.25 * Math.Round(2 * 0.5 * pool), barrier.Amount, 6);
    }

    [Theory]
    [InlineData(false, 6, 0.05)]
    [InlineData(true, 12, 0.04)]
    public void Blood_Rally_Heals_A_Share_Of_Max_Health_Each_Second(bool lingeringRush, int ticks, double share)
    {
        var (ctx, hero, enemy, _) = lingeringRush ? Fight(LingeringRush.TalentId) : Fight();
        var max = ctx.HeroMember.Health.Max;
        ctx.HeroMember.Health.Lose(0.9 * max, ctx);
        var heals = new List<double>();
        hero.OnHealingDone += (done, ability, _, _) => { if (ability?.Id == 1003098) heals.Add(done.Amount); };
        Cast(ctx, hero.GetAbility<SweepingStrike>()!, enemy);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(ticks + 2));
        Assert.Equal(ticks, heals.Count);
        Assert.All(heals, h => Assert.Equal(share * max, h, 6));
    }

    [Fact]
    public void Defiance_Is_Up_Under_80_Percent_Health_With_Block_And_Healing_Taken()
    {
        var (ctx, hero, _, _) = Fight(Defiance.TalentId);
        var max = ctx.HeroMember.Health.Max;
        ctx.HeroMember.Health.Lose(0.1 * max, ctx);
        Assert.False(hero.Auras.HasAura(Defiance.Buff, ctx.CurrentTime));
        ctx.HeroMember.Health.Lose(0.15 * max, ctx);
        Assert.True(hero.Auras.HasAura(Defiance.Buff, ctx.CurrentTime));
        Assert.Equal(0.15 + 0.05, ctx.MemberStat(ctx.HeroMember, StatType.BlockChance), 9);
        Assert.Equal(1.2, ctx.MemberStat(ctx.HeroMember, StatType.IncomingHealMultiplier), 9);
    }

    [Fact]
    public void Gleaming_Shield_Adds_3_Percent_Of_The_Base_Armor_A_Stack_Before_The_Oak()
    {
        foreach (var oak in new[] { false, true })
        {
            var build = new CharacterBuild { Hero = "Helena", Stamina = 500, PrimaryStat = 200, Armor = 1705, Talents = [GleamingShield.TalentId] };
            if (oak) build.Augmentations.Add(new BuildEntry(Core.Customization.ProtectiveEnchants.TheOak.ProtectiveEnchantId, 1, "The Oak"));
            var hero = (Helena)HeroImporter.Import(build);
            hero.ResetForIteration();
            var ctx = new SimulationContext(hero);
            hero.BeginFight(ctx);
            var buff = hero.Talents.OfType<GleamingShield>().Single().Buff;
            var baseArmor = oak ? 1364.0 : 1705.0;
            Assert.Equal(0.03 * baseArmor, buff.Modifiers.Single().Value, 9);
            for (var i = 0; i < 10; i++) hero.Auras.Apply(buff, ctx.CurrentTime);
            Assert.Equal(1705 * 1.3, ctx.MemberStat(ctx.HeroMember, StatType.Armor), 6);
            Assert.Equal(1705 * 1.3, hero.Armor(ctx.CurrentTime), 6);
        }

        var stoic = new CharacterBuild { Hero = "Helena", Stamina = 500, PrimaryStat = 200, Armor = 1855, Talents = [GleamingShield.TalentId] };
        stoic.Augmentations.Add(new BuildEntry(Core.Customization.ProtectiveEnchants.TheOak.ProtectiveEnchantId, 1, "The Oak"));
        stoic.GemPower[Core.Customization.Gems.GemColor.Diamond] = 1000;
        var helena = (Helena)HeroImporter.Import(stoic);
        helena.ResetForIteration();
        var fight = new SimulationContext(helena);
        helena.BeginFight(fight);
        var gleaming = helena.Talents.OfType<GleamingShield>().Single().Buff;
        Assert.Equal(0.03 * 1364, gleaming.Modifiers.Single().Value, 9);
        for (var i = 0; i < 10; i++) helena.Auras.Apply(gleaming, fight.CurrentTime);
        Assert.Equal((1364 + 409.2 + 120) * 1.25, fight.MemberStat(fight.HeroMember, StatType.Armor), 6);
    }

    [Fact]
    public void Second_Wind_Comes_With_The_Hit_After_29_Percent_Of_Max_Health_Prevented_As_Effect_1214_Has_29_Stacks()
    {
        var (ctx, hero, enemy, _) = Fight(SecondWind.TalentId);
        var needed = (int)Math.Ceiling(0.29 * ctx.HeroMember.Health.Max / (1000 * Passive * 0.35));
        void Hit()
        {
            SetToughness(hero, 1.0);
            ctx.HeroMember.Health.Restore(1e9, ctx);
            ctx.DealDamageTo(ctx.HeroMember, Magic(enemy, 1000));
        }
        bool Up() => hero.Auras.HasAura(SecondWind.Buff, ctx.CurrentTime);
        void BuildUp()
        {
            for (var i = 0; i < needed; i++)
            {
                Hit();
                Assert.False(Up());
            }
            Hit();
            Assert.True(Up());
        }
        BuildUp();
        for (var i = 0; i < needed; i++) Hit();
        Assert.Equal(14.0, SecondWind.Buff.Duration.TotalSeconds);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(14.1));
        Assert.False(Up());
        BuildUp();
    }

    [Fact]
    public void Punishing_Strikes_Rolls_A_Block_With_ControlledRandomBools_0_06()
    {
        var (ctx, hero, enemy, hits) = Fight(PunishingStrikes.TalentId);
        var procs = new ForcedProcs(ctx.Outcomes, key => key == PunishingStrikes.ProcKey ? false : null);
        ctx.Outcomes = procs;
        hits.Outcome = IncomingHitOutcome.Block;
        for (var i = 0; i < 3; i++)
            ctx.DealDamageTo(ctx.HeroMember, new IncomingHit(enemy, 1, "Attack", 10, DamageSchool.Physical, EffectCalculationPresets.EnemyPhysicalAutoAttack.Flags));
        Assert.Equal([1 - 0.99435335, 1 - Math.Pow(0.99435335, 2), 1 - Math.Pow(0.99435335, 3)], procs.ChancesOf(PunishingStrikes.ProcKey), (a, b) => Math.Abs(a - b) < 1e-6);
        Assert.False(hero.Auras.HasAura(PunishingStrikes.Buff, ctx.CurrentTime));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void Attack_Rolls_A_Miss_Of_0_05_Then_A_Dodge_Of_0_05_And_Either_Deals_No_Damage_As_Attribute_Gather_145095CF5(bool misses, bool dodges, bool avoided)
    {
        var (ctx, hero, enemy, _) = Fight();
        var procs = new ForcedProcs(ctx.Outcomes, key => key == Attack.MissedProcKey ? misses : key == Attack.DodgedProcKey ? dodges : null);
        ctx.Outcomes = procs;
        var dealt = new List<double>();
        hero.OnDamageDealt += (in hit) => { if (hit.AbilityId == 978) dealt.Add(hit.Amount); };
        hero.GetAbility<Attack>()!.ResolveCast(ctx, enemy);
        Assert.Equal([0.05], procs.ChancesOf(Attack.MissedProcKey));
        Assert.Equal(misses ? [] : [0.05], procs.ChancesOf(Attack.DodgedProcKey));
        Assert.Equal(avoided, dealt.Sum() == 0);
    }

    [Fact]
    public void An_Enemy_That_Casts_Has_No_Dodge()
    {
        var (ctx, hero, enemy, _) = Fight();
        var procs = new ForcedProcs(ctx.Outcomes, key => key == Attack.MissedProcKey ? false : null);
        ctx.Outcomes = procs;
        enemy.BeginCast(ctx, "Bolt", 3.0);
        hero.GetAbility<Attack>()!.ResolveCast(ctx, enemy);
        Assert.Equal([0.0], procs.ChancesOf(Attack.DodgedProcKey));
    }

    [Fact]
    public void Sword_And_Board_Rolls_A_Power_Strike_With_ControlledRandomBools_0_5()
    {
        var (ctx, hero, enemy, _) = Fight(SwordAndBoard.TalentId);
        var procs = new ForcedProcs(ctx.Outcomes, key => key == SwordAndBoard.ProcKey ? false : null);
        ctx.Outcomes = procs;
        for (var i = 0; i < 3; i++) hero.GetAbility<PowerStrike>()!.ResolveCast(ctx, enemy);
        Assert.Equal([1 - 0.64523506, 1 - Math.Pow(0.64523506, 2), 1 - Math.Pow(0.64523506, 3)], procs.ChancesOf(SwordAndBoard.ProcKey), (a, b) => Math.Abs(a - b) < 1e-6);
    }

    [Theory]
    [InlineData(2.0, 15.6)]
    [InlineData(10.0, 14.0)]
    public void Sweeping_Strikes_Bleed_Refreshes_To_12_Seconds_And_At_Most_3_6_Left_And_Keeps_Its_1_5_Second_Timer(double refreshAt, double seconds)
    {
        var (ctx, hero, enemy, _) = Fight();
        var bleed = hero.GetAbility<SweepingStrikeBleed>()!;
        var ticks = new List<double>();
        hero.OnDamageDealt += (in hit) => { if (hit.AbilityId == 1001276) ticks.Add(hit.Timestamp.TotalSeconds); };
        var start = ctx.CurrentTime;
        bleed.ApplyTo(ctx, enemy);
        ctx.RunUntil(start + SimTime.FromSeconds(refreshAt));
        var interval = ticks[0] - start.TotalSeconds;
        bleed.ApplyTo(ctx, enemy);
        Assert.Equal(seconds, (enemy.Auras.Get(SweepingStrikeBleed.Debuff, ctx.CurrentTime)!.ExpiresAt - ctx.CurrentTime).TotalSeconds, 0.1);
        ctx.RunUntil(start + SimTime.FromSeconds(refreshAt + seconds - 0.2));
        Assert.True(bleed.IsOn(enemy, ctx));
        for (var i = 1; i < ticks.Count; i++) Assert.Equal(interval, ticks[i] - ticks[i - 1], 0.02);
        ctx.RunUntil(start + SimTime.FromSeconds(refreshAt + seconds + 0.2));
        Assert.False(bleed.IsOn(enemy, ctx));
    }

    private readonly record struct ShieldMasteryFight(SimulationContext Ctx, Helena Hero, EnemyTarget Enemy, ScriptedIncomingHits Hits,
        ShieldThrow ShieldThrow, ShieldsUp ShieldsUp);

    private static ShieldMasteryFight ShieldMasteryRecharging(params int[] talents)
    {
        var (ctx, hero, enemy, hits) = Fight([ShieldMastery.TalentId, .. talents]);
        var shieldThrow = hero.GetAbility<ShieldThrow>()!;
        var shieldsUp = hero.GetAbility<ShieldsUp>()!;
        Cast(ctx, shieldThrow, enemy);
        Cast(ctx, shieldsUp, enemy);
        Assert.Equal(21.0, (hero.CooldownOf(shieldThrow).NextChargeAt - ctx.CurrentTime).TotalSeconds, 2);
        Assert.Equal(30.0, (hero.CooldownOf(shieldsUp).NextChargeAt - ctx.CurrentTime).TotalSeconds, 2);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(2));
        Assert.Equal(2541.0, hero.ToughnessMaximum(ctx.CurrentTime), 6);
        return new(ctx, hero, enemy, hits, shieldThrow, shieldsUp);
    }

    private readonly record struct CooldownReduction(double ShieldThrowSeconds, double ShieldsUpSeconds);

    private static CooldownReduction Hit(ShieldMasteryFight fight, IncomingHit hit)
    {
        var (ctx, hero, _, _, shieldThrow, shieldsUp) = fight;
        var throwReady = hero.CooldownOf(shieldThrow).NextChargeAt;
        var upReady = hero.CooldownOf(shieldsUp).NextChargeAt;
        ctx.DealDamageTo(ctx.HeroMember, hit);
        return new((throwReady - hero.CooldownOf(shieldThrow).NextChargeAt).TotalSeconds, (upReady - hero.CooldownOf(shieldsUp).NextChargeAt).TotalSeconds);
    }

    [Theory]
    [InlineData(0.01, 0.0371901, 0.0531287)]
    [InlineData(0.25, 0.1115702, 0.1593861)]
    [InlineData(0.5, 0.1859504, 0.2656435)]
    [InlineData(0.75, 0.2603306, 0.3719008)]
    public void Shield_Mastery_Reduces_Each_Full_Cooldown_By_A_Tenth_Of_The_Mitigated_Share_Of_Max_Toughness(double share, double shieldThrowSeconds,
        double shieldsUpSeconds)
    {
        var fight = ShieldMasteryRecharging();
        SetToughness(fight.Hero, share);
        var reduction = Hit(fight, Magic(fight.Enemy, 1000));
        Assert.Equal(shieldThrowSeconds, reduction.ShieldThrowSeconds, SimTimeGrain);
        Assert.Equal(shieldsUpSeconds, reduction.ShieldsUpSeconds, SimTimeGrain);
    }

    [Theory]
    [InlineData(200.0)]
    [InlineData(10000.0)]
    public void Shield_Mastery_Counts_The_Absorbed_Part_Of_A_Hit(double absorb)
    {
        var fight = ShieldMasteryRecharging();
        SetToughness(fight.Hero, 0.75);
        fight.Ctx.ApplyAbsorb(fight.Ctx.HeroMember, fight.Hero, 2854, absorb, 30, 1.0);
        var health = fight.Ctx.HeroMember.Health.Current;
        var reduction = Hit(fight, Magic(fight.Enemy, 1000));
        Assert.Equal(Math.Max(0, 585 - absorb), health - fight.Ctx.HeroMember.Health.Current, 6);
        Assert.Equal(0.2603306, reduction.ShieldThrowSeconds, SimTimeGrain);
        Assert.Equal(0.3719008, reduction.ShieldsUpSeconds, SimTimeGrain);
    }

    [Fact]
    public void A_Cooldown_Reduction_Past_A_Recharging_Charge_Restores_It_And_Comes_Off_The_Next()
    {
        var now = SimTime.Zero;
        var charges = new CooldownState(2);
        charges.Spend(now, 30);
        charges.Spend(now, 30);
        charges.Reduce(SimTime.FromSeconds(40), now);
        Assert.Equal(1, charges.ChargesAt(now));
        Assert.Equal(20.0, charges.NextChargeAt.TotalSeconds, 6);
        charges.Reduce(SimTime.FromSeconds(50), now);
        Assert.Equal(2, charges.ChargesAt(now));
        charges.Spend(now, 30);
        Assert.Equal(30.0, charges.NextChargeAt.TotalSeconds, 6);
        var drained = new CooldownState(2);
        drained.Spend(now, 30);
        drained.Spend(now, 30);
        drained.Reduce(SimTime.FromSeconds(65), now);
        Assert.Equal(2, drained.ChargesAt(now));
        var single = new CooldownState(1);
        single.Reduce(SimTime.FromSeconds(10), now);
        single.Spend(now, 21);
        Assert.Equal(21.0, single.NextChargeAt.TotalSeconds, 6);
        single.Reduce(SimTime.FromSeconds(25), now);
        Assert.Equal(1, single.ChargesAt(now));
        single.Spend(now, 21);
        Assert.Equal(21.0, single.NextChargeAt.TotalSeconds, 6);
    }

    [Fact]
    public void Shield_Mastery_Reads_The_Base_Reduction_With_Front_Line_Defender()
    {
        var fight = ShieldMasteryRecharging(FrontLineDefender.TalentId);
        SetToughness(fight.Hero, 0.75);
        var reduction = Hit(fight, Magic(fight.Enemy, 1000));
        Assert.Equal(0.2403052, reduction.ShieldThrowSeconds, SimTimeGrain);
        Assert.Equal(0.3432931, reduction.ShieldsUpSeconds, SimTimeGrain);
    }

    [Fact]
    public void Shield_Mastery_Gives_Nothing_On_A_Block_Under_Iron_Wall_Or_Without_Toughness()
    {
        var fight = ShieldMasteryRecharging();
        SetToughness(fight.Hero, 0.75);
        fight.Hits.Outcome = IncomingHitOutcome.Block;
        Assert.Equal(new CooldownReduction(0, 0), Hit(fight, new IncomingHit(fight.Enemy, 1, "Attack", 1000, DamageSchool.Physical,
            EffectCalculationPresets.EnemyPhysicalAutoAttack.Flags)));
        fight.Hits.Outcome = IncomingHitOutcome.Hit;
        fight.Hero.Auras.Apply(IronWall.Buff, fight.Ctx.CurrentTime);
        Assert.Equal(new CooldownReduction(0, 0), Hit(fight, Magic(fight.Enemy, 1000)));
        fight.Hero.Auras.Remove(IronWall.Buff, fight.Ctx.CurrentTime);
        SetToughness(fight.Hero, 0);
        Assert.Equal(new CooldownReduction(0, 0), Hit(fight, Magic(fight.Enemy, 1000)));
    }

    [Fact]
    public void Toughness_Decays_1_Percent_Each_10_Seconds_From_The_First_Hit()
    {
        var (ctx, hero, enemy, _) = Fight();
        SetToughness(hero, 0.0001);
        ctx.DealDamageTo(ctx.HeroMember, Magic(enemy, 1));
        SetToughness(hero, 0.5);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(10.001));
        Assert.Equal(0.49, hero.ToughnessShare, 9);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(10));
        Assert.Equal(0.48, hero.ToughnessShare, 9);
    }

    [Theory]
    [InlineData(1, 1.15)]
    [InlineData(4, 0.65)]
    [InlineData(16, 0.4)]
    public void Effect_1239_Adds_15_Percent_To_Effect_1274s_Falloff(int enemies, double damageScale)
    {
        var (ctx, hero, enemy, _) = Fight(MartialCommand.TalentId);
        for (var i = 1; i < enemies; i++) ctx.AddEnemy(i + 1, 1, "Enemy");
        hero.Auras.Apply(Siegebreaker.Buff, ctx.CurrentTime);
        var scales = DamageScales(ctx, hero, hero.GetAbility<SweepingStrike>()!, enemy, 981, 3.756);
        Assert.Equal(enemies, scales.Count);
        Assert.All(scales, scale => Assert.Equal(damageScale, scale, 9));
    }

    private sealed class EvenHits(IOutcomeSource inner) : OutcomeSourceDecorator(inner)
    {
        public override HitOutcome ResolveHit(in HitRequest hit, SimulationContext ctx) => Inner.ResolveHit(hit, ctx) with { IsCrit = false, Spread = 1.0 };
    }

    private static List<double> DamageScales(SimulationContext ctx, Helena hero, Ability ability, EnemyTarget enemy, int logId, double coefficient)
    {
        ctx.Outcomes = new EvenHits(ctx.Outcomes);
        var scales = new List<double>();
        hero.OnDamageDealt += (in hit) =>
        {
            if (hit.AbilityId == logId) scales.Add(hit.Amount / (coefficient * hero.PrimaryAttribute(hit.Timestamp)));
        };
        Cast(ctx, ability, enemy);
        return scales;
    }

    [Theory]
    [InlineData(1, false, 1.15)]
    [InlineData(12, false, 0.65)]
    [InlineData(1, true, 2.15)]
    [InlineData(12, true, 1.65)]
    public void Effect_1239_And_The_Punishing_Strikes_Factor_Of_2_Add_To_Measured_Strikes_Falloff_As_GE_Warmaster_LightMelee_Damage(
        int enemies, bool punishingStrikes, double damageScale)
    {
        var (ctx, hero, enemy, _) = Fight(MartialCommand.TalentId, PunishingStrikes.TalentId);
        for (var i = 1; i < enemies; i++) ctx.AddEnemy(i + 1, 1, "Enemy");
        hero.Auras.Apply(Siegebreaker.Buff, ctx.CurrentTime);
        if (punishingStrikes) hero.Auras.Apply(PunishingStrikes.Buff, ctx.CurrentTime);
        var scales = DamageScales(ctx, hero, hero.GetAbility<MeasuredStrike>()!, enemy, 980, 0.71);
        Assert.Equal(enemies, scales.Count);
        Assert.All(scales, scale => Assert.Equal(damageScale, scale, 9));
    }
}
