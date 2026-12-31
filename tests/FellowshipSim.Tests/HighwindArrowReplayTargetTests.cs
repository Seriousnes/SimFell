using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Elarion.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class HighwindArrowReplayTargetTests
{
    private const int MainTarget = 100;
    private const int SecondEnemy = 101;
    private const int ThirdEnemy = 102;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_Arrow_Keeps_Its_Logged_Ricochets_When_The_Next_Arrow_Hits_The_Main_Target_First(bool thirdEnemyMarked)
    {
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Elarion", PrimaryStat = 1000 });
        var ctx = new SimulationContext(hero);
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        var main = ctx.AddEnemy(MainTarget, 1, "Main target", 1e12);
        ctx.AddEnemy(SecondEnemy, 1, "Second enemy", 1e12);
        var third = ctx.AddEnemy(ThirdEnemy, 1, "Third enemy", 1e12);
        if (thirdEnemyMarked) third.Auras.Apply(LunarlightMark.Debuff, ctx.CurrentTime);
        var arrow = hero.GetAbility<HighwindArrow>()!;
        LogDamage Hit(double time, int enemy) => new() { Time = time, AbilityId = arrow.DamageLogId, Target = new UnitRef(enemy, 1), Amount = 100 };
        var ledger = new HitLedger(
        [
            Hit(0.10, MainTarget), Hit(0.20, SecondEnemy), Hit(0.38, ThirdEnemy),
            Hit(0.30, MainTarget), Hit(0.40, SecondEnemy), Hit(0.50, ThirdEnemy),
        ]);
        var script = new ReplayScript { Player = new ReplayPlayer { Id = 1, Hero = "Elarion" } };
        var options = new ReplayOptions { StopOnFirstFailure = false };
        ctx.Outcomes = new LogOutcomeSource(script, options, ledger, new ReplayVerifier(script, options, hero));
        var thirdArrivals = 0;
        arrow.StruckEnoughForCharge += _ => thirdArrivals++;

        arrow.Execute(ctx, main);
        ctx.Schedule(SimTime.FromSeconds(0.21), c => arrow.Execute(c, main), arrow.Name);
        ctx.RunUntil(SimTime.FromSeconds(1.0));

        Assert.Equal(ledger.TotalHits, ledger.MatchedHits);
        Assert.Equal(2, thirdArrivals);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Logged_Hit_On_An_Enemy_Outside_The_Candidates_Is_Never_The_Target(bool prefersACandidate)
    {
        const int hitId = 1_999_001;
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Elarion", PrimaryStat = 1000 });
        var ctx = new SimulationContext(hero);
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        var struck = ctx.AddEnemy(MainTarget, 1, "Struck enemy", 1e12);
        var first = ctx.AddEnemy(SecondEnemy, 1, "First candidate", 1e12);
        var logged = ctx.AddEnemy(SecondEnemy, 2, "Logged candidate", 1e12);
        LogDamage Hit(double time, EnemyTarget enemy) => new() { Time = time, AbilityId = hitId, Target = new UnitRef(enemy.Id, enemy.InstanceId), Amount = 100 };
        var script = new ReplayScript { Player = new ReplayPlayer { Id = 1, Hero = "Elarion" } };
        var options = new ReplayOptions { StopOnFirstFailure = false };
        var log = new LogOutcomeSource(script, options, new HitLedger([Hit(options.DefaultTravelSeconds, struck), Hit(options.DefaultTravelSeconds + 0.1, logged)]),
            new ReplayVerifier(script, options, hero));

        Assert.Same(logged, log.ChooseTarget(hitId, [first, logged], ctx, prefersACandidate ? first : null));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void With_Logged_Hits_Only_Outside_The_Candidates_There_Is_No_Target(bool prefersACandidate)
    {
        const int hitId = 1_999_001;
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Elarion", PrimaryStat = 1000 });
        var ctx = new SimulationContext(hero);
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        ctx.AddEnemy(MainTarget, 1, "Struck enemy", 1e12);
        var candidate = ctx.AddEnemy(SecondEnemy, 1, "Candidate", 1e12);
        var script = new ReplayScript { Player = new ReplayPlayer { Id = 1, Hero = "Elarion" } };
        var options = new ReplayOptions { StopOnFirstFailure = false };
        var hit = new LogDamage { Time = options.DefaultTravelSeconds, AbilityId = hitId, Target = new UnitRef(MainTarget, 1), Amount = 100 };
        var log = new LogOutcomeSource(script, options, new HitLedger([hit]), new ReplayVerifier(script, options, hero));

        Assert.Null(log.ChooseTarget(hitId, [candidate], ctx, prefersACandidate ? candidate : null));
    }
}
