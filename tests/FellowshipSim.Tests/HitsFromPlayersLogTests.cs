using FellowshipSim.Core.Domain;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class HitsFromPlayersLogTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("Helena", 0, 0, 983, 1278)]
    [InlineData("Meiko", 2291, 0, 1320, 837)]
    [InlineData("Xavian", 1268, 6065, 901, 8914)]
    public async Task The_Replay_Has_Each_Hit_From_A_Player(string heroName, int staggerTicks, int transfers, int others, int absorbedEvents)
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        var pairSeconds = new ReplayOptions().AbsorbedPairSeconds;
        var stagger = 0;
        var transfer = 0;
        var other = 0;
        var lonely = 0;
        var total = 0;
        var fights = 0;
        var withRoom = new List<UnpairedEvent>();
        foreach (var (reportCode, fightId, playerId) in LogTestFights.Of(heroName))
        {
            var raw = await library.GetRawFightBytesAsync(null, reportCode, fightId, playerId);
            foreach (var player in ReplayScriptBuilder.Players(raw).Where(p => p.Id == playerId && p.Hero.Equals(heroName, StringComparison.OrdinalIgnoreCase)))
            {
                var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, player.Id));
                if (script.FightDate is not { } date || !GamePatch.Current.Covers(date, null) || script.Character == null) continue;
                fights++;
                foreach (var hit in script.Observations.HitsFromPlayers)
                {
                    if (hit.AbilityId == 1002696) stagger++;
                    else if (hit.AbilityId == 1002666) transfer++;
                    else other++;
                }
                var players = script.Players.Keys.Select(int.Parse).ToHashSet();
                var shares = HealthReplay.PairAbsorbed(script, pairSeconds);
                var paired = shares.Values.SelectMany(v => v).ToHashSet(ReferenceEqualityComparer.Instance);
                var hits = script.Observations.HitsTaken.Concat(script.Observations.HitsFromPlayers).ToList();
                var events = script.Observations.Absorbed.Where(a => a.Target == playerId && players.Contains(a.Attacker.Id)).ToList();
                total += events.Count;
                foreach (var absorbedEvent in events.Where(a => !paired.Contains(a)))
                {
                    lonely++;
                    var room = hits.Any(h => h.Source == absorbedEvent.Attacker
                        && (h.AbilityId == absorbedEvent.HitAbilityId || h.AbilityId == LogIds.Effect(absorbedEvent.HitAbilityId ?? 0))
                        && Math.Abs(h.Time - absorbedEvent.Time) <= pairSeconds
                        && (shares.TryGetValue(h, out var parts) ? parts.Sum(p => p.Amount) : 0.0) + absorbedEvent.Amount <= h.Absorbed);
                    if (room) withRoom.Add(UnpairedEvent.Of($"{reportCode} fight {fightId}", absorbedEvent));
                }
            }
        }
        if (fights == 0) return;
        output.WriteLine($"{heroName}: Stagger ticks {stagger}, Aura of Solace transfers {transfer}, others {other}; absorbed events of players' hits {total}, unpaired {lonely}, unpaired with a hit's room {withRoom.Count}");
        Assert.Equal(staggerTicks, stagger);
        Assert.Equal(transfers, transfer);
        Assert.Equal(others, other);
        Assert.Equal(absorbedEvents, total);
        Assert.True(withRoom.Count == 0, LogDisagreements.Message($"{heroName}'s unpaired absorbed events of players' hits with no hit of theirs that has room for them", lonely, withRoom));
    }
}
