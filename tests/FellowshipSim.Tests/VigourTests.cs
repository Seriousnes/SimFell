using FellowshipSim.Core.Dungeons;
using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Vigour;
using FellowshipSim.Core.Heroes.Vigour.Abilities;
using FellowshipSim.Core.Heroes.Vigour.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class VigourTests
{
    private readonly record struct VigourFight(SimulationContext Ctx, Vigour Hero, ScriptedHeals Script);

    private readonly record struct RecordedHit(int Id, double Amount, bool Crit);

    private static VigourFight Fight(params int[] talents) => Fight(talents, []);

    private static VigourFight Fight(int[] talents, int[] legendaries)
    {
        var hero = (Vigour)HeroImporter.Import(new CharacterBuild
        {
            Hero = "Vigour", PrimaryStat = 200, Stamina = 500, Talents = talents.ToList(), LegendaryItemIds = legendaries.ToList(),
        });
        var ctx = new SimulationContext(hero) { Deaths = true };
        ctx.MakeParty([
            new PartyMemberSpec("Tanky", Role.Tank, "Helena", 600, 700),
            new PartyMemberSpec("Frosty", Role.Dps, "Rime", 500, 300),
            new PartyMemberSpec("Sparky", Role.Dps, "Ardeos", 500, 300)]);
        var script = new ScriptedHeals(new NoDamageSpread(ctx.Outcomes)) { Outcome = new HealOutcome(false, 1.0) };
        ctx.Outcomes = script;
        ctx.AddEnemy(1, 1, "Enemy", maxHealth: 100_000_000);
        hero.CurrentTarget = ctx.ActiveEnemies[0];
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        foreach (var member in ctx.Party) member.Health.Lose(member.Health.Max * 0.9, ctx);
        return new VigourFight(ctx, hero, script);
    }

    private static double Int(Vigour hero) => hero.PrimaryAttribute(SimTime.Zero);

    private static void RunTo(SimulationContext ctx, double seconds)
    {
        ctx.Schedule(SimTime.FromSeconds(seconds) - ctx.CurrentTime, _ => { }, "Test");
        ctx.RunUntil(SimTime.FromSeconds(seconds));
    }

    private static List<RecordedHeal> Heals(Vigour hero)
    {
        var heals = new List<RecordedHeal>();
        hero.OnHealingDone += (done, ability, member, ctx) => heals.Add(new RecordedHeal(((ScriptedHeals)ctx.Outcomes).Requests[^1].AbilityId, done.Raw, member, ctx.CurrentTime.TotalSeconds));
        return heals;
    }

    private static List<RecordedHit> Hits(Vigour hero)
    {
        var hits = new List<RecordedHit>();
        hero.OnDamageDealt += (in DamageContext hit) => hits.Add(new RecordedHit(hit.AbilityId, hit.Amount, hit.IsCrit));
        return hits;
    }

    private static double PerCoefficient(List<RecordedHit> hits, int id, double coefficient) =>
        hits.Where(h => h.Id == id && !h.Crit).Select(h => h.Amount / coefficient).DefaultIfEmpty(double.NaN).Average();

    [Fact]
    public void Vigour_Has_His_Record_Mana_And_Runes()
    {
        var (ctx, hero, _) = Fight();
        Assert.Equal(1440, Vigour.Mana.Max);
        Assert.Equal(1440, hero.ManaHeld);
        Assert.Equal(7.2, hero.ManaRegeneration.PerSecond(ctx), 9);
        Assert.Equal(6, Vigour.RadiantRunes.Max);
        Assert.Equal(3, hero.RunesHeld);
        Assert.Equal(18, Vigour.TalentTree.Length);
        Assert.Equal(88, hero.GreaterHeal.ManaCostNow(ctx));
        Assert.Equal(118, hero.CircleOfLight.ManaCostNow(ctx));
        Assert.Equal(2, hero.DawnbreakerOrb.RuneCostNow(ctx));
        Assert.Equal(1, hero.RuneOfRenewal.RuneCostNow(ctx));
        Assert.Equal(1, hero.LuminousBarrier.RuneCostNow(ctx));
    }

    [Fact]
    public void Greater_Heal_Heals_16_524_Intellect()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        hero.GreaterHeal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(16.524 * Int(hero), heals.Single().Raw, 6);
        Assert.Equal(1440 - 88, hero.ManaHeld, 6);
        Assert.Equal(2.0, hero.GreaterHeal.GetAdjustedCastTime().TotalSeconds, 6);
    }

    [Fact]
    public void Circle_Of_Light_Heals_11_466_Intellect_On_Its_Members()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        hero.CircleOfLight.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.InRange(heals.Count, 3, 4);
        Assert.All(heals, h => Assert.Equal(11.466 * Int(hero), h.Raw, 6));
        Assert.Equal(3.182, CircleOfLight.MembersHealed);
        Assert.Equal(15, hero.GetCooldownRemains(hero.CircleOfLight, ctx.CurrentTime), 3);
    }

    [Fact]
    public void Radiant_Blast_Heals_And_Damages_2_931_Intellect()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        var hits = Hits(hero);
        hero.RadiantBlast.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.InRange(heals.Count, 3, 4);
        Assert.All(heals, h => Assert.Equal(2.931 * Int(hero), h.Raw, 6));
        Assert.Single(hits, h => h.Id == RadiantBlast.AbilityId);
        Assert.Equal(3.3, hero.RunesHeld, 6);
        Assert.Equal(10, hero.GetCooldownRemains(hero.RadiantBlast, ctx.CurrentTime), 3);
    }

    [Fact]
    public void Rune_Of_Renewal_Heals_8_971_Intellect_And_Echoes_35_Percent()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 0.01);
        var rune = 8.971 * Int(hero);
        Assert.Equal(rune, heals.Single(h => h.Id == RuneOfRenewal.AbilityId).Raw, 6);
        Assert.DoesNotContain(heals, h => h.Id == RuneOfRenewal.EchoLogId);
        Assert.Equal(2, hero.RunesHeld, 6);
        Assert.True(hero.RuneOfRenewal.HasRune(ctx.HeroMember, ctx.CurrentTime));
        hero.GreaterHeal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 0.02);
        Assert.Equal(16.524 * Int(hero) * 0.35, heals.Where(h => h.Id == RuneOfRenewal.EchoLogId).Last().Raw, 6);
    }

    [Fact]
    public void A_Rune_Of_Renewal_Is_Gone_From_A_Revived_Member_By_Effect_1316s_RemoveOnDeath()
    {
        var (ctx, hero, _) = Fight(GreaterRenewal.TalentId);
        var heals = Heals(hero);
        var member = ctx.HeroMember;
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 1);
        ctx.Kill(member);
        Assert.False(hero.RuneOfRenewal.HasRune(member, ctx.CurrentTime));
        Assert.True(ctx.Revive(member, 0.1));
        Assert.False(hero.RuneOfRenewal.HasRune(member, ctx.CurrentTime));

        hero.GreaterHeal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 1.1);
        Assert.DoesNotContain(heals, heal => heal.Id == RuneOfRenewal.EchoLogId);

        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        var runes = heals.Where(heal => heal.Id == RuneOfRenewal.AbilityId).ToList();
        Assert.Equal(1.0, runes[1].Raw / runes[0].Raw, 9);
    }

    [Fact]
    public void Luminous_Barrier_Absorbs_12_128_Intellect()
    {
        var (ctx, hero, _) = Fight();
        hero.LuminousBarrier.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(12.128 * Int(hero), hero.LuminousBarrier.ShieldAmount(ctx, 1.0), 6);
        Assert.Equal(12.128 * Int(hero), ctx.HeroMember.AbsorbAmount(ctx.CurrentTime), 6);
        Assert.Equal(0.5, LuminousBarrier.ConsumptionScaler);
        Assert.Equal(2, hero.RunesHeld, 6);
        Assert.Equal(20, hero.GetCooldownRemains(hero.LuminousBarrier, ctx.CurrentTime), 3);
    }

    [Theory]
    [InlineData(1.0, 0.0, 1.0, true)]
    [InlineData(0.6, 0.0, 1.0, false)]
    [InlineData(0.6, 0.7, 0.6, true)]
    [InlineData(1.2, 0.0, 1.2, true)]
    public void A_New_Luminous_Barrier_Replaces_A_Remaining_Absorb_It_Reaches_And_Else_Refreshes_Its_12_Seconds_By_GA_Vigor_SingleTargetAbsorb(
        double power, double taken, double left, bool replaces)
    {
        var (ctx, hero, _) = Fight();
        var barrier = hero.LuminousBarrier;
        var full = barrier.ShieldAmount(ctx, 1.0);
        var first = barrier.Shield(ctx, ctx.HeroMember, full)!;
        first.Amount -= full * taken;
        RunTo(ctx, 5);
        var second = barrier.Shield(ctx, ctx.HeroMember, full * power)!;
        Assert.Equal(replaces, !ReferenceEquals(first, second));
        Assert.Same(second, Assert.Single(ctx.HeroMember.Absorbs));
        Assert.Equal(full * left, second.Amount, 6);
        Assert.Equal(17, second.EndTime.TotalSeconds, 6);
        Assert.True(hero.Auras.HasAura(LuminousBarrier.Residual, ctx.CurrentTime));
        RunTo(ctx, 16.9);
        Assert.Equal(full * left, ctx.HeroMember.AbsorbAmount(ctx.CurrentTime), 6);
        RunTo(ctx, 17.1);
        Assert.Equal(0, ctx.HeroMember.AbsorbAmount(ctx.CurrentTime));
    }

    [Fact]
    public void A_Logged_Absorbed_Part_Of_1001321_On_A_Member_Takes_0_5_Of_It_From_The_Barrier_By_Its_AbsorbConsumptionScaler()
    {
        var (ctx, hero, _) = Fight();
        var member = ctx.Party.First(m => !m.IsHero);
        var barrier = hero.LuminousBarrier;
        var full = barrier.ShieldAmount(ctx, 1.0);
        var absorb = barrier.Shield(ctx, member, full)!;
        hero.TakeLoggedMemberAbsorbed(ctx, member, LogIds.Effect(MeticulousRunesmith.AbsorbEffectId), full);
        Assert.Equal(full, absorb.Amount, 6);
        ctx.Outcomes = new ScriptedIncomingHits(ctx.Outcomes);
        hero.TakeLoggedMemberAbsorbed(ctx, member, LuminousBarrier.AbsorbLogId, full);
        Assert.Equal(full * 0.5, absorb.Amount, 6);
    }

    [Fact]
    public void A_Tapped_Rune_Is_Instant_And_A_Held_One_Is_A_Grand_Design()
    {
        var (ctx, hero, _) = Fight();
        Assert.Equal(0, hero.RuneOfRenewal.GetAdjustedCastTime().TotalSeconds, 9);
        Assert.Equal(0, hero.Soulbrand.GetAdjustedCastTime().TotalSeconds, 9);
        Assert.Equal(0, hero.LuminousBarrier.GetAdjustedCastTime().TotalSeconds, 9);
        hero.LuminousBarrier.Held = true;
        Assert.Equal(1.2, hero.LuminousBarrier.GetAdjustedCastTime().TotalSeconds, 9);
        Assert.Equal(2, hero.LuminousBarrier.RuneCostNow(ctx));
        hero.LuminousBarrier.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(1, hero.RunesHeld, 6);
        Assert.Equal(4, ctx.Party.Count(m => m.AbsorbAmount(ctx.CurrentTime) > 0));
        Assert.All(ctx.Party, m => Assert.Equal(12.128 * Int(hero) * 0.6, m.AbsorbAmount(ctx.CurrentTime), 6));
        hero.RuneOfRenewal.Held = true;
        Assert.Equal(0, hero.RuneOfRenewal.GetAdjustedCastTime().TotalSeconds, 9);
        Assert.Equal(1, hero.RuneOfRenewal.RuneCostNow(ctx));
    }

    [Fact]
    public void Dawnbreaker_Orbs_Scale_By_The_Target()
    {
        var (ctx, hero, _) = Fight();
        var tank = hero.DawnbreakerOrb.HealScale(ctx.Party[1]);
        Assert.Equal(Math.Clamp(ctx.Party[1].Record.StaminaToMaxHealthMultiplier / Vigour.HeroStaminaToMaxHealthMultiplier, 0.5, 2.0), tank, 9);
        Assert.Equal(1.0, hero.DawnbreakerOrb.HealScale(ctx.HeroMember), 9);
        Assert.Equal(2.5, hero.DawnbreakerOrb.DamageScale(ctx.ActiveEnemies[0]), 9);
        Assert.Equal(7.225, DawnbreakerOrb.Constants.HealIntellectCoefficient, 9);
        Assert.Equal(5.328, DawnbreakerOrb.Constants.DamageIntellectCoefficient, 9);
        Assert.Equal(0.08, DawnbreakerOrb.Constants.ResourceFractionGainPerHit, 9);
        var heals = Heals(hero);
        hero.DawnbreakerOrb.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.InRange(hero.RunesHeld, 1.0, 1.0 + 4 * 0.08 + 1e-9);
        Assert.True(hero.DawnbreakerOrb.IsActive(ctx.CurrentTime));
        RunTo(ctx, 6);
        Assert.False(hero.DawnbreakerOrb.IsActive(ctx.CurrentTime));
        Assert.All(heals.Where(h => h.Id == DawnbreakerOrb.AbilityId),
            h => Assert.Equal(7.225 * Int(hero) * hero.DawnbreakerOrb.HealScale(h.Member), h.Raw, 6));
    }

    private const double KorosHealth = 64028.65, FiendHealth = 7857.38;

    [Theory]
    [InlineData(KorosHealth, 0.8184)]
    [InlineData(FiendHealth, 0.5)]
    public void Dawnbreaker_Orbs_Damage_Scale_In_A_Dungeon_Takes_The_Difficulty_Out_Of_The_Enemys_Health(double hitPoints, double expected)
    {
        var dungeon = new DungeonProfile("Test", 60, [new DungeonPull("1", [new EnemyGroup(1, "Boss", 45, HitPoints: hitPoints, Boss: true)], 60, Final: true)], 40);
        var scales = new List<double>();
        var build = new CharacterBuild { Hero = "Vigour", PrimaryStat = 200, Stamina = 500 };
        new MonteCarloSimulator(() =>
        {
            var hero = (Vigour)HeroImporter.Import(build);
            hero.OnDamageDealt += (in DamageContext hit) => scales.Add(hero.DawnbreakerOrb.DamageScale(hit.Target!));
            return hero;
        }, FellowshipSim.Core.APL.AplParser.ParseScript("actions+=/dawnbreaker_orb")).Run(SimTime.FromSeconds(60), iterations: 20, degreeOfParallelism: 1,
            fight: new FightOptions(Dungeon: dungeon), seeds: FightSeeds.Of(1));
        Assert.NotEmpty(scales);
        Assert.All(scales, s => Assert.Equal(expected, s, 4));
    }

    [Theory]
    [InlineData(6, true, 1.67)]
    [InlineData(1, false, 0.97)]
    public void Dawnbreaker_Orbs_Hits_A_Cast_Grow_With_The_Enemies(int enemies, bool lightsReverence, double hitsPerEnemy)
    {
        var (ctx, hero, _) = Fight([], lightsReverence ? [5899] : []);
        for (var i = 2; i <= enemies; i++) ctx.AddEnemy(1, i, "Enemy", maxHealth: 100_000_000);
        var hits = Hits(hero);
        const int Casts = 400;
        for (var i = 0; i < Casts; i++)
        {
            hero.DawnbreakerOrb.Execute(ctx, ctx.ActiveEnemies[0]);
            RunTo(ctx, (i + 1) * 8);
        }
        var mean = hits.Count(h => h.Id == DawnbreakerOrb.AbilityId) / (double)(Casts * enemies);
        Assert.InRange(mean, hitsPerEnemy * 0.88, hitsPerEnemy * 1.12);
    }

    [Fact]
    public void Avatar_Of_Light_Heals_The_Party_4_22_Intellect()
    {
        var (ctx, hero, _) = Fight();
        var heals = Heals(hero);
        hero.AvatarOfLight.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(4, heals.Count(h => h.Id == AvatarOfLight.AbilityId));
        Assert.All(heals.Where(h => h.Id == AvatarOfLight.AbilityId), h => Assert.Equal(4.22 * Int(hero), h.Raw, 6));
        Assert.True(hero.Auras.HasAura(AvatarOfLight.Buff, ctx.CurrentTime));
        Assert.True(hero.Auras.HasAura(Vigour.SpiritOfHeroismBuff, ctx.CurrentTime));
    }

    [Fact]
    public void Lightshapers_Ward_Takes_20_Percent_Off_The_Members_Damage()
    {
        var (ctx, hero, _) = Fight();
        hero.Abilities.OfType<LightshapersWard>().Single().Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(0.8, ctx.MemberStat(ctx.HeroMember, StatType.IncomingDamageMultiplier), 9);
    }

    [Fact]
    public void Levitate_Gives_40_Percent_Avoidance_For_5_Seconds()
    {
        var (ctx, hero, _) = Fight();
        Assert.Equal(0, ctx.MemberStat(ctx.HeroMember, StatType.Avoidance), 9);
        hero.Levitate.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(0.4, ctx.MemberStat(ctx.HeroMember, StatType.Avoidance), 9);
        Assert.Equal(1440 - 18, hero.ManaHeld, 6);
        RunTo(ctx, 5.1);
        Assert.Equal(0, ctx.MemberStat(ctx.HeroMember, StatType.Avoidance), 9);
    }

    [Fact]
    public void Runic_Proliferation_Gives_3_Runes()
    {
        var (ctx, hero, _) = Fight();
        hero.RunicProliferation.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(6, hero.RunesHeld, 6);
        Assert.True(hero.Auras.HasAura(RunicProliferation.Buff, ctx.CurrentTime));
        Assert.Equal(1.2, hero.RunicProliferation.RuneAbilityEnhancement, 9);
    }

    [Fact]
    public void Dawnflare_And_Soulbrand_Deal_Their_Coefficients()
    {
        var (ctx, hero, _) = Fight();
        var hits = Hits(hero);
        hero.Dawnflare.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(3.2, hero.RunesHeld, 6);
        hero.Soulbrand.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 30);
        var dawnflare = PerCoefficient(hits, Dawnflare.AbilityId, 3.795);
        Assert.Equal(dawnflare, PerCoefficient(hits, Soulbrand.RemnantLogId, 3 * 3.019), 6);
        Assert.Equal(dawnflare, PerCoefficient(hits, Soulbrand.DotLogId, 3.019), 6);
        Assert.Equal(8, hits.Count(h => h.Id == Soulbrand.DotLogId));
    }

    [Fact]
    public void Radiant_Soul_Raises_The_Runes_And_The_Echo()
    {
        var (ctx, hero, _) = Fight(RadiantSoul.TalentId);
        var heals = Heals(hero);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 0.01);
        var rune = 8.971 * Int(hero) * 1.25;
        Assert.Equal(rune, heals.Single(h => h.Id == RuneOfRenewal.AbilityId).Raw, 6);
        hero.GreaterHeal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 0.02);
        Assert.Equal(16.524 * Int(hero) * 0.4375, heals.Single(h => h.Id == RuneOfRenewal.EchoLogId).Raw, 6);
        hero.LuminousBarrier.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(12.128 * Int(hero), ctx.HeroMember.AbsorbAmount(ctx.CurrentTime), 6);
        var (enlightenedCtx, enlightened, _) = Fight(EnlightenedSoul.TalentId);
        enlightened.LuminousBarrier.Execute(enlightenedCtx, enlightenedCtx.ActiveEnemies[0]);
        Assert.Equal(12.128 * Int(enlightened) * 1.25, enlightenedCtx.HeroMember.AbsorbAmount(enlightenedCtx.CurrentTime), 6);
    }

    [Fact]
    public void Greater_Renewal_Doubles_A_Rune_On_A_Renewed_Member()
    {
        var (ctx, hero, _) = Fight(GreaterRenewal.TalentId);
        var heals = Heals(hero);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        var runes = heals.Where(h => h.Id == RuneOfRenewal.AbilityId).ToList();
        Assert.Equal(2.0, runes[1].Raw / runes[0].Raw, 9);
    }

    [Fact]
    public void Sacred_Barrier_Gives_Luminous_Barrier_2_Charges()
    {
        var (ctx, hero, _) = Fight(SacredBarrier.TalentId);
        hero.LuminousBarrier.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.True(hero.LuminousBarrier.IsReady(ctx.CurrentTime));
    }

    [Fact]
    public void Shining_Blast_Echoes_Radiant_Blast_Four_Times_As_Much()
    {
        var (ctx, hero, _) = Fight(ShiningBlast.TalentId);
        var heals = Heals(hero);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 0.01);
        heals.Clear();
        hero.RadiantBlast.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 0.02);
        var blast = heals.Single(h => h.Id == RadiantBlast.AbilityId && h.Member == ctx.HeroMember);
        var echo = heals.Single(h => h.Id == RuneOfRenewal.EchoLogId);
        Assert.Equal(blast.Raw * 0.35 * 4, echo.Raw, 6);
    }

    [Fact]
    public void Runic_Revelations_Lengthens_The_Rune_By_25_Percent()
    {
        var (_, plain, _) = Fight();
        var (_, longer, _) = Fight(RunicRevelations.TalentId);
        Assert.Equal(plain.RuneOfRenewal.DurationSeconds * 1.25, longer.RuneOfRenewal.DurationSeconds, 9);
    }

    [Fact]
    public void Enlightened_Soul_Extends_The_Runes_By_3_Seconds_On_Radiant_Blast()
    {
        var (ctx, hero, _) = Fight(EnlightenedSoul.TalentId);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 5);
        var before = hero.RuneOfRenewal.RuneRemains(ctx.HeroMember, ctx.CurrentTime);
        hero.RadiantBlast.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(Math.Min(before + 3, hero.RuneOfRenewal.DurationSeconds), hero.RuneOfRenewal.RuneRemains(ctx.HeroMember, ctx.CurrentTime), 6);
    }

    [Fact]
    public void Expansive_Mind_Adds_20_Percent_Spirit()
    {
        var (ctx, hero, _) = Fight(ExpansiveMind.TalentId);
        var before = hero.SpiritPercent(ctx.CurrentTime);
        hero.Auras.Apply(ExpansiveMind.Buff, ctx.CurrentTime);
        Assert.Equal(before + 0.2, hero.SpiritPercent(ctx.CurrentTime), 9);
        Assert.Equal(12, ExpansiveMind.Buff.Duration.TotalSeconds, 9);
    }

    [Theory]
    [InlineData(0.0, null, null, new[] { 0.033, 3.0, 6.0, 9.0, 12.0 })]
    [InlineData(0.25, null, null, new[] { 0.033, 2.4, 4.8, 7.2, 9.6, 12.0 })]
    [InlineData(0.0, 4.0, null, new[] { 0.033, 3.0, 4.033, 7.0, 10.0, 13.0, 16.0 })]
    [InlineData(0.0, null, 4.0, new[] { 0.033, 3.0, 6.0, 9.0, 12.0 })]
    public void Expansive_Minds_Effect_1294_Ticks_At_Application_And_Each_3_Seconds_Over_The_Haste_Of_Its_Application(double haste, double? refresh, double? hasteChange, double[] ticks)
    {
        var (ctx, hero, _) = Fight(ExpansiveMind.TalentId);
        ctx.Outcomes = new ForcedProcs(ctx.Outcomes, key => key == ExpansiveMind.ProcKey ? true : null);
        var plain = hero.GetHaste(ctx.CurrentTime);
        AuraDef Hasted(double to) => AuraDef.Internal("Test Haste", 0, 1, StatModifier.Add(StatType.Haste, to - plain));
        hero.Auras.Apply(Hasted(haste), ctx.CurrentTime);
        Assert.Equal(haste, hero.GetHaste(ctx.CurrentTime), 9);
        hero.SpendMana(1000, ctx);
        var gains = new List<double>();
        hero.OnResourceGained += (resource, amount, _, c) => { if (resource == Vigour.Mana && Math.Abs(amount - 28.8) < 1e-6) gains.Add(c.CurrentTime.TotalSeconds); };
        hero.Dawnflare.Execute(ctx, ctx.ActiveEnemies[0]);
        if (refresh is { } again)
        {
            RunTo(ctx, again);
            hero.Dawnflare.Execute(ctx, ctx.ActiveEnemies[0]);
        }
        if (hasteChange is { } change)
        {
            RunTo(ctx, change);
            hero.Auras.Apply(Vigour.SpiritOfHeroismBuff, ctx.CurrentTime);
        }
        RunTo(ctx, 30);
        Assert.Equal(ticks, gains.Select(at => Math.Round(at, 3)));
    }

    [Theory]
    [InlineData(0.0, 0.0, false, 0.1875, 1.6)]
    [InlineData(5.5, 0.0, false, 0.16875, 1.3066666667)]
    [InlineData(10.0, 0.3, false, 0.1298076923, 1.0666666667)]
    [InlineData(3.5, 0.0, true, 0.16875, 1.4133333333)]
    public void Ruptured_Souls_Graph_Gives_Half_The_Runes_Left_And_0_16_Intellect_For_Each_3_Seconds_Left_Of_30(double at, double haste, bool empowered, double runes, double coefficient)
    {
        var (ctx, hero, _) = Fight(RupturedSoul.TalentId, RunicRevelations.TalentId);
        var plain = hero.GetHaste(ctx.CurrentTime);
        hero.Auras.Apply(AuraDef.Internal("Test Haste", 0, 1, StatModifier.Add(StatType.Haste, haste - plain)), ctx.CurrentTime);
        if (empowered) hero.Auras.Apply(RunicProliferation.Buff, ctx.CurrentTime);
        var branded = ctx.ActiveEnemies[0];
        var hits = Hits(hero);
        hero.Dawnflare.Execute(ctx, branded);
        for (var i = 2; i <= 3; i++)
        {
            var other = ctx.AddEnemy(i, 1, "Other", maxHealth: 100_000_000);
            other.Auras.Apply(AuraDef.Internal("Test Damage Taken", 0, 1, StatModifier.More(StatType.IncomingDamageMultiplier, 1.5)), ctx.CurrentTime);
        }
        hero.Soulbrand.Execute(ctx, branded);
        RunTo(ctx, at);
        var held = hero.RunesHeld;
        ctx.RemoveEnemy(branded, defeated: true, died: true);
        Assert.Equal(runes, hero.RunesHeld - held, 9);
        var explosions = hits.Where(h => h.Id == RupturedSoul.TalentId).ToList();
        Assert.Equal(2, explosions.Count);
        Assert.All(explosions, e => Assert.False(e.Crit));
        var perCoefficient = hits.Where(h => h.Id == Dawnflare.AbilityId).Select(h => (h.Crit ? h.Amount / 2 : h.Amount) / 3.795).Single();
        Assert.All(explosions, e => Assert.Equal(coefficient, e.Amount / perCoefficient, 6));
    }

    [Fact]
    public void Dawn_Strider_Heals_For_The_Orbs_Own_Runes_And_Each_Rune_While_It_Is_Out()
    {
        var (ctx, hero, _) = Fight(DawnStrider.TalentId);
        hero.GainRunes(3, ctx);
        var heals = Heals(hero);
        hero.DawnbreakerOrb.Execute(ctx, ctx.ActiveEnemies[0]);
        var free = heals.Where(h => h.Id == GreaterHeal.AbilityId).ToList();
        Assert.Equal(2, free.Count);
        Assert.All(free, h => Assert.Equal(16.524 * Int(hero) * 0.25, h.Raw, 6));
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(3, heals.Count(h => h.Id == GreaterHeal.AbilityId));
        RunTo(ctx, 8);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(3, heals.Count(h => h.Id == GreaterHeal.AbilityId));
    }

    [Fact]
    public void Enlightened_Soul_Extends_Luminous_Barrier_By_3_Seconds_Up_To_12()
    {
        var (ctx, hero, _) = Fight(EnlightenedSoul.TalentId);
        hero.LuminousBarrier.Execute(ctx, ctx.ActiveEnemies[0]);
        var absorb = ctx.HeroMember.Absorbs.Single(a => a.EffectId == LuminousBarrier.AbsorbEffectId);
        RunTo(ctx, 5);
        hero.RadiantBlast.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(15, absorb.EndTime.TotalSeconds, 6);
        RunTo(ctx, 6);
        hero.RadiantBlast.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(18, absorb.EndTime.TotalSeconds, 6);
        RunTo(ctx, 15);
        Assert.True(absorb.IsActive(ctx.CurrentTime));
        Assert.False(hero.Auras.HasAura(LuminousBarrier.Residual, ctx.CurrentTime));
        RunTo(ctx, 18.1);
        Assert.True(hero.Auras.HasAura(LuminousBarrier.Residual, ctx.CurrentTime));
    }

    [Fact]
    public void A_Luminous_Barrier_Ended_With_Absorb_Left_Gives_Residual_Luminosity_By_Effect_2838()
    {
        var (ctx, hero, _) = Fight();
        hero.LuminousBarrier.Execute(ctx, ctx.ActiveEnemies[0]);
        var absorb = ctx.HeroMember.Absorbs.Single(a => a.EffectId == LuminousBarrier.AbsorbEffectId);
        RunTo(ctx, 5);
        Assert.False(hero.Auras.HasAura(LuminousBarrier.Residual, ctx.CurrentTime));
        ctx.HeroMember.EndAbsorb(absorb, ctx);
        Assert.Empty(ctx.HeroMember.Absorbs);
        Assert.Equal(2838, LuminousBarrier.Residual.LogId - 1_000_000);
        Assert.True(hero.Auras.HasAura(LuminousBarrier.Residual, ctx.CurrentTime));
    }

    [Fact]
    public void Enlightened_Soul_Extends_Soulbrands_Debuff_With_Its_Ticks_By_Effect_1315()
    {
        var (ctx, hero, _) = Fight(EnlightenedSoul.TalentId);
        var enemy = ctx.ActiveEnemies[0];
        var hits = Hits(hero);
        hero.Soulbrand.Execute(ctx, enemy);
        double Remains() => (enemy.Auras.Get(Soulbrand.Debuff, ctx.CurrentTime)!.ExpiresAt - ctx.CurrentTime).TotalSeconds;
        Assert.Equal(24, Remains(), 1);
        RunTo(ctx, 10);
        hero.RadiantBlast.Execute(ctx, enemy);
        Assert.Equal(17, Remains(), 1);
        RunTo(ctx, 26.9);
        Assert.True(enemy.Auras.HasAura(Soulbrand.Debuff, ctx.CurrentTime));
        Assert.Contains(hits, hit => hit.Id == Soulbrand.DotLogId);
        RunTo(ctx, 27.1);
        Assert.False(enemy.Auras.HasAura(Soulbrand.Debuff, ctx.CurrentTime));
        Assert.False(hero.Soulbrand.Brands(enemy));
    }

    [Fact]
    public void Each_Radiant_Blast_Adds_3_Seconds_To_Soulbrand_With_Enlightened_Soul_By_HotExtensionDurationIncrease()
    {
        var (ctx, hero, _) = Fight(EnlightenedSoul.TalentId);
        var enemy = ctx.ActiveEnemies[0];
        hero.Soulbrand.Execute(ctx, enemy);
        RunTo(ctx, 10);
        hero.RadiantBlast.Execute(ctx, enemy);
        hero.RadiantBlast.Execute(ctx, enemy);
        Assert.Equal(30 + AuraContainer.ExpiryLagSeconds, enemy.Auras.Get(Soulbrand.Debuff, ctx.CurrentTime)!.ExpiresAt.TotalSeconds, 3);
    }

    [Fact]
    public void Divine_Lights_3_Stacks_Of_3103_Give_One_Proc_3104_And_A_Free_Circle_Of_Twice_The_Healing()
    {
        var (ctx, hero, _) = Fight(DivineLight.TalentId);
        var enemy = ctx.ActiveEnemies[0];
        int Stacks() => hero.Auras.Active(ctx.CurrentTime).SingleOrDefault(a => a.Def.LogId == 1003103)?.Stacks ?? 0;
        int Procs() => hero.Auras.Active(ctx.CurrentTime).SingleOrDefault(a => a.Def.LogId == 1003104)?.Stacks ?? 0;
        for (var i = 1; i <= 2; i++)
        {
            hero.RadiantBlast.Execute(ctx, enemy);
            Assert.Equal(i, Stacks());
            Assert.Equal(0, Procs());
            Assert.Equal(118, hero.CircleOfLight.ManaCostNow(ctx));
        }
        for (var i = 0; i < 7; i++)
        {
            hero.RadiantBlast.Execute(ctx, enemy);
            Assert.Equal(3, Stacks());
            Assert.Equal(1, Procs());
        }
        RunTo(ctx, 100);
        Assert.Equal(1, Procs());
        var heals = Heals(hero);
        var refunds = 0;
        hero.OnSpiritRefund += (_, _, _) => refunds++;
        hero.GuaranteedSpiritRefunds.Add(_ => true);
        var mana = hero.ManaHeld;
        Assert.Equal(0, hero.CircleOfLight.ManaCostNow(ctx));
        hero.CircleOfLight.Execute(ctx, enemy);
        Assert.Equal(mana, hero.ManaHeld, 6);
        Assert.Equal(0, refunds);
        Assert.Equal(15, hero.GetCooldownRemains(hero.CircleOfLight, ctx.CurrentTime), 3);
        var circle = heals.Where(h => h.Id == CircleOfLight.AbilityId).ToList();
        Assert.NotEmpty(circle);
        Assert.All(circle, h => Assert.Equal(11.466 * Int(hero) * 2, h.Raw, 6));
        Assert.Equal(0, Stacks());
        Assert.Equal(0, Procs());
        heals.Clear();
        Assert.Equal(118, hero.CircleOfLight.ManaCostNow(ctx));
        hero.CircleOfLight.Execute(ctx, enemy);
        Assert.Equal(1, refunds);
        hero.RadiantBlast.Execute(ctx, enemy);
        Assert.Equal(1, Stacks());
        Assert.Equal(0, Procs());
    }

    [Fact]
    public void Master_Of_Triage_Casts_A_Free_Greater_Heal_Of_20_Percent_For_Each_Rune_Made()
    {
        var (ctx, hero, _) = Fight(MasterOfTriage.TalentId);
        var heals = Heals(hero);
        hero.GainRunes(0.5, ctx);
        Assert.DoesNotContain(heals, h => h.Id == GreaterHeal.AbilityId);
        hero.GainRunes(1.5, ctx);
        var free = heals.Where(h => h.Id == GreaterHeal.AbilityId).ToList();
        Assert.Equal(2, free.Count);
        Assert.All(free, h => Assert.Equal(16.524 * Int(hero) * 0.2, h.Raw, 6));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Spirit_Proc_Handlers_1_Rune_After_0_2_Seconds_Triggers_Master_Of_Triage(bool legendary)
    {
        var (ctx, hero, _) = Fight([MasterOfTriage.TalentId], legendary ? [5898] : []);
        var heals = Heals(hero);
        hero.GuaranteedSpiritRefunds.Add(_ => true);
        hero.SpendMana(1, ctx);
        Assert.Equal(legendary ? 1 : 0, hero.Auras.GetStacks(HarmonizingRefractions.Buff, ctx.CurrentTime));
        RunTo(ctx, 0.19);
        Assert.Empty(heals);
        Assert.Equal(3, hero.RunesHeld, 9);
        RunTo(ctx, 0.21);
        Assert.Equal(4, hero.RunesHeld, 9);
        Assert.Equal(16.524 * 0.2 * hero.PrimaryAttribute(ctx.CurrentTime), Assert.Single(heals).Raw, 6);
    }

    [Fact]
    public void Free_Greater_Heals_1347_Pick_The_Lowest_Health_Percentage_Again_For_Each_Heal_Without_An_Echo()
    {
        var (ctx, hero, script) = Fight(MasterOfTriage.TalentId, AlacritousHealing.TalentId);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 1);
        var first = ctx.HeroMember;
        var second = ctx.Party[2];
        foreach (var member in ctx.Party) member.Health.Set(member.Health.Max, ctx);
        first.Health.Set(first.Health.Max * 0.5, ctx);
        second.Health.Set(second.Health.Max * 0.501, ctx);
        var heals = Heals(hero);
        script.Requests.Clear();
        var mana = hero.ManaHeld;
        hero.GainRunes(2, ctx);
        Assert.Equal([first, second], heals.Select(h => h.Member));
        Assert.Equal(mana, hero.ManaHeld, 9);
        var crit = hero.CritChance(ctx.CurrentTime);
        Assert.All(script.Requests, r => Assert.Equal(crit + 0.2, r.CritChance, 9));
        RunTo(ctx, 1.1);
        Assert.DoesNotContain(heals, h => h.Id == RuneOfRenewal.EchoLogId);
        hero.GreaterHeal.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 1.2);
        Assert.Contains(heals, h => h.Id == RuneOfRenewal.EchoLogId);
    }

    [Fact]
    public void Free_Greater_Heals_1347_Pick_At_Random_Among_Tied_Living_Members()
    {
        var (ctx, hero, _) = Fight(MasterOfTriage.TalentId);
        ctx.Party[1].Health.Lose(ctx.Party[1].Health.Max, ctx);
        Assert.True(ctx.Party[1].Health.IsDead);
        var picked = new int[4];
        var heals = Heals(hero);
        for (var i = 0; i < 300; i++)
        {
            foreach (var member in ctx.Party.Where(m => !m.Health.IsDead)) member.Health.Set(member.Health.Max, ctx);
            hero.SpendRunes(hero.RunesHeld, ctx);
            hero.GainRunes(1, ctx);
            picked[ctx.Party.ToList().IndexOf(heals[^1].Member)]++;
        }
        Assert.Equal(300, heals.Count);
        Assert.Equal(0, picked[1]);
        Assert.All(new[] { picked[0], picked[2], picked[3] }, count => Assert.InRange(count, 70, 130));
    }

    [Fact]
    public void Enduring_Light_Heals_Half_Of_Each_Circle_Heal_Over_12_Seconds()
    {
        var (ctx, hero, _) = Fight(EnduringLight.TalentId);
        var heals = Heals(hero);
        hero.CircleOfLight.Execute(ctx, ctx.ActiveEnemies[0]);
        var circle = heals.Where(h => h.Id == CircleOfLight.AbilityId).ToList();
        RunTo(ctx, 12.1);
        foreach (var heal in circle)
        {
            var ticks = heals.Where(h => h.Member == heal.Member && h.Id == LogIds.Effect(EnduringLight.HotEffectId)).ToList();
            Assert.Equal(8, ticks.Count);
            Assert.All(ticks, t => Assert.Equal(heal.Raw * 0.5 / 8, t.Raw, 6));
        }
    }

    [Fact]
    public void Enduring_Lights_Ticks_Are_0_716625_Intellect_With_No_Multiplier_And_No_Crit_By_Preset_Empty_Of_Effect_2451()
    {
        var (ctx, hero, script) = Fight(EnduringLight.TalentId);
        var heals = Heals(hero);
        hero.CircleOfLight.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.AbilityHealMultipliers.Add((_, _) => 3.0);
        var incoming = AuraDef.Internal("Test Healing", 0, modifiers: StatModifier.More(StatType.IncomingHealMultiplier, 0.5));
        foreach (var member in ctx.Party) member.Actor.Auras.Apply(incoming, ctx.CurrentTime);
        RunTo(ctx, 12.1);

        var ticks = heals.Where(h => h.Id == 1_002_451).ToList();
        Assert.Equal(8 * heals.Count(h => h.Id == CircleOfLight.AbilityId), ticks.Count);
        Assert.All(ticks, t => Assert.Equal(0.716625 * Int(hero), t.Raw, 6));
        Assert.All(script.Requests.Where(r => r.AbilityId == 1_002_451), r => Assert.False(r.CanCrit));
    }

    [Fact]
    public void Alacritous_Healing_Takes_Half_A_Second_Off_Greater_Heal_And_Adds_20_Percent_Crit()
    {
        var (_, hero, _) = Fight(AlacritousHealing.TalentId);
        Assert.Equal(1.5, hero.GreaterHeal.GetAdjustedCastTime().TotalSeconds, 9);
        Assert.Equal(0.2, hero.GreaterHeal.CritChanceBonus, 9);
    }

    [Fact]
    public void Grand_Proliferation_Casts_The_Runes_Instantly_On_4_Members_At_120_Percent()
    {
        var (ctx, hero, _) = Fight(GrandProliferation.TalentId);
        hero.RunicProliferation.Execute(ctx, ctx.ActiveEnemies[0]);
        var heals = Heals(hero);
        Assert.Equal(0, hero.RuneOfRenewal.GetAdjustedCastTime(ctx.CurrentTime).TotalSeconds, 9);
        Assert.Equal(2, hero.RuneOfRenewal.RuneCostNow(ctx));
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        var runes = heals.Where(h => h.Id == RuneOfRenewal.AbilityId).ToList();
        Assert.Equal(4, runes.Count);
        Assert.All(runes, h => Assert.Equal(8.971 * Int(hero) * 1.2, h.Raw, 6));
        Assert.Equal(6 - 2, hero.RunesHeld, 6);
    }

    [Fact]
    public void Ascending_Avatar_Grants_Avatar_Of_Light_For_5_Seconds_On_Levitate()
    {
        var (ctx, hero, _) = Fight(AscendingAvatar.TalentId);
        hero.Levitate.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.True(hero.Auras.HasAura(AvatarOfLight.Buff, ctx.CurrentTime));
        RunTo(ctx, 4.9);
        Assert.True(hero.Auras.HasAura(AvatarOfLight.Buff, ctx.CurrentTime));
        RunTo(ctx, 5.1);
        Assert.False(hero.Auras.HasAura(AvatarOfLight.Buff, ctx.CurrentTime));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Each_Levitate_With_Talent_181_Resets_Circle_Of_Light_And_Radiant_Blast(bool talent)
    {
        var (ctx, hero, _) = Fight(talent ? [AscendingAvatar.TalentId] : []);
        double Remains(Ability ability) => hero.GetCooldownRemains(ability, ctx.CurrentTime);
        for (var cast = 0; cast < 2; cast++)
        {
            RunTo(ctx, cast * 20.0);
            hero.CircleOfLight.Execute(ctx, ctx.ActiveEnemies[0]);
            hero.RadiantBlast.Execute(ctx, ctx.ActiveEnemies[0]);
            Assert.True(Remains(hero.CircleOfLight) > 0);
            Assert.True(Remains(hero.RadiantBlast) > 0);
            hero.Levitate.Execute(ctx, ctx.ActiveEnemies[0]);
            Assert.Equal(talent, Remains(hero.CircleOfLight) == 0);
            Assert.Equal(talent, Remains(hero.RadiantBlast) == 0);
            hero.Auras.Remove(AvatarOfLight.Buff, ctx.CurrentTime);
        }
    }

    [Theory]
    [InlineData(9.0, 1.0, 6.0)]
    [InlineData(5.0, 3.0, 8.0)]
    public void Levitates_Graph_Refreshes_Avatar_Of_Light_1333_To_5_Seconds(double held, double at, double end)
    {
        var (ctx, hero, _) = Fight(AscendingAvatar.TalentId);
        hero.Auras.Apply(AvatarOfLight.Buff.WithDuration(held), ctx.CurrentTime);
        RunTo(ctx, at);
        hero.Levitate.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, end - 0.1);
        Assert.True(hero.Auras.HasAura(AvatarOfLight.Buff, ctx.CurrentTime));
        RunTo(ctx, end + 0.1);
        Assert.False(hero.Auras.HasAura(AvatarOfLight.Buff, ctx.CurrentTime));
    }

    [Fact]
    public void Beacon_In_The_Dark_Resets_Radiant_Blast_And_Gives_The_Next_50_Percent_Crit()
    {
        var (ctx, hero, _) = Fight(BeaconInTheDark.TalentId);
        var procs = new ForcedProcs(ctx.Outcomes, key => key == BeaconInTheDark.ProcKey ? true : null);
        ctx.Outcomes = procs;
        hero.Dawnflare.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(0.0350337, Assert.Single(procs.ChancesOf(BeaconInTheDark.ProcKey)), 6);
        Assert.Equal(0.15, BeaconInTheDark.Constants.ProcChance, 9);
        Assert.True(hero.Auras.HasAura(BeaconInTheDark.Buff, ctx.CurrentTime));
        ctx.BeginCast(hero, hero.RadiantBlast, ctx.ActiveEnemies[0]);
        Assert.Equal(2, procs.ChancesOf(BeaconInTheDark.ProcKey).Count);
        Assert.Equal(0, hero.GetCooldownRemains(hero.RadiantBlast, ctx.CurrentTime), 9);
        Assert.Equal(0.5, BeaconInTheDark.Constants.CritChanceOverride, 9);
    }

    [Fact]
    public void Beacon_In_The_Darks_15_Percent_Rises_With_Each_Dawnflare_And_Radiant_Blast_Without_A_Proc_By_Its_ControlledRandomBool()
    {
        var (ctx, hero, _) = Fight(BeaconInTheDark.TalentId);
        var procs = new ForcedProcs(ctx.Outcomes, key => key == BeaconInTheDark.ProcKey ? false : null);
        ctx.Outcomes = procs;
        var enemy = ctx.ActiveEnemies[0];
        hero.Dawnflare.Execute(ctx, enemy);
        hero.RadiantBlast.Execute(ctx, enemy);
        hero.Dawnflare.Execute(ctx, enemy);
        var chances = procs.ChancesOf(BeaconInTheDark.ProcKey);
        Assert.Equal(3, chances.Count);
        Assert.Equal(0.0350337, chances[0], 6);
        Assert.Equal(0.0688400, chances[1], 6);
        Assert.Equal(0.1014620, chances[2], 6);
    }

    [Fact]
    public void Ceremony_Of_Light_Takes_10_Percent_Off_The_Circles_Members()
    {
        var (ctx, hero, _) = Fight(CeremonyOfLight.TalentId);
        var heals = Heals(hero);
        hero.CircleOfLight.Execute(ctx, ctx.ActiveEnemies[0]);
        var member = heals.First(h => h.Id == CircleOfLight.AbilityId).Member;
        Assert.Equal(0.9, ctx.MemberStat(member, StatType.IncomingDamageMultiplier), 9);
        RunTo(ctx, 5.2);
        Assert.Contains(heals, h => h.Id == CircleOfLight.AbilityId && h.Time > 4.9 && Math.Abs(h.Raw - 11.466 * Int(hero) * 0.5) < 1e-6);
    }

    [Fact]
    public void Meticulous_Runesmith_Shields_The_Orbs_Members_Up_To_9_Intellect_Times_One_Plus_Expertise()
    {
        var (ctx, hero, _) = Fight(MeticulousRunesmith.TalentId);
        hero.DawnbreakerOrb.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 8);
        Assert.Equal(9 * Int(hero) * (1 + hero.Expertise(ctx.CurrentTime)), hero.Talents.OfType<MeticulousRunesmith>().Single().MaxAbsorb(hero, ctx.CurrentTime), 6);
        Assert.All(ctx.Party, m => Assert.InRange(m.AbsorbAmount(ctx.CurrentTime), 0, hero.Talents.OfType<MeticulousRunesmith>().Single().MaxAbsorb(hero, ctx.CurrentTime) + 1e-6));
        Assert.Contains(ctx.Party, m => m.AbsorbAmount(ctx.CurrentTime) > 0);
    }

    [Fact]
    public void Lights_Reverence_Raises_The_Orb_25_Percent_And_Turns_It_Back()
    {
        var (_, plain, _) = Fight();
        var (_, reverent, _) = Fight([], [5899]);
        Assert.Equal(5.0, plain.DawnbreakerOrb.LifetimeSeconds, 9);
        Assert.Equal(7.25, reverent.DawnbreakerOrb.LifetimeSeconds, 9);
        Assert.True(reverent.DawnbreakerOrb.ReturnPass);
        Assert.Equal(1.25, LightsReverence.Constants.PingPongPassiveDamageAndHealScaler, 9);
    }

    [Fact]
    public void Remove_Magic_Spends_82_Mana_And_Restore_Mana_Restores_40_Percent()
    {
        var (ctx, hero, _) = Fight();
        hero.Abilities.OfType<RemoveMagic>().Single().Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(1440 - 82, hero.ManaHeld, 6);
        Assert.Equal(6, hero.GetCooldownRemains(hero.GetAbility(RemoveMagic.AbilityName)!, ctx.CurrentTime), 3);
        hero.SpendMana(800, ctx);
        var potion = new FellowshipSim.Core.Customization.CommonAbilities.RestoreMana(hero);
        Assert.True(potion.CanCast(ctx));
        potion.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(1440 - 82 - 800 + 576, hero.ManaHeld, 6);
    }

    [Fact]
    public void Harmonizing_Refractions_Spends_A_Stack_On_The_Next_Rune_Spender_At_150_Percent()
    {
        var (ctx, hero, _) = Fight([], [5898]);
        hero.Auras.Apply(HarmonizingRefractions.Buff, ctx.CurrentTime, stacks: 2);
        hero.LuminousBarrier.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(12.128 * Int(hero) * 1.5, ctx.HeroMember.AbsorbAmount(ctx.CurrentTime), 6);
        Assert.Equal(1, hero.Auras.GetStacks(HarmonizingRefractions.Buff, ctx.CurrentTime));
        hero.GreaterHeal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(1, hero.Auras.GetStacks(HarmonizingRefractions.Buff, ctx.CurrentTime));
        Assert.Equal(18, HarmonizingRefractions.Buff.Duration.TotalSeconds, 9);
        Assert.Equal(3, HarmonizingRefractions.Buff.MaxStacks);
    }

    [Fact]
    public void Harmonizing_Refractions_1_5_Stays_On_The_Echoes_Until_A_New_Rune_Of_Renewal()
    {
        var (ctx, hero, _) = Fight([], [5898]);
        var heals = Heals(hero);
        hero.Auras.Apply(HarmonizingRefractions.Buff, ctx.CurrentTime);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(8.971 * Int(hero) * 1.5, heals.Single(h => h.Id == RuneOfRenewal.AbilityId).Raw, 6);
        Assert.False(hero.Auras.HasAura(HarmonizingRefractions.Buff, ctx.CurrentTime));
        double Echo(double at)
        {
            RunTo(ctx, at);
            heals.Clear();
            hero.GreaterHeal.Execute(ctx, ctx.ActiveEnemies[0]);
            RunTo(ctx, at + 0.1);
            return heals.Single(h => h.Id == RuneOfRenewal.EchoLogId).Raw / heals.Single(h => h.Id == GreaterHeal.AbilityId).Raw;
        }
        Assert.Equal(0.35 * 1.5, Echo(25), 6);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(0.35, Echo(26), 6);
    }

    private static AuraDef PowerBuff(int buff) => buff == 1001334 ? RunicProliferation.Buff : HarmonizingRefractions.Buff;

    private static double DamagePerCoefficient(SimulationContext ctx, Vigour hero, List<RecordedHit> hits)
    {
        hero.Dawnflare.Execute(ctx, ctx.ActiveEnemies[0]);
        return Normal(hits.Last(h => h.Id == 1004)) / 3.795;
    }

    private static double Normal(RecordedHit hit) => hit.Crit ? hit.Amount / 2 : hit.Amount;

    [Theory]
    [InlineData(1002294, 1, false, 1.5, 1.5)]
    [InlineData(1002294, 2, true, 1.5, 1.5)]
    [InlineData(1002294, 0, true, 1.0, 1.5)]
    [InlineData(1002294, 0, false, 1.0, 1.0)]
    [InlineData(1001334, 1, false, 1.2, 1.2)]
    [InlineData(1001334, 1, true, 1.2, 1.2)]
    [InlineData(1001334, 0, true, 1.0, 1.2)]
    [InlineData(1001334, 0, false, 1.0, 1.0)]
    public void Soulbrands_Dot_1315_Has_A_Buff_Of_The_Cast_Or_The_Tick_Once_And_Its_Remnant_2432_The_Casts(int buff, int stacks, bool atTick, double remnant, double tick)
    {
        var (ctx, hero, _) = Fight([], [5898]);
        var aura = PowerBuff(buff);
        var hits = Hits(hero);
        var perCoefficient = DamagePerCoefficient(ctx, hero, hits);
        double Last(int id) => Normal(hits.Last(h => h.Id == id)) / perCoefficient;
        if (stacks > 0) hero.Auras.Apply(aura, ctx.CurrentTime, stacks: stacks);
        hero.Soulbrand.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.Auras.Remove(aura, ctx.CurrentTime);
        Assert.Equal(3 * 3.019 * remnant, Last(1002432), 6);
        if (atTick) hero.Auras.Apply(aura, ctx.CurrentTime);
        RunTo(ctx, 3.1);
        Assert.Equal(3.019 * tick, Last(1001315), 6);
        hero.Auras.Remove(aura, ctx.CurrentTime);
        RunTo(ctx, 6.1);
        Assert.Equal(3.019 * remnant, Last(1001315), 6);
        Assert.Equal(2, hits.Count(h => h.Id == 1001315));
    }

    [Theory]
    [InlineData(1002294)]
    [InlineData(1001334)]
    public void A_New_Soulbrand_Replaces_The_Buffs_Of_The_Casts_Dot_1315(int buff)
    {
        var (ctx, hero, _) = Fight([], [5898]);
        var aura = PowerBuff(buff);
        var hits = Hits(hero);
        var perCoefficient = DamagePerCoefficient(ctx, hero, hits);
        hero.Auras.Apply(aura, ctx.CurrentTime);
        hero.Soulbrand.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.Auras.Remove(aura, ctx.CurrentTime);
        RunTo(ctx, 3.1);
        hits.Clear();
        hero.Soulbrand.Execute(ctx, ctx.ActiveEnemies[0]);
        RunTo(ctx, 6.1);
        Assert.Equal(3.019, Normal(hits.Single(h => h.Id == 1001315)) / perCoefficient, 6);
    }

    [Theory]
    [InlineData(false, 1.2, 0.6 * 1.2)]
    [InlineData(true, 0.0, 1.2)]
    public void A_Grand_Design_With_A_Cast_Time_Has_The_0_6_Of_Overcharged_And_The_1_2_Of_1334(bool grandProliferation, double castSeconds, double power)
    {
        var (ctx, hero, _) = Fight(grandProliferation ? [GrandProliferation.TalentId] : []);
        var hits = Hits(hero);
        var perCoefficient = DamagePerCoefficient(ctx, hero, hits);
        hero.GainRunes(6, ctx);
        hero.Auras.Apply(RunicProliferation.Buff, ctx.CurrentTime);
        foreach (var rune in hero.Abilities.OfType<RuneAbility>()) rune.Held = true;
        Assert.Equal(castSeconds, hero.LuminousBarrier.GetAdjustedCastTime(ctx.CurrentTime).TotalSeconds, 9);
        var heals = Heals(hero);
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        var runes = heals.Where(h => h.Id == RuneOfRenewal.AbilityId).ToList();
        Assert.Equal(4, runes.Count);
        Assert.All(runes, h => Assert.Equal(8.971 * Int(hero) * power, h.Raw, 6));
        hero.LuminousBarrier.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.All(ctx.Party, m => Assert.Equal(12.128 * Int(hero) * power, m.AbsorbAmount(ctx.CurrentTime), 6));
        hero.Soulbrand.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(3 * 3.019 * power, Normal(hits.Single(h => h.Id == 1002432)) / perCoefficient, 6);
        RunTo(ctx, 3.1);
        Assert.Equal(3.019 * power, Normal(hits.Single(h => h.Id == 1001315)) / perCoefficient, 6);
    }

    [Theory]
    [InlineData(false, 0.6 * 1.2)]
    [InlineData(true, 1.2)]
    public void Grand_Proliferation_Leaves_Out_The_0_6_Of_Overcharged_If_1334_Is_On_At_The_Start_Of_The_Cast(bool atStart, double power)
    {
        foreach (var logId in new[] { RuneOfRenewal.AbilityId, LuminousBarrier.AbilityId, Soulbrand.AbilityId })
        {
            var (ctx, hero, _) = Fight(GrandProliferation.TalentId);
            var hits = Hits(hero);
            var perCoefficient = DamagePerCoefficient(ctx, hero, hits);
            var heals = Heals(hero);
            var rune = hero.Abilities.OfType<RuneAbility>().Single(a => a.Id == logId);
            rune.Held = true;
            if (atStart) hero.RunicProliferation.Execute(ctx, ctx.ActiveEnemies[0]);
            Assert.Equal(atStart, rune.GetAdjustedCastTime(ctx.CurrentTime) == SimTime.Zero);
            Assert.True(ctx.BeginCast(hero, rune, ctx.ActiveEnemies[0], hold: true).Succeeded);
            RunTo(ctx, 0.5);
            Assert.Equal(!atStart, hero.CurrentCast != null);
            if (!atStart) Assert.True(ctx.BeginCast(hero, hero.RunicProliferation, ctx.ActiveEnemies[0]).Succeeded);
            RunTo(ctx, 2.0);
            if (rune is RuneOfRenewal) Assert.Equal(8.971 * Int(hero) * power, heals.First(h => h.Id == RuneOfRenewal.AbilityId).Raw, 6);
            else if (rune is LuminousBarrier) Assert.All(ctx.Party, m => Assert.Equal(12.128 * Int(hero) * power, m.AbsorbAmount(ctx.CurrentTime), 6));
            else Assert.Equal(3 * 3.019 * power, Normal(hits.Single(h => h.Id == 1002432)) / perCoefficient, 6);
        }
    }

    [Fact]
    public void The_Grand_Designs_0_6_Stays_On_Each_Tick_Of_Soulbrands_Dot_1315()
    {
        var (ctx, hero, _) = Fight();
        var hits = Hits(hero);
        var perCoefficient = DamagePerCoefficient(ctx, hero, hits);
        hero.Soulbrand.Held = true;
        hero.Soulbrand.Execute(ctx, ctx.ActiveEnemies[0]);
        hero.Soulbrand.Held = false;
        Assert.Equal(3 * 3.019 * 0.6, Normal(hits.Single(h => h.Id == 1002432)) / perCoefficient, 6);
        RunTo(ctx, 3.1);
        Assert.Equal(3.019 * 0.6, Normal(hits.Last(h => h.Id == 1001315)) / perCoefficient, 6);
        hero.Auras.Apply(RunicProliferation.Buff, ctx.CurrentTime);
        RunTo(ctx, 6.1);
        Assert.Equal(3.019 * 0.6 * 1.2, Normal(hits.Last(h => h.Id == 1001315)) / perCoefficient, 6);
        Assert.Equal(2, hits.Count(h => h.Id == 1001315));
    }

    [Theory]
    [InlineData(1002294, 1, false, 1.5, 1.5)]
    [InlineData(1002294, 2, true, 1.5, 1.5)]
    [InlineData(1002294, 0, true, 1.0, 1.5)]
    [InlineData(1001334, 1, false, 1.2, 1.2)]
    [InlineData(1001334, 1, true, 1.2, 1.2)]
    [InlineData(1001334, 0, true, 1.0, 1.2)]
    public void Dawnbreaker_Orbs_Heal_1310_Has_A_Buff_Of_The_Cast_Or_The_Heal_Once_And_Its_Damage_1311_The_Casts(int buff, int stacks, bool atHeal, double cast, double heal)
    {
        var (ctx, hero, _) = Fight([], [5898]);
        for (var i = 2; i <= 9; i++) ctx.AddEnemy(i, 1, "Enemy", maxHealth: 100_000_000);
        var aura = PowerBuff(buff);
        var hits = Hits(hero);
        var perCoefficient = DamagePerCoefficient(ctx, hero, hits);
        hits.Clear();
        var heals = Heals(hero);
        var healsOfTheFirstHalf = 0;
        var healsOfTheSecondHalf = 0;
        for (var orb = 0; orb < 8; orb++)
        {
            var start = orb * 6.0;
            RunTo(ctx, start);
            if (stacks > 0) hero.Auras.Apply(aura, ctx.CurrentTime, stacks: stacks);
            hero.DawnbreakerOrb.Execute(ctx, ctx.ActiveEnemies[0]);
            hero.Auras.Remove(aura, ctx.CurrentTime);
            heals.Clear();
            if (atHeal) hero.Auras.Apply(aura, ctx.CurrentTime);
            RunTo(ctx, start + 2.55);
            Assert.All(heals, h => Assert.Equal(7.225 * hero.DawnbreakerOrb.HealScale(h.Member) * heal, h.Raw / Int(hero), 6));
            healsOfTheFirstHalf += heals.Count;
            heals.Clear();
            hero.Auras.Remove(aura, ctx.CurrentTime);
            RunTo(ctx, start + 5.5);
            Assert.All(heals, h => Assert.Equal(7.225 * hero.DawnbreakerOrb.HealScale(h.Member) * cast, h.Raw / Int(hero), 6));
            healsOfTheSecondHalf += heals.Count;
        }
        Assert.NotEqual(0, healsOfTheFirstHalf);
        Assert.NotEqual(0, healsOfTheSecondHalf);
        Assert.NotEmpty(hits);
        Assert.All(hits, h => Assert.Equal(5.328 * 2.5 * cast, Normal(h) / perCoefficient, 6));
    }

    [Fact]
    public void Resplendent_Dawn_Raises_Dawnflare_Heals_The_Runes_And_Shortens_Its_Cast()
    {
        var (ctx, hero, _) = Fight([], [5900]);
        var (plainCtx, plain, _) = Fight();
        var heals = Heals(hero);
        var hits = Hits(hero);
        var plainHits = Hits(plain);
        var maxBefore = ctx.HeroMember.Health.Max;
        hero.RuneOfRenewal.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(maxBefore * 1.05, ctx.HeroMember.Health.Max, 6);
        heals.Clear();
        hero.Dawnflare.Execute(ctx, ctx.ActiveEnemies[0]);
        plain.Dawnflare.Execute(plainCtx, plainCtx.ActiveEnemies[0]);
        var hit = hits.Single(h => h.Id == Dawnflare.AbilityId);
        var plainHit = plainHits.Single(h => h.Id == Dawnflare.AbilityId);
        Assert.True(hit.Crit == plainHit.Crit, $"{hit} {plainHit}");
        Assert.Equal(1.5, hit.Amount / Int(hero) / (plainHit.Amount / Int(plain)), 6);
        var heal = heals.Single(h => h.Id == Dawnflare.AbilityId);
        Assert.Equal(ctx.HeroMember, heal.Member);
        Assert.Equal(hit.Amount * 0.5, heal.Raw, 6);
        for (var i = 0; i < 6; i++) hero.Dawnflare.Execute(ctx, ctx.ActiveEnemies[0]);
        Assert.Equal(1.0, hero.Dawnflare.GetAdjustedCastTime(ctx.CurrentTime).TotalSeconds, 6);
        Assert.Equal(1.5, plain.Dawnflare.GetAdjustedCastTime(plainCtx.CurrentTime).TotalSeconds, 6);
    }
}
