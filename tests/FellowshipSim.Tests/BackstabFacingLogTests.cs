using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Mara.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class BackstabFacingLogTests
{
    private static readonly UnitRef Dummy = new(100, 1);

    private static HitPair Replayed(bool? fromBehind, string enemy = "Dummy")
    {
        var script = new ReplayScript
        {
            Schema = ReplayScript.SchemaVersion,
            ReportCode = "test",
            FightId = 1,
            FightName = "Test",
            DurationSeconds = 5,
            Player = new ReplayPlayer { Id = 1, Name = "Tester", Hero = "Mara" },
            Character = new CharacterBuild { Hero = "Mara", PrimaryStat = 1000 },
            Commands =
            [
                new ReplayCommand { Time = 0.5, Kind = CommandKind.EnemyArise, Enemy = Dummy, Name = enemy, MaxHp = 1e9, Hp = 1e9 },
                new ReplayCommand { Time = 1.0, Kind = CommandKind.Cast, AbilityId = Backstab.AbilityId, AbilityName = "Backstab", Target = Dummy },
            ],
            Observations = new ReplayObservations
            {
                Damage = [new LogDamage { Time = 1.0, AbilityId = Backstab.AbilityId, AbilityName = "Backstab", Target = Dummy, Amount = 1000, FromBehind = fromBehind }],
            },
        };
        var result = new ReplayDriver(ReplayDriver.CreateHero(script), script, new ReplayOptions { StopOnFirstFailure = false }).Run();
        return Assert.Single(result.AllHits, hit => hit.AbilityId == Backstab.AbilityId);
    }

    [Theory]
    [InlineData(true, 1.4)]
    [InlineData(null, 1.4)]
    [InlineData(false, 1.0)]
    public void A_Replayed_Backstab_Has_The_1_4_Of_A_Hit_From_Behind_Unless_The_Log_Has_It_From_The_Front(bool? fromBehind, double multiplier)
    {
        var hit = Replayed(fromBehind);
        Assert.NotNull(hit.Log);
        Assert.Equal(multiplier, hit.EngineAmount / Replayed(false).EngineAmount, 6);
    }

    [Fact]
    public void A_Backstab_On_Godfall_Titan_Has_The_1_4_From_Every_Side_By_Its_CharacterStatus_AlwaysBehind()
    {
        Assert.Equal(1.4, Replayed(false, "Godfall Titan").EngineAmount / Replayed(false).EngineAmount, 6);
    }
}
