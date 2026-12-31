using System.Text;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class AbsorbEndReplayTests
{
    private const int Player = 1;
    private const int Other = 2;
    private const int NaturalProtectorEffect = 2240;
    private const double Pool = 500.0;

    private const string Hit = """
        , { "timestamp": 103000, "type": "damage", "sourceID": 27, "sourceInstance": 1, "targetID": 1, "abilityGameID": 999901, "hitType": 1,
          "unmitigatedAmount": 300, "amount": 0, "absorbed": 300 },
        { "timestamp": 103000, "type": "absorbed", "sourceID": 1, "targetID": 1, "abilityGameID": 1002240, "attackerID": 27, "attackerInstance": 1,
          "amount": 300, "extraAbilityGameID": 999901 }
        """;

    private static string HitAt(int milliseconds) => Hit.Replace("\"timestamp\": 103000, \"type\": \"damage\"", $"\"timestamp\": {100000 + milliseconds}, \"type\": \"damage\"");

    private static string Aura(int milliseconds, string type, int target, int source = Player) =>
        $$""", { "timestamp": {{100000 + milliseconds}}, "type": "{{type}}", "sourceID": {{source}}, "targetID": {{target}}, "abilityGameID": 1002240, "absorb": 500, "duration": 20000 }""";

    private static string FightWith(string events) => $$"""
        { "report_code": "rf7qpV3tATCx86hN", "report_start_time": 1000,
          "fight": { "id": 9, "name": "Wraithtide Vault", "startTime": 100000, "endTime": 110000, "friendlyPlayers": [1, 2] },
          "master_data": { "actors": [ { "id": 1, "name": "Frost", "type": "Player", "subType": "Sylvie" },
            { "id": 2, "name": "Shield", "type": "Player", "subType": "Helena" }, { "id": 27, "name": "Brute", "type": "NPC" } ],
            "abilities": [ { "gameID": 999901, "name": "Bolt", "type": "1024" }, { "gameID": 1002240, "name": "Natural Protector", "type": "1" } ] },
          "events": [
            { "timestamp": 100000, "type": "combatantinfo", "sourceID": 1, "armor": 539, "health": 20000, "stamina": 0, "gear": [] },
            { "timestamp": 100000, "type": "combatantinfo", "sourceID": 2, "armor": 1000, "health": 30000, "stamina": 500, "gear": [] }
            {{events}}
          ] }
        """;

    private sealed class Run
    {
        public double PoolAtFour { get; private set; }

        public int Ends { get; private set; }

        public double Absorbed { get; private set; }

        public Run(int target, double pool, string events, ReplayOptions? options = null)
        {
            var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(Encoding.UTF8.GetBytes(FightWith(events)), Player));
            var hero = ReplayDriver.CreateHero(script);
            var driver = new ReplayDriver(hero, script, options ?? new ReplayOptions { StopOnFirstFailure = false });
            hero.OnAbsorbEnded += (_, _, _) => Ends++;
            hero.OnAbsorbed += (_, _, amount, _) => Absorbed += amount;
            PartyMember Member(SimulationContext ctx) => target == Player ? ctx.HeroMember : ctx.Party[1];
            driver.Context.ScheduleAt(SimTime.FromSeconds(1), c => c.ApplyAbsorb(Member(c), hero, NaturalProtectorEffect, pool, 20.0, 1.0));
            driver.Context.ScheduleAt(SimTime.FromSeconds(4), c => PoolAtFour = Member(c).AbsorbAmount(c.CurrentTime));
            driver.Run();
        }
    }

    [Theory]
    [InlineData(Player)]
    [InlineData(Other)]
    public void An_Absorb_Ends_When_The_Log_Removes_It(int target)
    {
        var run = new Run(target, Pool, Aura(1000, "applybuff", target) + Aura(3000, "removebuff", target));
        Assert.Equal(0.0, run.PoolAtFour);
        Assert.Equal(1, run.Ends);
    }

    [Theory]
    [InlineData(Player, "refreshbuff", 0)]
    [InlineData(Other, "refreshbuff", 0)]
    [InlineData(Player, "applybuff", 0)]
    [InlineData(Other, "applybuff", 0)]
    [InlineData(Other, "applybuff", 33)]
    public void An_Absorb_The_Log_Renews_Within_A_Server_Frame_Of_Its_Removal_Goes_On(int target, string renewal, int delay)
    {
        var run = new Run(target, Pool, Aura(1000, "applybuff", target) + Aura(3000, "removebuff", target) + Aura(3000 + delay, renewal, target));
        Assert.Equal(Pool, run.PoolAtFour);
        Assert.Equal(0, run.Ends);
    }

    [Fact]
    public void An_Absorb_The_Log_Applies_Again_After_A_Server_Frame_Has_Ended()
    {
        var run = new Run(Other, Pool, Aura(1000, "applybuff", Other) + Aura(3000, "removebuff", Other) + Aura(3100, "applybuff", Other));
        Assert.Equal(0.0, run.PoolAtFour);
        Assert.Equal(1, run.Ends);
    }

    [Theory]
    [InlineData(300.0, 3000)]
    [InlineData(Pool, 3000)]
    [InlineData(300.0, 3001)]
    [InlineData(Pool, 3001)]
    public void An_Absorb_Takes_The_Hit_Of_Its_Last_Absorbed_Part_And_Ends_Once(double pool, int hitTime)
    {
        var run = new Run(Player, pool, Aura(1000, "applybuff", Player) + HitAt(hitTime) + Aura(3000, "removebuff", Player));
        Assert.Equal(300.0, run.Absorbed, 6);
        Assert.Equal(0.0, run.PoolAtFour);
        Assert.Equal(1, run.Ends);
    }

    [Fact]
    public void Another_Casters_Removal_Or_Another_Targets_Removal_Leaves_The_Absorb()
    {
        var run = new Run(Player, Pool, Aura(1000, "applybuff", Player) + Aura(1000, "applybuff", Other) + Aura(1000, "applybuff", Player, Other)
            + Aura(3000, "removebuff", Other) + Aura(3000, "removebuff", Player, Other));
        Assert.Equal(Pool, run.PoolAtFour);
    }

    [Fact]
    public void An_Absorb_In_Free_Dice_Has_Its_Own_End()
    {
        var run = new Run(Player, Pool, Aura(1000, "applybuff", Player) + Aura(3000, "removebuff", Player),
            new ReplayOptions { StopOnFirstFailure = false, FreeDiceSeed = FightSeeds.Of(1)[0] });
        Assert.Equal(Pool, run.PoolAtFour);
    }
}
