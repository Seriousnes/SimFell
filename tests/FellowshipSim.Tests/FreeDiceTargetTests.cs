using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Elarion.Abilities;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class FreeDiceTargetTests
{
    private const int HitId = 7;

    [Fact]
    public async Task Time_Shards_The_Log_Shows_Landing_Nowhere_Count_Nothing()
    {
        if (await FreeDiceHits("Aeona", "WcTBrQNX46m9axqP", 7) is not { } hits) return;
        var (log, dice) = hits;
        var shard = FellowshipSim.Core.Heroes.Aeona.Abilities.TimeShard.AbilityId;
        var eruption = LogIds.Effect(FellowshipSim.Core.Customization.Glyphs.TheVehement.DamageEffectId);
        Assert.Equal(165, log(shard));
        Assert.Equal(165, dice(shard));
        Assert.Equal(316, log(eruption));
        Assert.Equal(316, dice(eruption));
    }

    [Fact]
    public async Task Grand_Design_Soulbrands_Brand_The_Logged_Enemies()
    {
        if (await FreeDiceHits("Vigour", "YFXWfABdbaMRPV6Q", 6) is not { } hits) return;
        var (log, dice) = hits;
        var ticks = FellowshipSim.Core.Heroes.Vigour.Abilities.Soulbrand.DotLogId;
        var remnant = FellowshipSim.Core.Heroes.Vigour.Abilities.Soulbrand.RemnantLogId;
        Assert.Equal(1908, log(ticks));
        Assert.Equal(1891, dice(ticks));
        Assert.Equal(157, log(remnant));
        Assert.Equal(157, dice(remnant));
    }

    [Fact]
    public void The_Preferred_Enemy_Is_Struck_While_The_Log_Has_A_Hit_On_It()
    {
        var fight = StepFights.Elarion(enemies: 3);
        var enemies = fight.Context.AllEnemies;
        var dice = Dice(enemies[0], enemies[2]);

        for (var i = 0; i < 20; i++) Assert.Same(enemies[2], dice.ChooseTarget(HitId, enemies, fight.Context, preferred: enemies[2]));
    }

    [Fact]
    public void Without_A_Logged_Hit_On_The_Preferred_Enemy_The_Target_Is_One_The_Log_Has_A_Hit_On()
    {
        var fight = StepFights.Elarion(enemies: 3);
        var enemies = fight.Context.AllEnemies;
        var dice = Dice(enemies[0], enemies[2]);

        var struck = Enumerable.Range(0, 50).Select(_ => dice.ChooseTarget(HitId, enemies, fight.Context, preferred: enemies[1])).ToHashSet();

        Assert.Equal(new HashSet<EnemyTarget?> { enemies[0], enemies[2] }, struck);
    }

    [Fact]
    public void Without_A_Logged_Hit_On_Any_Enemy_The_Preferred_Enemy_Is_Struck()
    {
        var fight = StepFights.Elarion(enemies: 3);
        var enemies = fight.Context.AllEnemies;

        Assert.Same(enemies[1], Dice().ChooseTarget(HitId, enemies, fight.Context, preferred: enemies[1]));
        Assert.Null(Dice().ChooseTarget(HitId, enemies, fight.Context));
    }

    [Fact]
    public void A_Starfall_Volley_Arrow_Strikes_The_Enemies_With_A_Logged_Volley_Hit_Alone()
    {
        const int volleyId = 126;
        var fight = StepFights.Elarion(enemies: 3);
        var enemies = fight.Context.AllEnemies;

        Assert.Equal([true, false, true], Rolls(DiceOf(volleyId, 0.5, enemies[0], enemies[2])));
        Assert.Equal([false, true, false], Rolls(DiceOf(HitId, 0.5, enemies[1])));
        Assert.Equal([true, false, true], Rolls(Dice(enemies[0], enemies[2])));

        bool[] Rolls(FreeDiceOutcomeSource dice) =>
            enemies.Select(enemy => dice.RollProc(StarfallVolley.ArrowProcKey, 1.0, fight.Context, enemy)).ToArray();
    }

    [Theory]
    [InlineData(1.5, true)]
    [InlineData(2.5, true)]
    [InlineData(3.5, false)]
    public void An_Enemy_Hit_After_The_Next_Cast_And_Before_The_One_After_It_Can_Be_Struck(double hitAt, bool struck)
    {
        var fight = StepFights.Elarion(enemies: 3);
        var enemies = fight.Context.AllEnemies;
        var script = Script(HitId, hitAt, enemies[1]);
        script.Commands.AddRange(new[] { 0.0, 2.0, 3.0 }.Select(time => new ReplayCommand { Kind = CommandKind.Cast, Time = time }));
        var dice = new FreeDiceOutcomeSource(script, new SimulationRng(1), new ReplayOptions());

        Assert.Equal(struck ? enemies[1] : null, dice.ChooseTarget(HitId, enemies, fight.Context));
    }

    [Fact]
    public void An_Enemy_Outside_A_Corrosive_Spill_Enters_It_At_A_Logged_Hit_1002310_Alone()
    {
        Assert.Empty(Entries(loggedSpill: false));
        Assert.Equal(2.3, Assert.Single(Entries(loggedSpill: true)), 6);

        static List<double> Entries(bool loggedSpill)
        {
            var fight = StepFights.Elarion(enemies: 2);
            var enemies = fight.Context.AllEnemies;
            var script = Script(HitId, 5.0, enemies[1]);
            if (loggedSpill) script.Observations.Damage.Add(new LogDamage { AbilityId = 1002310, Time = 2.4, Target = new UnitRef(enemies[1].Id, enemies[1].InstanceId), Amount = 1 });
            script.Commands.AddRange(new[] { 0.0, 2.0, 2.2, 4.0, 6.0 }.Select(time => new ReplayCommand { Kind = CommandKind.Cast, Time = time }));
            var dice = new FreeDiceOutcomeSource(script, new SimulationRng(1), new ReplayOptions());
            var entries = new List<double>();
            for (var step = 36; step <= 60 && entries.Count == 0; step++)
            {
                fight.WaitUntil(step * 0.05);
                if (dice.SelectApplicationTargets(1002310, [enemies[1]], fight.Context).Count > 0) entries.Add(step * 0.05);
            }
            return entries;
        }
    }

    private static ReplayScript Script(int abilityId, double time, params EnemyTarget[] hit)
    {
        var script = new ReplayScript();
        script.Observations.Damage.AddRange(hit.Select(enemy => new LogDamage { AbilityId = abilityId, Time = time, Target = new UnitRef(enemy.Id, enemy.InstanceId), Amount = 1 }));
        return script;
    }

    private static FreeDiceOutcomeSource DiceOf(int abilityId, double time, params EnemyTarget[] hit) =>
        new(Script(abilityId, time, hit), new SimulationRng(1), new ReplayOptions());

    private static FreeDiceOutcomeSource Dice(params EnemyTarget[] hit) => DiceOf(HitId, 0.0, hit);

    private readonly record struct HitCounts(Func<int, int> Log, Func<int, int> Dice);

    private static async Task<HitCounts?> FreeDiceHits(string hero, string reportCode, int fightId)
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        foreach (var (report, fight, playerId) in library.ListDownloadedFights())
        {
            if (report != reportCode || fight != fightId) continue;
            var raw = await library.GetRawFightBytesAsync(null, report, fight, playerId);
            if (ReplayScriptBuilder.Players(raw).FirstOrDefault(p => p.Id == playerId && p.Hero == hero) is not { } player) continue;
            var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, player.Id));
            var hits = new Dictionary<int, int>();
            var heroUnit = ReplayDriver.CreateHero(script);
            heroUnit.OnDamageDealt += (in dmg) => hits[dmg.AbilityId] = hits.GetValueOrDefault(dmg.AbilityId) + 1;
            new ReplayDriver(heroUnit, script, new ReplayOptions { FreeDiceSeed = FightSeeds.Of(1)[0], StopOnFirstFailure = false, ForceCasts = true }).Run();
            var log = script.Observations.Damage.GroupBy(d => d.AbilityId).ToDictionary(g => g.Key, g => g.Count());
            return new HitCounts(id => log.GetValueOrDefault(id), id => hits.GetValueOrDefault(id));
        }
        return null;
    }
}
