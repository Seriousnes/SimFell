using System.Text.Json;
using FellowshipSim.Core;
using FellowshipSim.Core.APL;
using FellowshipSim.Core.Import;
using FellowshipSim.Core.Overrides;
using FellowshipSim.Engine;

namespace FellowshipSim.Tests;

public class OverrideExtremesTests
{
    private static readonly double[] Extremes = [0, 1, 1e9];

    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(60);

    public static TheoryData<string> Heroes => [.. Catalog.Heroes.Keys];

    private static CharacterBuild BuildOf(string hero) => new()
    {
        Name = "x", Hero = hero, PrimaryStat = 1000, Stamina = 500, CritRating = 200, HasteRating = 200, SpiritRating = 100,
        Talents = [.. Catalog.CreateHero(hero).TalentTreeSlots.Select(slot => slot.TalentId)],
    };

    private static string EveryAbility(CharacterBuild build)
    {
        var slugs = HeroImporter.Import(build).Abilities.OrderByDescending(ability => ability.BaseCooldownSeconds).Select(ability => AplNames.Slug(ability.Name)).Distinct();
        return string.Join('\n', slugs.Select((slug, at) => $"actions{(at == 0 ? "" : "+")}=/{slug}"));
    }

    [Theory]
    [MemberData(nameof(Heroes))]
    public async Task Each_Value_At_0_1_And_A_Billion_Gives_A_Finite_Result_Or_A_Problem_With_Its_Line(string hero)
    {
        var build = BuildOf(hero);
        var profile = new SimcProfile(build, EveryAbility(build));
        var names = OverrideNames.Of(build);
        var engine = new LocalSimEngine();
        foreach (var kind in EngineOverrideLine.Kinds)
        {
            foreach (var record in names.Records(kind))
            {
                foreach (var value in record.Values)
                {
                    foreach (var amount in Extremes)
                    {
                        var entry = new EngineOverride(kind, record.Slug, value.Name, amount);
                        if (new OverrideCheck(build, [entry]).Problem(entry) != null) continue;
                        var line = EngineOverrideLine.Format(entry);
                        var settings = new SimSettings(1, 30, TargetCount: 3, DegreeOfParallelism: 1, StartingSpirit: 100, Overrides: [entry]);
                        try
                        {
                            var result = await engine.SimulateAsync(profile, settings).WaitAsync(Longest);
                            JsonSerializer.Serialize(Stream.Null, result, JsonSerializerOptions.Web);
                        }
                        catch (SimEngineException problem)
                        {
                            Assert.EndsWith($" with these overrides: {line[EngineOverrideLine.Prefix.Length..]}", problem.Message);
                        }
                        catch (TimeoutException)
                        {
                            Assert.Fail($"{line} is still running after {Longest.TotalSeconds} seconds");
                        }
                    }
                }
            }
        }
    }
}
