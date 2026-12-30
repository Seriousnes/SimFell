using FellowshipSim.Core.APL;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests;

public class MonteCarloSeedTests
{
    [Theory]
    [InlineData("Rime", 120, 3, new[] { 2996745.8232038259, 3001287.3135884879, 3050838.1606932273, 2960717.8962471071 })]
    [InlineData("Gunde", 120, 3, new[] { 4364916.2020598697, 4773186.7905498371, 4921987.0810672436, 4470266.2704702616 })]
    [InlineData("Ardeos", 120, 3, new[] { 3108440.009019074, 3353458.900992325, 3132413.9886835963, 3075953.1547253388 })]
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
