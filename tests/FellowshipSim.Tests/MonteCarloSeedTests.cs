using FellowshipSim.Core.APL;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests;

public class MonteCarloSeedTests
{
    [Theory]
    [InlineData("Rime", 120, 3, new[] { 2929425.0346213374, 3074465.9013403784, 2816687.8423429285, 3677946.9078206043 })]
    [InlineData("Ardeos", 120, 3, new[] { 3043983.4315884793, 2737396.240047782, 3110946.0574197033, 3602122.549704236 })]
    [InlineData("Gunde", 120, 3, new[] { 4999359.902104066, 4807402.171209579, 4516812.817961196, 4384357.293768404 })]
    [InlineData("Mara", 120, 3, new[] { 3124989.6926505645, 2766690.2049627015, 2332102.5091176094, 3030644.2019420704 })]
    [InlineData("Tariq", 120, 3, new[] { 2136555.4029877842, 2167647.2189678145, 1984154.5208044397, 2407320.1092881397 })]
    public void Each_Seed_Gives_Its_Pinned_Totals(string hero, int seconds, int targets, double[] totals)
    {
        var build = System.Text.Json.JsonSerializer.Deserialize<CharacterBuild>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{hero.ToLowerInvariant()}_character.json")))!;
        var result = new MonteCarloSimulator(build, AplParser.ParseScript(DefaultActionLists.Read(hero, DefaultActionLists.DefaultName)!))
            .Run(SimTime.FromSeconds(seconds), totals.Length, targets, firstSeed: 1, degreeOfParallelism: 1, keepFightDamage: true);
        Assert.Equal(totals, result.IterationDamage);
    }
}
