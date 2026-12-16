using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class AbsorbedPairingTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("Helena", 40826)]
    [InlineData("Meiko", 17275)]
    [InlineData("Xavian", 23370)]
    public async Task Each_Absorbed_Event_Of_An_Enemy_Pairs_With_Its_Hit(string heroName, int events)
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        var eventCount = 0;
        var unpaired = new List<UnpairedEvent>();
        var over = 0;
        foreach (var (reportCode, fightId, playerId) in LogTestFights.Of(heroName))
        {
            var raw = await library.GetRawFightBytesAsync(null, reportCode, fightId, playerId);
            foreach (var player in ReplayScriptBuilder.Players(raw).Where(x => x.Id == playerId && x.Hero.Equals(heroName, StringComparison.OrdinalIgnoreCase)))
            {
                var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, player.Id));
                if (script.FightDate is not { } date || !GamePatch.Current.Covers(date, null)) continue;
                var shares = HealthReplay.PairAbsorbed(script, new ReplayOptions().AbsorbedPairSeconds);
                var taken = shares.Values.SelectMany(s => s).ToHashSet(ReferenceEqualityComparer.Instance);
                foreach (var absorbedEvent in script.Observations.Absorbed.Where(a => a.Target == playerId && !script.Players.ContainsKey(a.Attacker.Id.ToString())))
                {
                    eventCount++;
                    if (!taken.Contains(absorbedEvent)) unpaired.Add(UnpairedEvent.Of($"{reportCode} fight {fightId}", absorbedEvent));
                }
                over += shares.Count(s => !s.Key.MitigationUnlogged && s.Value.Sum(e => e.Amount) > s.Key.Absorbed + s.Value.Count + 1);
            }
        }
        output.WriteLine($"{heroName}: absorbed events of enemies {eventCount}, unpaired {unpaired.Count}");
        if (eventCount == 0) return;
        Assert.Equal(0, over);
        Assert.Equal(events, eventCount);
        Assert.True(unpaired.Count == 0, LogDisagreements.Message($"{heroName}'s absorbed events of enemies paired with a hit", eventCount, unpaired));
    }
}
