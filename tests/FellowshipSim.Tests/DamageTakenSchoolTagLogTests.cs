using FellowshipSim.Core.Domain;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class DamageTakenSchoolTagLogTests(ITestOutputHelper output)
{
    private const int ShatterstrikeAbilityId = 756;
    private const int FrozenLogId = 1000920;

    private sealed record Row(string Hero, string Fight, int AbilityId, bool Frozen, double Ratio);

    private static bool Untagged(int logId) => IncomingHitTerms.CreatureHitOf(logId) is { School: not null, SchoolTagged: false };

    private async Task<List<Row>> ReadRows()
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        var rows = new List<Row>();
        foreach (var (reportCode, fightId, playerId) in library.ListDownloadedFights())
        {
            var raw = await library.GetRawFightBytesAsync(null, reportCode, fightId, playerId);
            foreach (var player in ReplayScriptBuilder.Players(raw).Where(p => p.Id == playerId && p.Hero != null))
            {
                if (LoggedScripts.Of(raw, player.Id, $"{reportCode} {fightId}", output) is not { } script) continue;
                if (script.FightDate is not { } date || !GamePatch.Current.Covers(date, null) || script.Character == null) continue;
                if (!script.Observations.HitsTaken.Any(h => h.AbilityId == ShatterstrikeAbilityId || Untagged(h.AbilityId))) continue;
                var frozen = script.Commands.Where(c => c.Kind == CommandKind.ExternalAura && c.AbilityId == FrozenLogId && c.Target?.Id == player.Id)
                    .OrderBy(c => c.Time).ToList();
                var hero = ReplayDriver.CreateHero(script);
                var result = new ReplayDriver(hero, script, new ReplayOptions { StopOnFirstFailure = false }).Run();
                foreach (var pair in result.HitsTaken)
                {
                    var log = pair.Log;
                    if (log.AbilityId != ShatterstrikeAbilityId && !Untagged(log.AbilityId)) continue;
                    if (!log.SumHolds || log.Overkill > 0 || pair.LogAfterMitigation < 20 || pair.EngineAfterMitigation <= 0) continue;
                    if (pair.Engine.Outcome != IncomingOutcomes.FromHitType(log.HitType)) continue;
                    var last = frozen.LastOrDefault(c => c.Time <= log.Time);
                    rows.Add(new Row(player.Hero!, $"{reportCode} {fightId}", log.AbilityId,
                        last is { AuraEventType: LogAuraType.ApplyDebuff or LogAuraType.RefreshDebuff },
                        pair.EngineAfterMitigation / pair.LogAfterMitigation));
                }
            }
        }
        return rows;
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? double.NaN : sorted[sorted.Count / 2];
    }

    private static int Close(IEnumerable<double> ratios) => ratios.Count(r => Math.Abs(r - 1) <= 0.02);

    [Fact]
    public async Task Shatterstrike_Takes_The_Logs_Damage_On_A_Player_Without_Frozen()
    {
        var rows = await ReadRows();
        foreach (var group in rows.GroupBy(r => r with { Ratio = 0 }).OrderBy(g => g.Key.AbilityId).ThenBy(g => g.Key.Fight))
        {
            var ratios = group.Select(r => r.Ratio).ToList();
            output.WriteLine($"{group.Key}: hits {ratios.Count}, median {Median(ratios):F4}, within 2% {Close(ratios)}");
        }
        var unfrozen = rows.Where(r => r.AbilityId == ShatterstrikeAbilityId && !r.Frozen).Select(r => r.Ratio).ToList();
        Assert.Equal(unfrozen.Count, Close(unfrozen));
    }
}
