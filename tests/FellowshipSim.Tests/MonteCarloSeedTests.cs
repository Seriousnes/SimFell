using FellowshipSim.Core.APL;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests;

public class MonteCarloSeedTests
{
    [Theory]
    [InlineData("Rime", 120, 3, new[] { 3113732.5989324721, 2796753.1478638356, 3000804.2659834633, 2946364.1172045236 })]
    [InlineData("Ardeos", 120, 3, new[] { 3226212.9642361738, 3277425.2320836401, 3439980.3804202876, 3032140.6085740165 })]
    [InlineData("Gunde", 120, 3, new[] { 4559736.0572441146, 4206697.4035460865, 4380904.1899929801, 4670864.5548586929 })]
    [InlineData("Mara", 120, 3, new[] { 2944768.9739385108, 2716317.9985307776, 2404752.0767699354, 2527464.1928688004 })]
    [InlineData("Tariq", 120, 3, new[] { 2143605.3615273517, 2074143.4546832717, 2079438.7224480258, 1965726.3291667672 })]
    public void Each_Seed_Gives_Its_Pinned_Totals(string hero, int seconds, int targets, double[] totals)
    {
        var build = System.Text.Json.JsonSerializer.Deserialize<CharacterBuild>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{hero.ToLowerInvariant()}_character.json")))!;
        var result = new MonteCarloSimulator(build, AplParser.ParseScript(DefaultActionLists.Read(hero, DefaultActionLists.DefaultName)!))
            .Run(SimTime.FromSeconds(seconds), totals.Length, targets, seeds: FightSeeds.Of(1), degreeOfParallelism: 1, keepFightDamage: true);
        Assert.Equal(totals, result.IterationDamage);
    }
}
