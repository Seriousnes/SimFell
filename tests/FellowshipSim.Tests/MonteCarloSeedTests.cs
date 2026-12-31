using FellowshipSim.Core.APL;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests;

public class MonteCarloSeedTests
{
    [Theory]
    [InlineData("Rime", 120, 3, new[] { 3113732.5989324721, 2796753.1478638356, 3000804.2659834633, 2946364.1172045236 })]
    [InlineData("Ardeos", 120, 3, new[] { 3226212.9642361738, 3277425.2320836401, 3439980.3804202876, 3032140.6085740165 })]
    [InlineData("Gunde", 120, 3, new[] { 4978649.3758925796, 4460506.5828212276, 4408575.921046285, 4516430.629395064 })]
    [InlineData("Mara", 120, 3, new[] { 3050786.4982891763, 2751004.4492270155, 2738136.1539595537, 2755007.2647358393 })]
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
