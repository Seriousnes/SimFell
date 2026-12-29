using FellowshipSim.Core.APL;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests;

public class MonteCarloSeedTests
{
    [Theory]
    [InlineData("Rime", 120, 3, new[] { 3113732.5989324721, 2796753.1478638356, 3000804.2659834633, 2946364.1172045236 })]
    [InlineData("Ardeos", 120, 3, new[] { 3322118.1843703487, 2833502.7861538753, 2995794.2208656636, 3243276.5523785553 })]
    [InlineData("Gunde", 120, 3, new[] { 4575856.5956666162, 4240369.2149470476, 4635207.5850482956, 4676163.9680985343 })]
    [InlineData("Mara", 120, 3, new[] { 2944768.9739385108, 2716317.9985307776, 2404752.0767699354, 2527464.1928688004 })]
    [InlineData("Tariq", 120, 3, new[] { 2201581.494232242, 2232859.9439123385, 2156268.6596220206, 2086477.9671237911 })]
    public void Each_Seed_Gives_Its_Pinned_Totals(string hero, int seconds, int targets, double[] totals)
    {
        var build = System.Text.Json.JsonSerializer.Deserialize<CharacterBuild>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{hero.ToLowerInvariant()}_character.json")))!;
        var result = new MonteCarloSimulator(build, AplParser.ParseScript(DefaultActionLists.Read(hero, DefaultActionLists.DefaultName)!))
            .Run(SimTime.FromSeconds(seconds), totals.Length, targets, seeds: FightSeeds.Of(1), degreeOfParallelism: 1, keepFightDamage: true);
        Assert.Equal(totals, result.IterationDamage);
    }
}
