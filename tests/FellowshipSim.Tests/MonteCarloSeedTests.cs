using FellowshipSim.Core.APL;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests;

public class MonteCarloSeedTests
{
    [Theory]
    [InlineData("Rime", 120, 3, new[] { 3071521.5112912389, 2824330.8362622885, 3038723.9260550658, 2763667.4224857097 })]
    [InlineData("Ardeos", 120, 3, new[] { 3364117.0601799097, 2739682.2805382381, 3005174.9145400161, 3257975.4899174389 })]
    [InlineData("Gunde", 120, 3, new[] { 4808158.5358064314, 4709571.5983570553, 4652565.152237908, 4631381.7211391274 })]
    [InlineData("Mara", 120, 3, new[] { 2886649.3207701989, 2982205.9379664687, 2718864.8993229326, 2629624.1351360427 })]
    [InlineData("Tariq", 120, 3, new[] { 1915220.5558975877, 1840924.3679880877, 2307438.7945330963, 1837239.3437892476 })]
    public void Each_Seed_Gives_Its_Pinned_Totals(string hero, int seconds, int targets, double[] totals)
    {
        var build = System.Text.Json.JsonSerializer.Deserialize<CharacterBuild>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{hero.ToLowerInvariant()}_character.json")))!;
        var result = new MonteCarloSimulator(build, AplParser.ParseScript(DefaultActionLists.Read(hero, DefaultActionLists.DefaultName)!))
            .Run(SimTime.FromSeconds(seconds), totals.Length, targets, seeds: FightSeeds.Of(1), degreeOfParallelism: 1, keepFightDamage: true);
        Assert.Equal(totals, result.IterationDamage);
    }
}
