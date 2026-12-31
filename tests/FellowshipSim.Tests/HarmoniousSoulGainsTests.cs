using System.Text;
using FellowshipSim.Core.Customization.Gems;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class HarmoniousSoulGainsTests
{
    private const string Combatant = """{ "timestamp": 100, "type": "combatantinfo", "sourceID": 1, "gear": [] }""";

    [Theory]
    [InlineData(1001959)]
    [InlineData(1001960)]
    public void A_Harmonious_Soul_Gain_With_No_Death_Event_Within_20_Ms_Is_A_Command_As_Auth_KillCharacter_Kills_Without_One(int soul)
    {
        var raw = Encoding.UTF8.GetBytes($$"""
            { "report_code": "rf7qpV3tATCx86hN", "report_start_time": 1000,
              "fight": { "id": 6, "name": "Wraithtide Vault", "startTime": 100, "endTime": 9000, "friendlyPlayers": [1, 2] },
              "master_data": { "actors": [ { "id": 1, "name": "Frost", "type": "Player", "subType": "Rime" }, { "id": 2, "name": "Ember", "type": "Player", "subType": "Ardeos" },
                { "id": 27, "name": "Greedspawned Demon", "type": "NPC" } ], "abilities": [] },
              "events": [ {{Combatant}},
                { "timestamp": 1100, "type": "death", "sourceID": 1, "targetID": 27, "abilityGameID": 7 },
                { "timestamp": 1120, "type": "applybuff", "sourceID": 1, "targetID": 1, "abilityGameID": {{soul}} },
                { "timestamp": 2100, "type": "applybuffstack", "sourceID": 1, "targetID": 1, "abilityGameID": {{soul}}, "stack": 2 },
                { "timestamp": 3100, "type": "refreshbuff", "sourceID": 1, "targetID": 1, "abilityGameID": {{soul}} },
                { "timestamp": 4100, "type": "removebuffstack", "sourceID": 1, "targetID": 1, "abilityGameID": {{soul}}, "stack": 1 },
                { "timestamp": 5100, "type": "applybuff", "sourceID": 2, "targetID": 2, "abilityGameID": {{soul}} } ] }
            """);
        var commands = ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, 1)).Commands;
        Assert.Equal([2.0, 3.0], commands.Where(command => command.Kind == CommandKind.HarmoniousSoul).Select(command => command.Time));
        Assert.Equal([1.0], commands.Where(command => command.Kind == CommandKind.EnemyDemise && command.Reason == EnemyRemovalReason.Death).Select(command => command.Time));
    }

    [Theory]
    [InlineData(80, 1959)]
    [InlineData(600, 1960)]
    public void A_Harmonious_Soul_Command_Gives_A_Stack_And_Defeats_No_Enemy(double power, int soul)
    {
        var script = new ReplayScript
        {
            Schema = ReplayScript.SchemaVersion,
            ReportCode = "test",
            FightId = 1,
            FightName = "Test",
            DurationSeconds = 10,
            Player = new ReplayPlayer { Id = 1, Name = "Tester", Hero = "Rime" },
            Character = new CharacterBuild { Hero = "Rime", PrimaryStat = 1000, GemPower = new() { [GemColor.Diamond] = power } },
            Commands =
            [
                new ReplayCommand { Time = 0.5, Kind = CommandKind.EnemyArise, Enemy = new UnitRef(100, 1), Name = "Dummy", MaxHp = 1e9, Hp = 1e9 },
                new ReplayCommand { Time = 7.0, Kind = CommandKind.HarmoniousSoul },
                new ReplayCommand { Time = 8.0, Kind = CommandKind.HarmoniousSoul },
            ],
            Observations = new ReplayObservations(),
        };
        var hero = ReplayDriver.CreateHero(script);
        var defeated = 0;
        hero.OnEnemyDefeated += (_, _) => defeated++;

        new ReplayDriver(hero, script, new ReplayOptions { StopOnFirstFailure = false }).Run();

        var aura = Assert.Single(hero.Auras.Active(SimTime.FromSeconds(10)), active => active.LogId == LogIds.Effect(soul));
        Assert.Equal(2, aura.Stacks);
        Assert.Equal(0, defeated);
    }
}
