using FellowshipSim.Core.APL;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class HelenaTankFightTests(ITestOutputHelper output)
{
    public readonly record struct TankFight(string Fight, int Player, string Dungeon);

    public static readonly TankFight[] Fights =
    [
        new("Prvc4XmbdHBaVRKy_fight12", 2, "Cithrel's Fall"),
    ];

    private const int Iterations = 500;
    private const int Threads = 4;

    private static string FightPath(string name) => Path.Combine(TestPaths.RepositoryRoot, "data", "fights", name + ".raw.json");

    private static readonly string[] DefensiveLines = ["shields_up", "iron_wall", "grand_melee", "hold_the_line"];

    [Fact]
    public void A_Training_Fight_Casts_The_Defensive_Abilities_And_Needs_Less_External_Healing()
    {
        var (fight, player, _) = Fights[0];
        var whole = FightPath(fight);
        if (!File.Exists(whole)) return;
        var list = DefaultActionLists.Read("Helena", DefaultActionLists.DefaultName)!;
        var without = string.Join('\n', list.Split('\n').Where(l => !DefensiveLines.Any(d => l.StartsWith($"actions+=/{d}", StringComparison.Ordinal))));
        var with = HelenaTankFights.Training(whole, player, list, Iterations, Threads);
        var bare = HelenaTankFights.Training(whole, player, without, Iterations, Threads);
        output.WriteLine($"With the defensive lines {with}");
        output.WriteLine($"  without them: {bare}");
        Assert.True(with.CastsAMinute.GetValueOrDefault(ShieldsUpId) > 0);
        Assert.True(with.CastsAMinute.GetValueOrDefault(HoldTheLineId) > 0);
        Assert.True(with.CastsAMinute.GetValueOrDefault(IronWallId) > 0);
        Assert.True(with.CastsAMinute.GetValueOrDefault(GrandMeleeId) > 0);
        Assert.Equal(0, bare.CastsAMinute.GetValueOrDefault(ShieldsUpId));
        Assert.True(with.NetDamage < bare.NetDamage, $"external healing required {with.NetDamage:F0} with, {bare.NetDamage:F0} without");
    }

    private const int ShieldsUpId = Core.Heroes.Helena.Abilities.ShieldsUp.AbilityId;
    private const int HoldTheLineId = Core.Heroes.Helena.Abilities.HoldTheLine.AbilityId;
    private const int IronWallId = Core.Heroes.Helena.Abilities.IronWall.AbilityId;
    private const int GrandMeleeId = Core.Heroes.Helena.Abilities.GrandMelee.AbilityId;
}
