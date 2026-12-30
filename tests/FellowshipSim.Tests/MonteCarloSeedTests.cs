using FellowshipSim.Core.APL;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests;

public class MonteCarloSeedTests
{
    [Theory]
    [InlineData("Rime", 120, 3, new[] { 2996745.8232038259, 3001287.3135884879, 3050838.1606932273, 2960717.8962471071 })]
    [InlineData("Gunde", 120, 3, new[] { 4372836.346901604, 4287060.714702975, 4906380.1125438223, 4519332.3297032714 })]
    [InlineData("Ardeos", 120, 3, new[] { 3178182.5469876141, 3091983.6437983289, 3178081.8219790398, 2957589.7573025776 })]
    [InlineData("Mara", 120, 3, new[] { 2944768.9739385108, 2716317.9985307776, 2404752.0767699354, 2527464.1928688004 })]
    [InlineData("Tariq", 120, 3, new[] { 2310225.7811301709, 1915173.7417237572, 2074117.1187881297, 2054925.4084168803 })]
    public void Each_Seed_Gives_Its_Pinned_Totals(string hero, int seconds, int targets, double[] totals)
    {
        var build = System.Text.Json.JsonSerializer.Deserialize<CharacterBuild>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{hero.ToLowerInvariant()}_character.json")))!;
        var result = new MonteCarloSimulator(build, AplParser.ParseScript(DefaultActionLists.Read(hero, DefaultActionLists.DefaultName)!))
            .Run(SimTime.FromSeconds(seconds), totals.Length, targets, seeds: FightSeeds.Of(1), degreeOfParallelism: 1, keepFightDamage: true);
        Assert.Equal(totals, result.IterationDamage);
    }
}
