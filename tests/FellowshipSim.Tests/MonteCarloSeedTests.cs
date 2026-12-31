using FellowshipSim.Core.APL;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests;

public class MonteCarloSeedTests
{
    [Theory]
    [InlineData("Rime", 120, 3, new[] { 2996745.8232038259, 3001287.3135884879, 3050838.1606932273, 2960717.8962471071 })]
    [InlineData("Ardeos", 120, 3, new[] { 3178182.5469876141, 3091983.6437983289, 3178081.8219790398, 2957589.7573025776 })]
    [InlineData("Gunde", 120, 3, new[] { 4719052.1519393176, 4449053.965974492, 4027579.0182361789, 4508529.8751976155 })]
    [InlineData("Mara", 120, 3, new[] { 3050786.4982891763, 2751004.4492270155, 2738136.1539595537, 2755007.2647358393 })]
    [InlineData("Tariq", 120, 3, new[] { 2126714.2456181985, 2074143.4546832717, 2211359.0332452268, 1965726.3291667672 })]
    public void Each_Seed_Gives_Its_Pinned_Totals(string hero, int seconds, int targets, double[] totals)
    {
        var build = System.Text.Json.JsonSerializer.Deserialize<CharacterBuild>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{hero.ToLowerInvariant()}_character.json")))!;
        var result = new MonteCarloSimulator(build, AplParser.ParseScript(DefaultActionLists.Read(hero, DefaultActionLists.DefaultName)!))
            .Run(SimTime.FromSeconds(seconds), totals.Length, targets, seeds: FightSeeds.Of(1), degreeOfParallelism: 1, keepFightDamage: true);
        Assert.Equal(totals, result.IterationDamage);
    }
}
