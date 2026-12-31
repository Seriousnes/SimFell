using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Mara.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class BackstabFacingLogTests
{
    private static readonly UnitRef Dummy = new(100, 1);

    private static ReplayResult Run(int abilityId, LogDamage hit, string enemy = "Dummy", FightSeed? freeDice = null)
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
                new ReplayCommand { Time = 1.0, Kind = CommandKind.Cast, AbilityId = abilityId, AbilityName = hit.AbilityName, Target = Dummy },
            ],
            Observations = new ReplayObservations
            {
                Damage = [hit],
            },
        };
        var options = new ReplayOptions { StopOnFirstFailure = false, FreeDiceSeed = freeDice };
        return new ReplayDriver(ReplayDriver.CreateHero(script), script, options).Run();
    }

    private static HitPair Replayed(bool? fromBehind, string enemy = "Dummy")
    {
        var result = Run(Backstab.AbilityId, new LogDamage { Time = 1.0, AbilityId = Backstab.AbilityId, AbilityName = "Backstab", Target = Dummy, Amount = 1000, FromBehind = fromBehind }, enemy);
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

    [Theory]
    [InlineData(true, 1.4)]
    [InlineData(null, 1.4)]
    [InlineData(false, 1.0)]
    public void Free_Dice_Has_The_Logged_Side_Of_Each_Backstab(bool? fromBehind, double multiplier)
    {
        double Damage(bool? side) => Run(Backstab.AbilityId,
            new LogDamage { Time = 1.0, AbilityId = Backstab.AbilityId, AbilityName = "Backstab", Target = Dummy, Amount = 1000, FromBehind = side }, freeDice: FightSeeds.Of(1)[0]).EngineTotalDamage;

        Assert.Equal(multiplier, Damage(fromBehind) / Damage(false), 6);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public void A_Logged_Dodge_From_The_Front_Or_Without_A_Side_Has_Its_Chance_And_No_Issue(bool? fromBehind)
    {
        var result = Run(Attack.AbilityId, new LogDamage
        {
            Time = 1.0, AbilityId = Attack.AbilityId, AbilityName = "Attack", Target = Dummy, HitType = ReplayScriptBuilder.HitTypeDodge, FromBehind = fromBehind,
        });

        Assert.Equal(1, Assert.Single(result.ProcStats, proc => proc.Key == Attack.DodgedProcKey.Name).Procs);
        Assert.DoesNotContain(result.Issues, issue => issue.Category == IssueCategory.Procs);
    }
}
