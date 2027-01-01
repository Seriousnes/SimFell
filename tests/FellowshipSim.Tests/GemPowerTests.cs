using FellowshipSim.Core.Customization.Gems;
using FellowshipSim.Core.Customization.RelicPassives;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class GemPowerTests
{
    private static EnemyFightSetup Fight(CharacterBuild build, bool deaths = true)
    {
        build.Hero = "Rime";
        build.Stamina = 500;
        build.Armor = 539;
        var hero = HeroImporter.Import(build);
        var ctx = new SimulationContext(hero) { Deaths = deaths };
        ctx.Outcomes = new ScriptedIncomingHits(ctx.Outcomes);
        var enemy = ctx.AddEnemy(1, 1, "Enemy");
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        return new EnemyFightSetup(ctx, enemy);
    }

    private static CharacterBuild Gem(GemColor color, double power)
    {
        var build = new CharacterBuild();
        build.GemPower[color] = power;
        return build;
    }

    private static IncomingHit Hit(EnemyTarget enemy, double amount, DamageSchool school = DamageSchool.Physical,
        EffectCalculationFlags flags = TestFlags.NoRoll) => new(enemy, 1, "Attack", amount, school, flags);

    private static void Lose(SimulationContext ctx, double share) => ctx.HeroMember.Health.Lose(share * ctx.HeroMember.Health.Max, ctx);

    private static bool Within(double expected, double actual) => Math.Abs(expected - actual) <= 0.005;

    private static CharacterBuild Hasted(GemColor color, double power)
    {
        var build = Gem(color, power);
        build.HasteRating = 200;
        build.ExpertiseRating = 200;
        return build;
    }

    private static List<HealTick> Heals(SimulationContext ctx)
    {
        var ticks = new List<HealTick>();
        ctx.Player.OnHealingDone += (done, _, member, at) =>
            ticks.Add(new HealTick(at.CurrentTime.TotalSeconds, (done.Amount + done.Overheal) / member.Health.Max));
        return ticks;
    }

    private static void Kill(SimulationContext ctx, EnemyTarget enemy)
    {
        ctx.Player.TriggerDamageDealt(new DamageContext(ctx.Player, enemy, 1, "Attack", TallyName.Of("Attack"), 1, false, ctx.CurrentTime, ctx));
        ctx.RemoveEnemy(enemy, defeated: true);
    }

    private static double Share(SimulationContext ctx) => ctx.HeroMember.Health.Share;

    [Theory]
    [InlineData(800, 120)]
    public void Stoics_Teachings_Reached_In_A_Fight_Adds_Its_Armor_To_A_Hit(double power, double armor)
    {
        var (ctx, enemy) = Fight(Gem(GemColor.Diamond, 100));
        Assert.Equal(539, ctx.MemberStat(ctx.HeroMember, StatType.Armor));
        ctx.Player.Gems[0].ChangePower(power, SimTime.Zero);

        Assert.Equal(539 + armor, ctx.MemberStat(ctx.HeroMember, StatType.Armor));
        Assert.Equal(1000 * DamageTakenFormula.ArmorMultiplier(539 + armor),
            ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 1000, flags: EffectCalculationFlags.Armor)).Amount, 6);
    }

    [Theory]
    [InlineData(100, 0)]
    [InlineData(150, 40)]
    [InlineData(799, 40)]
    [InlineData(800, 120)]
    public void Stoics_Teachings_Armor_Is_The_Nodes_At_The_Power(double power, double armor) =>
        Assert.Equal(armor, Diamond.StoicsTeachingsArmorAt(power));

    [Fact]
    public void A_Bound_Stoics_Teachings_Leaves_The_Builds_Armor_As_It_Is()
    {
        var (ctx, _) = Fight(Gem(GemColor.Diamond, 800));
        Assert.Equal(539, ctx.MemberStat(ctx.HeroMember, StatType.Armor));
    }

    [Theory]
    [InlineData(1250, 1.09)]
    public void Titans_Blood_Raises_Stamina_And_So_Max_Health(double power, double multiplier)
    {
        var plain = Fight(new CharacterBuild());
        var (ctx, _) = Fight(Gem(GemColor.Ruby, power));

        Assert.Equal(multiplier, 1.0 + ctx.Player.Stats.StaminaIncrease, 9);
        var record = ctx.Player.Record;
        Assert.Equal(record.BaseMaxHealth(ctx.Player.Stats.Stamina * multiplier), ctx.HeroMember.Health.Max, 6);
        Assert.Equal(ctx.Player.Stats.Stamina * multiplier, ctx.Player.Stats.TotalStamina, 6);
        Assert.True(ctx.HeroMember.Health.Max > plain.Context.HeroMember.Health.Max);
    }

    [Theory]
    [InlineData(220, 0.92)]
    [InlineData(1000, 0.76)]
    public void Tranquil_Resolve_Reduces_Magic_Damage_After_A_Magic_Hit_For_6_Seconds_And_Locks_For_20(double power, double multiplier)
    {
        var (ctx, enemy) = Fight(Gem(GemColor.Diamond, power), deaths: false);
        var magic = ctx.MemberStat(ctx.HeroMember, StatType.MagicalIncomingDamageMultiplier);
        Assert.Equal(1.0, magic);

        Assert.Equal(1000, ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 1000)).Amount, 6);
        Assert.Equal(1.0, ctx.MemberStat(ctx.HeroMember, StatType.MagicalIncomingDamageMultiplier));
        Assert.Equal(1000, ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 1000, DamageSchool.Magic)).Amount, 6);
        Assert.Equal(multiplier, ctx.MemberStat(ctx.HeroMember, StatType.MagicalIncomingDamageMultiplier), 9);
        Assert.Equal(1000 * multiplier, ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 1000, DamageSchool.Magic)).Amount, 6);
        Assert.Equal(1000, ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 1000)).Amount, 6);

        ctx.RunUntil(SimTime.FromSeconds(7));
        Assert.Equal(1.0, ctx.MemberStat(ctx.HeroMember, StatType.MagicalIncomingDamageMultiplier));
        ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 1000, DamageSchool.Magic));
        Assert.Equal(1.0, ctx.MemberStat(ctx.HeroMember, StatType.MagicalIncomingDamageMultiplier));
        ctx.RunUntil(SimTime.FromSeconds(20.5));
        ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 1000, DamageSchool.Magic));
        Assert.Equal(multiplier, ctx.MemberStat(ctx.HeroMember, StatType.MagicalIncomingDamageMultiplier), 9);
    }

    [Fact]
    public void Tranquil_Resolve_Is_Not_Given_By_A_Hit_That_Missed()
    {
        var (ctx, enemy) = Fight(Gem(GemColor.Diamond, 220));
        ((ScriptedIncomingHits)ctx.Outcomes).Outcome = IncomingHitOutcome.Miss;
        ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 1000, DamageSchool.Magic));
        Assert.Equal(1.0, ctx.MemberStat(ctx.HeroMember, StatType.MagicalIncomingDamageMultiplier));
    }

    [Theory]
    [InlineData(1000, 0.35, 0.91)]
    [InlineData(1000, 0.349, 0.91)]
    [InlineData(1000, 0.04, 1.0)]
    [InlineData(220, 0.35, 0.97)]
    public void Resonating_Soul_Reduces_Damage_By_Each_10_Percent_Of_Missing_Health(double power, double missing, double multiplier)
    {
        var (ctx, enemy) = Fight(Gem(GemColor.Sapphire, power), deaths: false);
        var baseMultiplier = ctx.MemberStat(ctx.HeroMember, StatType.IncomingDamageMultiplier);
        Lose(ctx, missing);

        Assert.Equal(baseMultiplier * multiplier, ctx.MemberStat(ctx.HeroMember, StatType.IncomingDamageMultiplier), 9);
        var hit = ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 1000)).Amount;
        Assert.Equal(1000 * baseMultiplier * multiplier, hit, 6);
    }

    [Fact]
    public void Resonating_Soul_Follows_Every_Health_Change_Up_And_Down()
    {
        var (ctx, _) = Fight(Gem(GemColor.Sapphire, 1000), deaths: false);
        var baseMultiplier = ctx.MemberStat(ctx.HeroMember, StatType.IncomingDamageMultiplier);
        Lose(ctx, 0.5);
        Assert.Equal(baseMultiplier * 0.85, ctx.MemberStat(ctx.HeroMember, StatType.IncomingDamageMultiplier), 9);
        ctx.HeroMember.Health.Restore(0.3 * ctx.HeroMember.Health.Max, ctx);
        Assert.Equal(baseMultiplier * 0.94, ctx.MemberStat(ctx.HeroMember, StatType.IncomingDamageMultiplier), 9);
        ctx.HeroMember.Health.Restore(0.3 * ctx.HeroMember.Health.Max, ctx);
        Assert.Equal(baseMultiplier, ctx.MemberStat(ctx.HeroMember, StatType.IncomingDamageMultiplier), 9);
    }

    [Theory]
    [InlineData(220, 0.007)]
    [InlineData(1000, 0.021)]
    public void Unyielding_Vitality_Heals_A_Share_Of_Max_Health_Every_2_Seconds_Over_Haste_In_Combat(double power, double share)
    {
        var (ctx, enemy) = Fight(Hasted(GemColor.Ruby, power));
        var ticks = Heals(ctx);
        Lose(ctx, 0.5);
        var period = 2.0 / (1.0 + ctx.Player.GetHaste(SimTime.Zero));
        Assert.InRange(period, 1.0, 1.9);

        ctx.RunUntil(SimTime.FromSeconds(3 * period + 0.1));
        Assert.Equal([period, 2 * period, 3 * period], ticks.Select(tick => tick.Seconds), Within);
        Assert.All(ticks, tick => Assert.Equal(share, tick.Share, 9));
        ctx.RemoveEnemy(enemy, defeated: true);
        ctx.RunUntil(SimTime.FromSeconds(10 * period));
        Assert.Equal(3, ticks.Count);
    }

    [Theory]
    [InlineData(220, 0.01)]
    [InlineData(1000, 0.03)]
    public void Reapers_Reprieve_Heals_A_Share_Of_Max_Health_Times_Expertise_Every_1_5_Seconds_Over_Haste_For_18_Seconds(double power, double share)
    {
        var (ctx, enemy) = Fight(Hasted(GemColor.Amethyst, power));
        Lose(ctx, 0.9);
        var ticks = Heals(ctx);
        var tick = share * (1.0 + ctx.Player.Expertise(SimTime.Zero));
        var period = Math.Round(1.5 / (1.0 + ctx.Player.GetHaste(SimTime.Zero)), 3);
        Assert.InRange(period, 0.8, 1.4);

        Kill(ctx, enemy);
        ctx.RunUntil(SimTime.FromSeconds(30));
        var full = (int)(18.0 / period);
        Assert.Equal(full + 1, ticks.Count);
        Assert.Equal(Enumerable.Range(1, full).Select(number => number * period), ticks.Take(full).Select(heal => heal.Seconds), Within);
        Assert.All(ticks.Take(full), heal => Assert.Equal(tick, heal.Share, 9));
        Assert.Equal(tick * (18.0 / period - full), ticks[^1].Share, 3);
        Assert.Equal(18.0, ticks[^1].Seconds, 0.05);
    }

    [Fact]
    public void A_Second_Death_Gives_Reapers_Reprieve_18_Seconds_More_And_Keeps_Its_Ticks_Times()
    {
        var (ctx, enemy) = Fight(Hasted(GemColor.Amethyst, 220));
        var second = ctx.AddEnemy(2, 1, "Second");
        Lose(ctx, 0.9);
        var ticks = Heals(ctx);
        var period = Math.Round(1.5 / (1.0 + ctx.Player.GetHaste(SimTime.Zero)), 3);

        Kill(ctx, enemy);
        ctx.RunUntil(SimTime.FromSeconds(4.7 * period));
        Kill(ctx, second);
        ctx.RunUntil(SimTime.FromSeconds(60));
        Assert.Equal(5 * period, ticks[4].Seconds, 0.005);
        Assert.Equal(4.7 * period + 18.0, ticks[^1].Seconds, 0.05);
    }

    [Fact]
    public void An_Enemy_The_Hero_Has_Not_Damaged_Gives_No_Reapers_Reprieve()
    {
        var (ctx, enemy) = Fight(Gem(GemColor.Amethyst, 220));
        Lose(ctx, 0.9);
        var ticks = Heals(ctx);

        ctx.RemoveEnemy(enemy, defeated: true);
        ctx.RunUntil(SimTime.FromSeconds(30));
        Assert.Empty(ticks);
    }

    [Fact]
    public void Reapers_Reprieve_Of_A_Hero_Hurt_Later_Heals_For_The_Time_Left()
    {
        var (ctx, enemy) = Fight(Hasted(GemColor.Amethyst, 220));
        Kill(ctx, enemy);
        ctx.RunUntil(SimTime.FromSeconds(5.0));
        var ticks = Heals(ctx);

        Lose(ctx, 0.5);
        ctx.RunUntil(SimTime.FromSeconds(30));
        var period = Math.Round(1.5 / (1.0 + ctx.Player.GetHaste(SimTime.Zero)), 3);
        Assert.Equal(0.01 * (1.0 + ctx.Player.Expertise(SimTime.Zero)) * 13.0 / period, ticks.Sum(heal => heal.Share), 3);
        Assert.Equal(18.0, ticks[^1].Seconds, 0.05);
    }

    [Theory]
    [InlineData(220, 0.08)]
    [InlineData(1000, 0.24)]
    public void Rogues_Resurgence_Heals_By_Expertise_Under_Half_Health_Once_Every_20_Seconds(double power, double percent)
    {
        var (ctx, _) = Fight(Gem(GemColor.Topaz, power));
        var share = percent * (1.0 + ctx.Player.Expertise(SimTime.Zero));
        var max = ctx.HeroMember.Health.Max;

        Lose(ctx, 0.4);
        Assert.Equal(0.6, Share(ctx), 9);
        Lose(ctx, 0.2);
        Assert.Equal(0.4 + share, Share(ctx), 9);
        Lose(ctx, 0.1);
        Assert.Equal(0.3 + share, Share(ctx), 9);
        ctx.RunUntil(SimTime.FromSeconds(20.5));
        var before = Share(ctx);
        Lose(ctx, 0.1);
        Assert.Equal(before - 0.1 + share, Share(ctx), 9);
        Assert.Equal(max, ctx.HeroMember.Health.Max);
    }

    [Theory]
    [InlineData(220, 0.05)]
    [InlineData(1000, 0.15)]
    public void Sentinels_Bastion_Absorbs_A_Share_Of_Max_Health_At_Half_Damage_Every_60_Seconds(double power, double share)
    {
        var (ctx, enemy) = Fight(Gem(GemColor.Emerald, power));
        var max = ctx.HeroMember.Health.Max;

        Assert.Empty(ctx.HeroMember.Absorbs);
        ctx.RunUntil(SimTime.FromSeconds(0.001));
        var firstHit = ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 0));
        Assert.Equal(0, firstHit.Amount);
        var absorb = Assert.Single(ctx.HeroMember.Absorbs);
        const double expertise = 1.0;
        Assert.True(ctx.Player.Expertise(SimTime.Zero) > 0.0);
        Assert.Equal(share * max, absorb.Amount, 6);
        Assert.Equal(power >= 1000 ? "Sentinel's Bastion - II" : "Sentinel's Bastion", absorb.Ability?.Name);
        Assert.Equal(power >= 1000 ? 347 : 346, absorb.Ability?.Id);
        Assert.Equal(0.5, absorb.ConsumptionScaler);
        Assert.Equal(power >= 1000 ? Emerald.SentinelsBastionIIEffectId : Emerald.SentinelsBastionEffectId, absorb.EffectId);
        var taken = ctx.DealDamageTo(ctx.HeroMember, Hit(enemy, 100));
        Assert.Equal(100, taken.Absorbed, 6);
        Assert.Equal(0, taken.Amount, 6);
        Assert.Equal(share * max * expertise - 50, ctx.HeroMember.AbsorbAmount(ctx.CurrentTime), 6);
        ctx.RunUntil(SimTime.FromSeconds(60.5));
        Assert.Equal(share * max * expertise, ctx.HeroMember.AbsorbAmount(ctx.CurrentTime), 6);
    }

    [Fact]
    public void Gilded_Broach_Heals_40_Percent_Of_Max_Health_By_Expertise_When_Dipping_To_20_Percent_Once_Every_180_Seconds()
    {
        var (ctx, _) = Fight(new CharacterBuild { Relic1ItemId = GildedBroach.RelicItemId });
        ctx.Outcomes = new ScriptedHeals(ctx.Outcomes);
        var heal = 0.4 * (1.0 + ctx.Player.Expertise(SimTime.Zero));

        Lose(ctx, 0.7);
        Assert.Equal(0.3, Share(ctx), 9);
        Lose(ctx, 0.1);
        Assert.Equal(0.2 + heal, Share(ctx), 9);
        Assert.Equal(0.4, GildedBroach.Constants.HealMaxHealthFraction);
        Assert.Equal(0.2, GildedBroach.Constants.HealthThreshold);

        Lose(ctx, 0.05 + heal);
        Assert.Equal(0.15, Share(ctx), 9);
        ctx.RunUntil(SimTime.FromSeconds(179));
        ctx.HeroMember.Health.Restore(0.1 * ctx.HeroMember.Health.Max, ctx);
        Lose(ctx, 0.1);
        Assert.Equal(0.15, Share(ctx), 9);
        ctx.RunUntil(SimTime.FromSeconds(181));
        ctx.HeroMember.Health.Restore(0.1 * ctx.HeroMember.Health.Max, ctx);
        Lose(ctx, 0.1);
        Assert.Equal(0.15 + heal, Share(ctx), 9);
        Assert.Equal(180, GildedBroach.RelicPassiveCooldown);
    }

    [Fact]
    public void Gilded_Broach_Heals_At_A_Loss_Below_20_Percent_After_Its_Cooldown_By_Ability_2328()
    {
        var (ctx, _) = Fight(new CharacterBuild { Relic1ItemId = GildedBroach.RelicItemId });
        ctx.Outcomes = new ScriptedHeals(ctx.Outcomes);
        var heal = 0.4 * (1.0 + ctx.Player.Expertise(SimTime.Zero));

        Lose(ctx, 0.8);
        Lose(ctx, 0.05 + heal);
        Assert.Equal(0.15, Share(ctx), 9);
        ctx.RunUntil(SimTime.FromSeconds(181));
        Assert.Equal(0.15, Share(ctx), 9);
        Lose(ctx, 0.05);
        Assert.Equal(0.1 + heal, Share(ctx), 9);
    }

    [Fact]
    public void Might_Of_The_Minotaur_Is_Up_Only_Above_80_Percent_Health()
    {
        var (ctx, _) = Fight(Gem(GemColor.Ruby, 80), deaths: false);
        var aura = Ruby.AllNodes[0].Grants!;
        bool Up() => ctx.Player.Auras.HasAura(aura, ctx.CurrentTime);

        Assert.True(Up());
        Lose(ctx, 0.19);
        Assert.True(Up());
        Lose(ctx, 0.02);
        Assert.False(Up());
        ctx.HeroMember.Health.Restore(0.05 * ctx.HeroMember.Health.Max, ctx);
        Assert.True(Up());
    }

    [Fact]
    public void A_Fight_Without_Hits_Keeps_The_Hero_At_Full_Health_With_Every_Power_On()
    {
        var build = new CharacterBuild();
        foreach (var color in Enum.GetValues<GemColor>()) build.GemPower[color] = 1000;
        build.Relic1ItemId = GildedBroach.RelicItemId;
        var (ctx, _) = Fight(build);

        ctx.RunUntil(SimTime.FromSeconds(300));
        Assert.Equal(1.0, Share(ctx), 9);
        Assert.True(ctx.Player.Auras.HasAura(Ruby.AllNodes[5].Grants!, ctx.CurrentTime));
    }

    [Fact]
    public void A_Hit_That_Kills_The_Hero_Gives_No_Gilded_Broach_Heal()
    {
        var (ctx, _) = Fight(new CharacterBuild { Relic1ItemId = GildedBroach.RelicItemId });

        Lose(ctx, 1.1);
        Assert.True(ctx.HeroMember.Health.IsDead);
        Assert.Equal(0.0, Share(ctx));
    }
}
