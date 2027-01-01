using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class CorrosiveSpillReplayTests
{
    private const int SpillLogId = 1002310;

    [Theory]
    [InlineData(0.5, false, false)]
    [InlineData(1.0, true, false)]
    [InlineData(2.2, true, true)]
    [InlineData(3.0, false, true)]
    [InlineData(5.0, false, false)]
    public void An_Enemy_Is_Inside_A_Corrosive_Spill_From_Its_First_To_Its_Last_Logged_Hit_1002310(double time, bool first, bool second)
    {
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Mara", PrimaryStat = 1000 });
        var ctx = new SimulationContext(hero);
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        var enemies = new List<EnemyTarget> { ctx.AddEnemy(10, 1, "First", 1_000_000), ctx.AddEnemy(10, 2, "Second", 1_000_000) };
        var script = new ReplayScript { Player = new ReplayPlayer { Id = 1, Hero = "Mara" } };
        foreach (var hit in new[] { Hit(1.0, 1), Hit(2.3, 1), Hit(2.2, 2), Hit(3.5, 2) }) script.Observations.Damage.Add(hit);
        var options = new ReplayOptions();
        var log = new LogOutcomeSource(script, options, new HitLedger(script.Observations.Damage), new ReplayVerifier(script, options, hero));
        ctx.RunUntil(SimTime.FromSeconds(time));

        var inside = log.SelectApplicationTargets(SpillLogId, enemies, ctx);

        Assert.Equal(first, inside.Contains(enemies[0]));
        Assert.Equal(second, inside.Contains(enemies[1]));
    }

    private static LogDamage Hit(double time, int instance) =>
        new() { Time = time, AbilityId = SpillLogId, Target = new UnitRef(10, instance), Amount = 100 };
}
