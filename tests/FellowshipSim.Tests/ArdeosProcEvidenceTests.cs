using FellowshipSim.Core.Heroes.Ardeos.Abilities;
using FellowshipSim.Core.Heroes.Ardeos.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class ArdeosProcEvidenceTests
{
    private static readonly UnitRef Player = new(1, 1);
    private static readonly UnitRef Dummy = new(100, 1);

    private static LogDamage Tick(double time, int logId, int hitType) => new()
    {
        Time = time,
        AbilityId = logId,
        AbilityName = "Searing Blaze",
        Target = Dummy,
        Amount = 100,
        Crit = true,
        HitType = hitType,
        Tick = true,
    };

    [Theory]
    [InlineData(true, 1_001_819)]
    [InlineData(false, 1_001_820)]
    public void A_Grievous_Crit_Of_Searing_Blaze_Proves_Spontaneous_Combustion_With_And_Without_Agonizing_Blaze(bool agonizingBlaze, int logId)
    {
        var script = new ReplayScript
        {
            ReportCode = "test",
            FightId = 1,
            FightName = "Test",
            DurationSeconds = 8,
            Player = new ReplayPlayer { Id = Player.Id, Name = "Tester", Hero = "Ardeos" },
            Character = new CharacterBuild
            {
                Hero = "Ardeos",
                PrimaryStat = 1000,
                Talents = agonizingBlaze ? [SpontaneousCombustion.TalentId, AgonizingBlaze.TalentId] : [SpontaneousCombustion.TalentId],
            },
            Commands =
            [
                new ReplayCommand { Time = 0.5, Kind = CommandKind.EnemyArise, Enemy = Dummy, Name = "Dummy", MaxHp = 1e9, Hp = 1e9 },
                new ReplayCommand { Time = 1.0, Kind = CommandKind.Cast, AbilityId = SearingBlaze.AbilityId, AbilityName = "Searing Blaze", Target = Dummy },
            ],
            Observations = new ReplayObservations { Damage = [Tick(1.0, logId, 2), Tick(3.0, logId, 2), Tick(5.0, logId, 22), Tick(7.0, logId, 2)] },
        };
        var result = new ReplayDriver(ReplayDriver.CreateHero(script), script, new ReplayOptions { StopOnFirstFailure = false }).Run();

        var stats = Assert.Single(result.ProcStats, stats => stats.Key.StartsWith("spontaneous_combustion_", StringComparison.Ordinal));
        Assert.Equal(4, stats.Rolls);
        Assert.Equal(1, stats.Procs);
        Assert.DoesNotContain(result.Steps.SelectMany(step => step.Issues), issue => issue.Message.Contains("no evidence", StringComparison.Ordinal));
    }
}
