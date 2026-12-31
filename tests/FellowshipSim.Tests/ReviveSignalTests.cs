using System.Text;
using FellowshipSim.Core.Domain;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class ReviveSignalTests
{
    private const int PlayerId = 1;

    private static string Fight(string hero) => $$"""
        { "report_code": "rf7qpV3tATCx86hN", "report_start_time": 1000,
          "fight": { "id": 6, "name": "Wraithtide Vault", "startTime": 100000, "endTime": 120000, "friendlyPlayers": [1] },
          "master_data": { "actors": [ { "id": 1, "name": "Hammer", "type": "Player", "subType": "{{hero}}" },
            { "id": 27, "name": "Brute", "type": "NPC" } ], "abilities": [ { "gameID": 999900, "name": "Attack", "type": "1" } ] },
          "events": [
            { "timestamp": 100000, "type": "combatantinfo", "sourceID": 1, "armor": 539, "health": 20000, "stamina": 0, "gear": [] },
            { "timestamp": 101000, "type": "damage", "sourceID": 27, "sourceInstance": 1, "targetID": 1, "abilityGameID": 999900, "hitType": 1,
              "unmitigatedAmount": 1000, "amount": 708, "mitigated": 292, "targetResources": { "hitPoints": 19292, "maxHitPoints": 20000 } },
            { "timestamp": 105000, "type": "death", "sourceID": 27, "targetID": 1, "abilityGameID": 999900 },
            { "timestamp": 109000, "type": "resurrect", "sourceID": 1, "targetID": 1, "abilityGameID": 7,
              "targetResources": { "hitPoints": 8000, "maxHitPoints": 20000 } }
          ] }
        """;

    [Theory]
    [InlineData("Tariq", false)]
    [InlineData("Helena", true)]
    public void One_Logged_Revive_Raises_OnRevived_Once(string heroName, bool takesLoggedHealth)
    {
        var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(Encoding.UTF8.GetBytes(Fight(heroName)), PlayerId));
        var hero = ReplayDriver.CreateHero(script);
        var calls = new List<string>();
        hero.OnDied += ctx => calls.Add($"died {ctx.CurrentTime.TotalSeconds:F0}");
        hero.OnRevived += ctx => calls.Add($"revived {ctx.CurrentTime.TotalSeconds:F0}");

        new ReplayDriver(hero, script, new ReplayOptions { StopOnFirstFailure = false }).Run();

        Assert.Equal(takesLoggedHealth, hero.TakesLoggedHealth);
        Assert.Equal(["died 5", "revived 9"], calls);
    }
}
