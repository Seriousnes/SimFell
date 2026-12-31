using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class FreeDiceGroupTests
{
    private const int ExplosionId = 7;
    private const int OtherId = 8;
    private const int EnemyId = 100;

    private static LogDamage Hit(double time, int abilityId, int instance) =>
        new() { Time = time, AbilityId = abilityId, Target = new UnitRef(EnemyId, instance) };

    private static List<int> Struck(params LogDamage[] hits)
    {
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Gunde", PrimaryStat = 1000 });
        var ctx = new SimulationContext(hero);
        hero.ResetForIteration();
        var target = ctx.AddEnemy(EnemyId, 1, "Main target");
        for (var i = 2; i <= 3; i++) ctx.AddEnemy(EnemyId, i, "Other enemy");
        var script = new ReplayScript { Player = new ReplayPlayer { Id = 1, Hero = "Gunde" } };
        script.Observations.Damage.AddRange(hits);
        var dice = new FreeDiceOutcomeSource(script, new SimulationRng(1), new ReplayOptions());
        ctx.RunUntil(SimTime.FromSeconds(1.0));
        return [.. dice.SelectTargets(ExplosionId, ctx.ActiveEnemiesExcept(target), ctx).Select(enemy => enemy.InstanceId)];
    }

    [Fact]
    public void A_Claimed_Group_With_The_Main_Target_Alone_Falls_Back_To_The_Engaged_Enemies()
    {
        Assert.Equal([3], Struck(Hit(0.9, OtherId, 3), Hit(1.0, ExplosionId, 1)));
    }

    [Fact]
    public void A_Claimed_Group_With_A_Candidate_Is_The_Logs()
    {
        Assert.Equal([1, 2], Struck(Hit(0.9, OtherId, 3), Hit(1.0, ExplosionId, 1), Hit(1.0, ExplosionId, 2)));
    }
}
