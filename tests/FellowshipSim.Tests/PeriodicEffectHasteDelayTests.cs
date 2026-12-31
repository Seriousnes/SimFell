using FellowshipSim.Core.Customization.WeaponAbilities;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Ardeos;
using FellowshipSim.Core.Heroes.Ardeos.Abilities;
using FellowshipSim.Core.Heroes.Gunde.Abilities;
using FellowshipSim.Core.Heroes.Vigour.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class PeriodicEffectHasteDelayTests
{
    private const double Period = 3.0;
    private const double Frame = 1.0 / 30.0;
    private const double Gain = 0.1;
    private const int LogId = 1_999_003;

    private sealed class LoggedTicks(IOutcomeSource inner, double at, int damageLogId = LogId, double before = Period + 0.5) : OutcomeSourceDecorator(inner)
    {
        public override SimTime TickAt(in TickRequest tick, SimulationContext ctx)
        {
            if (tick.DamageLogId != damageLogId || tick.Scheduled.TotalSeconds > before) return base.TickAt(tick, ctx);
            ctx.CurrentPeriodicEffect!.NextTickIsLogged = true;
            return SimTime.FromSeconds(at);
        }
    }

    private sealed class LateHits(IOutcomeSource inner, int hitId, double seconds) : OutcomeSourceDecorator(inner)
    {
        public override HitOutcome ResolveHit(in HitRequest hit, SimulationContext ctx) =>
            hit.AbilityId == hitId ? base.ResolveHit(hit, ctx) with { LandingDelay = SimTime.FromSeconds(seconds) } : base.ResolveHit(hit, ctx);
    }

    [Fact]
    public void Haste_Tags_Of_Dot_And_Hot_Effects_By_The_EffectTags_Of_The_Export()
    {
        Assert.Equal(TickHaste.Rate | TickHaste.Delay, GamePeriodicEffects.HasteByEffect[63]);
        Assert.Equal(TickHaste.Rate | TickHaste.Delay, GamePeriodicEffects.HasteByEffect[2724]);
        Assert.Equal(TickHaste.Delay, GamePeriodicEffects.HasteByEffect[3231]);
        Assert.Equal(TickHaste.Delay, GamePeriodicEffects.HasteByEffect[1826]);
        Assert.Equal(TickHaste.None, GamePeriodicEffects.HasteByEffect[3237]);
        Assert.False(GamePeriodicEffects.HasteByEffect.ContainsKey(1556));
    }

    [Theory]
    [InlineData(TickHaste.Rate | TickHaste.Delay, true)]
    [InlineData(TickHaste.Rate | TickHaste.Delay, false)]
    [InlineData(TickHaste.Delay, true)]
    [InlineData(TickHaste.Delay, false)]
    [InlineData(TickHaste.Rate, true)]
    [InlineData(TickHaste.Rate, false)]
    [InlineData(TickHaste.None, true)]
    [InlineData(TickHaste.None, false)]
    public void A_Haste_Change_Rates_And_Delays_The_Tick_By_The_Effects_Tag(TickHaste tickHaste, bool damageOverTime)
    {
        var (hero, ctx, enemy) = Fight("rime");
        var before = hero.GetHaste(SimTime.Zero);
        var ticks = Begin(ctx, hero, enemy, tickHaste, damageOverTime);
        ctx.RunUntil(SimTime.FromSeconds(0.5));
        hero.Auras.Apply(Haste(), ctx.CurrentTime);
        var after = hero.GetHaste(ctx.CurrentTime);

        ctx.RunUntil(SimTime.FromSeconds(8.0));

        var delay = tickHaste.HasFlag(TickHaste.Delay) ? Frame : 0.0;
        var follows = tickHaste.HasFlag(TickHaste.Rate);
        var first = follows ? 0.5 + (Period - (0.5 - delay) * (1.0 + before)) / (1.0 + after) : Period + delay;
        Assert.Equal(first, ticks[0], 0.003);
        Assert.Equal(first + (follows ? Period / (1.0 + after) : Period), ticks[1], 0.005);
    }

    [Theory]
    [InlineData(0.501, 0.52, 1)]
    [InlineData(0.501, 0.55, 2)]
    public void Two_Haste_Changes_In_One_Server_Frame_Delay_The_Tick_Once(double first, double second, int delays)
    {
        var (hero, ctx, enemy) = Fight("rime");
        var ticks = Begin(ctx, hero, enemy, TickHaste.Delay, damageOverTime: true);
        foreach (var at in new[] { first, second })
        {
            ctx.RunUntil(SimTime.FromSeconds(at));
            hero.Auras.Apply(Haste(), ctx.CurrentTime);
        }

        ctx.RunUntil(SimTime.FromSeconds(4.0));

        Assert.Equal(Period + delays * Frame, ticks[0], 0.003);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void A_Spent_Stack_Of_Haste_Delays_The_Tick_And_An_Expired_One_Does_Not(bool spent, int delays)
    {
        var (hero, ctx, enemy) = Fight("rime");
        var haste = Haste(spent ? 0.0 : 1.0) with { ExpiryRemovesOneStack = true };
        hero.Auras.Apply(haste, ctx.CurrentTime, stacks: 2);
        var full = hero.GetHaste(ctx.CurrentTime);
        var ticks = Begin(ctx, hero, enemy, TickHaste.Delay, damageOverTime: true);
        ctx.RunUntil(SimTime.FromSeconds(1.5));
        if (spent) hero.Auras.ConsumeStack(haste, ctx.CurrentTime);
        Assert.True(hero.GetHaste(ctx.CurrentTime) < full);

        ctx.RunUntil(SimTime.FromSeconds(Period + 0.2));

        Assert.Equal(Period + delays * Frame, ticks[0], 0.003);
    }

    [Fact]
    public void A_Logged_Expiry_Of_A_Haste_Aura_Has_No_Delay()
    {
        var (hero, ctx, enemy) = Fight("rime");
        hero.Auras.Apply(Haste(), ctx.CurrentTime);
        var held = hero.GetHaste(ctx.CurrentTime);
        var ticks = Begin(ctx, hero, enemy, TickHaste.Delay, damageOverTime: true);
        ctx.RunUntil(SimTime.FromSeconds(1.5));
        hero.Auras.Expire(Haste(), ctx.CurrentTime);
        Assert.True(hero.GetHaste(ctx.CurrentTime) < held);

        ctx.RunUntil(SimTime.FromSeconds(Period + 0.2));

        Assert.Equal(Period, ticks[0], 0.003);
    }

    [Fact]
    public void A_Haste_Change_In_Another_Effects_Tick_Has_No_Delay()
    {
        var (hero, ctx, enemy) = Fight("rime");
        var ticks = Begin(ctx, hero, enemy, TickHaste.Delay, damageOverTime: true);
        PeriodicEffect.BeginHasted(ctx, hero, "Other", 1.0, 0.7, tickOnStart: false, partialFinalTick: false,
            onTick: (c, _) => hero.Auras.Apply(Haste(), c.CurrentTime), tickHaste: TickHaste.Rate);

        ctx.RunUntil(SimTime.FromSeconds(4.0));

        Assert.Equal(1, hero.Auras.GetStacks(Haste(), ctx.CurrentTime));
        Assert.Equal(Period, ticks[0], 0.003);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Logged_Tick_Keeps_Its_Time_After_A_Haste_Change(bool damageOverTime)
    {
        var (hero, ctx, enemy) = Fight("rime");
        ctx.Outcomes = new LoggedTicks(ctx.Outcomes, 2.9);
        var ticks = Begin(ctx, hero, enemy, TickHaste.Rate | TickHaste.Delay, damageOverTime);
        ctx.RunUntil(SimTime.FromSeconds(0.5));
        hero.Auras.Apply(Haste(), ctx.CurrentTime);

        ctx.RunUntil(SimTime.FromSeconds(2.95));

        Assert.Equal(2.9, Assert.Single(ticks), 3);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Logged_Tick_At_Its_Due_Time_Keeps_That_Time_After_A_Haste_Change(bool damageOverTime)
    {
        var (hero, ctx, enemy) = Fight("rime");
        ctx.Outcomes = new LoggedTicks(ctx.Outcomes, Period);
        var ticks = Begin(ctx, hero, enemy, TickHaste.Delay, damageOverTime);
        ctx.RunUntil(SimTime.FromSeconds(0.5));
        hero.Auras.Apply(Haste(), ctx.CurrentTime);

        ctx.RunUntil(SimTime.FromSeconds(Period + 0.1));

        Assert.Equal(Period, Assert.Single(ticks), 3);
    }

    [Fact]
    public void Rend_Ticks_At_Its_Logged_Time()
    {
        const double logged = 2.8;
        var (hero, ctx, enemy) = Fight("gunde");
        ctx.Outcomes = new LoggedTicks(ctx.Outcomes, logged, Rend.AbilityId);
        var ticks = new List<double>();
        hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId == Rend.AbilityId) ticks.Add(ctx.CurrentTime.TotalSeconds);
        };
        ((Core.Heroes.Gunde.Gunde)hero).Rend.Apply(ctx, enemy, 1_000.0);

        ctx.RunUntil(SimTime.FromSeconds(logged + 0.1));

        Assert.Equal(logged, Assert.Single(ticks), 3);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_Ardeos_Dot_Is_Delayed_Once_And_Follows_Haste_By_Its_Tag(bool followsHaste)
    {
        var (imported, ctx, enemy) = Fight("ardeos");
        var hero = (Ardeos)imported;
        DamageOverTime dot = followsHaste
            ? hero.GetAbility<EngulfingFlames>()!.Dot
            : hero.GetAbility<FireBall>()!.Dot;
        Assert.Equal(followsHaste, dot.TickHaste.HasFlag(TickHaste.Rate));
        var ticks = new List<double>();
        hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId == dot.DamageLogId) ticks.Add(ctx.CurrentTime.TotalSeconds);
        };
        var before = hero.GetHaste(SimTime.Zero);
        hero.Dots.Apply(ctx, dot, enemy, pool: 1_000.0);
        const double at = 0.1;
        ctx.RunUntil(SimTime.FromSeconds(at));
        hero.Auras.Apply(Haste(), ctx.CurrentTime);
        hero.Auras.Apply(Haste(), ctx.CurrentTime);
        var after = hero.GetHaste(ctx.CurrentTime);

        ctx.RunUntil(SimTime.FromSeconds(dot.BasePeriod + 0.2));

        var expected = followsHaste ? at + (dot.BasePeriod - (at - Frame) * (1.0 + before)) / (1.0 + after) : dot.BasePeriod + Frame;
        Assert.Equal(expected, ticks[0], 0.003);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public void A_Tick_Rate_Change_Delays_The_Tick_Outside_The_Frames_Timers(bool inTimers, int delays)
    {
        var (hero, ctx, enemy) = Fight("rime");
        var ticks = new List<double>();
        var effect = PeriodicEffect.BeginHasted(ctx, hero, "Test Dot", 20.0, Period, tickOnStart: false, partialFinalTick: false,
            onTick: (c, _) => ticks.Add(c.CurrentTime.TotalSeconds), damageLogId: LogId, target: enemy, tickHaste: TickHaste.Delay);
        ctx.RunUntil(SimTime.FromSeconds(0.5));
        ctx.RunInFrame(inTimers, () => effect.ChangePeriod(Period / 2.0, delayed: true));

        ctx.RunUntil(SimTime.FromSeconds(4.0));

        Assert.Equal(0.5 + (Period - 0.5 + delays * Frame) / 2.0, ticks[0], 0.003);
        Assert.Equal(Period / 2.0, ticks[1] - ticks[0], 0.003);
    }

    [Fact]
    public void Wildfires_Start_Delays_A_Running_Dot_By_The_Scaler_Setter()
    {
        var (imported, ctx, enemy) = Fight("ardeos");
        var hero = (Ardeos)imported;
        var dot = hero.GetAbility<FireBall>()!.Dot;
        var ticks = TicksOf(ctx, hero, dot);
        hero.Dots.Apply(ctx, dot, enemy, pool: 1_000.0);
        const double at = 0.1;
        ctx.RunUntil(SimTime.FromSeconds(at));
        hero.Auras.Apply(Wildfire.Buff, ctx.CurrentTime);

        ctx.RunUntil(SimTime.FromSeconds(dot.BasePeriod + 0.2));

        Assert.Equal(at + (dot.BasePeriod - at + Frame) / 1.3, ticks[0], 0.003);
    }

    [Fact]
    public void An_Ardeos_Dot_Repeats_The_Tick_That_Changes_Haste_One_Server_Frame_Later()
    {
        var (imported, ctx, enemy) = Fight("ardeos");
        var hero = (Ardeos)imported;
        var dot = hero.GetAbility<FireBall>()!.Dot;
        var ticks = TicksOf(ctx, hero, dot, () => hero.Auras.Apply(Haste(), ctx.CurrentTime));
        hero.Dots.Apply(ctx, dot, enemy, pool: 1_000.0);

        ctx.RunUntil(SimTime.FromSeconds(2.0 * dot.BasePeriod + 0.02));

        Assert.Equal(3, ticks.Count);
        Assert.Equal(Frame, ticks[1] - ticks[0], 0.003);
        Assert.Equal(dot.BasePeriod, ticks[2] - ticks[0], 0.003);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void A_Late_Landing_Keeps_A_Ticks_Place_In_The_Frame(bool tickHit, int delays)
    {
        const int hitId = 1_999_004;
        var (hero, ctx, enemy) = Fight("rime");
        ctx.Outcomes = new LateHits(ctx.Outcomes, hitId, 0.2);
        var ticks = Begin(ctx, hero, enemy, TickHaste.Delay, damageOverTime: true);
        void Hit(SimulationContext context) => context.ApplyDamage(hero, enemy, 1.0, hitId, TallyName.Of("Late"), canCrit: false, 0.0, 1.0);
        hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId == hitId) hero.Auras.Apply(Haste(), ctx.CurrentTime);
        };
        if (tickHit)
        {
            PeriodicEffect.BeginHasted(ctx, hero, "Other", 1.0, 0.7, tickOnStart: false, partialFinalTick: false, onTick: (c, _) => Hit(c),
                damageLogId: hitId, target: enemy, tickHaste: TickHaste.Rate);
        }
        else ctx.Schedule(SimTime.FromSeconds(0.7), Hit, "Other");

        ctx.RunUntil(SimTime.FromSeconds(4.0));

        Assert.Equal(1, hero.Auras.GetStacks(Haste(), ctx.CurrentTime));
        Assert.Equal(Period + delays * Frame, ticks[0], 0.003);
    }

    [Fact]
    public void A_Second_Heal_Joins_The_Running_Hot_And_Keeps_Its_Haste_Period_By_CrAddToAndRecalculatePeriodicEffect()
    {
        var (hero, ctx, _) = Fight("vigour");
        hero.Auras.Apply(Haste(), ctx.CurrentTime);
        var period = 1.5 / (1.0 + hero.GetHaste(ctx.CurrentTime));
        var times = new List<double>();
        var amounts = new List<double>();
        hero.OnHealingDone += (done, _, _, c) =>
        {
            times.Add(c.CurrentTime.TotalSeconds);
            amounts.Add(done.Raw);
        };
        var hot = new AccumulatingHot(hero, hero.GetAbility<CircleOfLight>()!, "Test Hot", 2451, 12.0, 1.5);
        hot.Add(ctx, ctx.HeroMember, 800.0);
        ctx.RunUntil(SimTime.FromSeconds(0.5));
        hot.Add(ctx, ctx.HeroMember, 800.0);

        ctx.RunUntil(SimTime.FromSeconds(2.0 * period + 0.1));

        Assert.Equal(2, times.Count);
        Assert.Equal(period, times[0], 0.003);
        Assert.Equal(2.0 * period, times[1], 0.005);
        var ticksLeft = 9.0 - times[0] / 1.5;
        var newTicks = 8.0 + (2.0 - times[0]) / 1.5;
        Assert.All(amounts, amount => Assert.Equal((ticksLeft * 100.0 + 800.0) / newTicks, amount, 6));
    }

    [Fact]
    public void Grim_Carves_Spins_From_A_Looping_Timer_Of_The_Projectile_Have_No_Delay()
    {
        var (hero, ctx, enemy) = Fight("gunde");
        var carve = hero.GetAbility<GrimCarve>()!;
        hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId == carve.DamageLogId && !hero.Auras.HasAura(Haste(), ctx.CurrentTime)) hero.Auras.Apply(Haste(), ctx.CurrentTime);
        };
        var ticks = Begin(ctx, hero, enemy, TickHaste.Delay, damageOverTime: true);
        carve.Execute(ctx, enemy);

        ctx.RunUntil(SimTime.FromSeconds(Period + 0.2));

        Assert.True(hero.Auras.HasAura(Haste(), ctx.CurrentTime));
        Assert.Equal(Period, ticks[0], 0.003);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_Effect_Of_A_Hit_Dealt_From_The_Log_Starts_At_The_Hits_Logged_Time(bool damageOverTime)
    {
        const int hitId = 1_999_004;
        var (hero, ctx, enemy) = Fight("rime");
        var ticks = new List<double>();
        hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId == hitId) ticks = Begin(ctx, hero, enemy, TickHaste.Delay, damageOverTime);
        };
        ctx.RunUntil(SimTime.FromSeconds(1.15));
        ctx.DealLoggedHit(hero, enemy, hitId, TallyName.Of("Logged"), 1.0, isCrit: false, loggedAt: SimTime.FromSeconds(1.0));

        ctx.RunUntil(SimTime.FromSeconds(1.2 + 2.0 * Period));

        Assert.Equal(2, ticks.Count);
        Assert.Equal(1.0 + Period, ticks[0], 0.003);
        Assert.Equal(1.0 + 2.0 * Period, ticks[1], 0.003);
    }

    [Fact]
    public void An_Ardeos_Dot_Of_A_Hit_Dealt_From_The_Log_Starts_At_The_Hits_Logged_Time()
    {
        const int hitId = 1_999_004;
        var (imported, ctx, enemy) = Fight("ardeos");
        var hero = (Ardeos)imported;
        var dot = hero.GetAbility<FireBall>()!.Dot;
        var ticks = TicksOf(ctx, hero, dot);
        DotInstance? applied = null;
        hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId == hitId) applied = hero.Dots.Apply(ctx, dot, enemy, pool: 1_000.0);
        };
        ctx.RunUntil(SimTime.FromSeconds(1.15));
        ctx.DealLoggedHit(hero, enemy, hitId, TallyName.Of("Logged"), 1.0, isCrit: false, loggedAt: SimTime.FromSeconds(1.0));
        Assert.Equal(1.0 + dot.Duration + AuraContainer.ExpiryLagSeconds, applied!.ExpiresAt.TotalSeconds, 3);

        ctx.RunUntil(SimTime.FromSeconds(1.1 + dot.BasePeriod));

        Assert.Equal(1.0 + dot.BasePeriod, Assert.Single(ticks), 0.003);
    }

    [Fact]
    public void Curse_Of_Anzhyr_Ticks_At_Its_Logged_Time()
    {
        const double logged = 5.0;
        var curseId = LogIds.Effect(IciclesOfAnzhyr.CurseEffectId);
        var (hero, ctx, enemy) = Fight("rime");
        ctx.Outcomes = new LoggedTicks(ctx.Outcomes, logged, curseId, before: 5.5);
        var ticks = new List<double>();
        hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId == curseId) ticks.Add(ctx.CurrentTime.TotalSeconds);
        };
        new IciclesOfAnzhyr(hero).Execute(ctx, enemy);

        ctx.RunUntil(SimTime.FromSeconds(logged + 0.05));

        Assert.Equal(logged, Assert.Single(ticks), 3);
    }

    private static List<double> TicksOf(SimulationContext ctx, Hero hero, DamageOverTime dot, Action? onFirst = null)
    {
        var ticks = new List<double>();
        hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId != dot.DamageLogId) return;
            ticks.Add(ctx.CurrentTime.TotalSeconds);
            if (ticks.Count == 1) onFirst?.Invoke();
        };
        return ticks;
    }

    private static List<double> Begin(SimulationContext ctx, Hero hero, EnemyTarget enemy, TickHaste tickHaste, bool damageOverTime)
    {
        var ticks = new List<double>();
        PeriodicEffect.BeginHasted(ctx, hero, "Test Dot", 20.0, Period, tickOnStart: false, partialFinalTick: false,
            onTick: (c, _) => ticks.Add(c.CurrentTime.TotalSeconds), damageLogId: LogId, target: enemy, damageOverTime: damageOverTime,
            tickHaste: tickHaste);
        return ticks;
    }

    private static AuraDef Haste(double durationSeconds = 0.0) =>
        AuraDef.Effect("Haste", 1, durationSeconds, maxStacks: 5, modifiers: StatModifier.Add(StatType.Haste, Gain));

    private readonly record struct HasteFight(Hero Hero, SimulationContext Ctx, EnemyTarget Enemy);

    private static HasteFight Fight(string hero)
    {
        var imported = HeroImporter.Import(System.Text.Json.JsonSerializer.Deserialize<CharacterBuild>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{hero}_character.json")))!);
        var ctx = new SimulationContext(imported);
        imported.ResetForIteration();
        imported.BeginFight(ctx);
        var enemy = ctx.AddEnemy(100, 1, "Dummy", 1e9);
        imported.CurrentTarget = enemy;
        return new HasteFight(imported, ctx, enemy);
    }
}
