using System.Text.Json;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Sylvie.Abilities;
using FellowshipSim.Core.Heroes.Sylvie.Talents;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class BlueysGambitLogTests(ITestOutputHelper output)
{
    private readonly record struct ProtectSpan(double From, double To, int Giver);

    [Fact(Skip = "The replay's damage after mitigation is more than 2 from the log's at 247 of the 3,800 hits.")]
    public async Task The_Protected_Ally_Takes_Five_Percent_Less_From_A_Sylvie_With_The_Talent()
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        var withTalent = 0;
        var without = 0;
        var disagreements = new List<HitDisagreement>();
        var protectId = LogIds.Effect(FluttercallProtect.ProtectEffectId);
        foreach (var (reportCode, fightId, playerId) in LogTestFights.Of(nameof(LogTestFights.Helena)))
        {
            var raw = await library.GetRawFightBytesAsync(null, reportCode, fightId, playerId);
            foreach (var player in ReplayScriptBuilder.Players(raw).Where(p => p.Id == playerId && p.Hero.Equals("Helena", StringComparison.OrdinalIgnoreCase)))
            {
                var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, player.Id));
                if (script.FightDate is not { } date || !GamePatch.Current.Covers(date, null) || script.Character == null) continue;
                var spans = new List<ProtectSpan>();
                using (var doc = JsonDocument.Parse(raw))
                {
                    var fightStart = doc.RootElement.GetProperty("fight").GetProperty("startTime").GetDouble();
                    var open = new Dictionary<int, double>();
                    foreach (var logEvent in doc.RootElement.GetProperty("events").EnumerateArray())
                    {
                        if (!logEvent.TryGetProperty("targetID", out var targetId) || targetId.GetInt32() != playerId) continue;
                        if (!logEvent.TryGetProperty("abilityGameID", out var abilityId) || abilityId.ValueKind != JsonValueKind.Number || (int)abilityId.GetDouble() != protectId) continue;
                        var type = logEvent.GetProperty("type").GetString() ?? "";
                        var giver = logEvent.GetProperty("sourceID").GetInt32();
                        var time = (logEvent.GetProperty("timestamp").GetDouble() - fightStart) / 1000.0;
                        if (type == "applybuff") open[giver] = time;
                        else if (type == "removebuff" && open.Remove(giver, out var from)) spans.Add(new ProtectSpan(from, time, giver));
                    }
                    foreach (var (giver, from) in open) spans.Add(new ProtectSpan(from, double.PositiveInfinity, giver));
                }
                if (spans.Count == 0) continue;
                var hero = ReplayDriver.CreateHero(script);
                var result = new ReplayDriver(hero, script, new ReplayOptions { StopOnFirstFailure = false }).Run();
                foreach (var pair in result.HitsTaken)
                {
                    var log = pair.Log;
                    if (!log.SumHolds || log.Overkill > 0 || pair.LogAfterMitigation < 20) continue;
                    var span = spans.FirstOrDefault(s => log.Time > s.From && log.Time < s.To);
                    if (span.Giver == 0) continue;
                    var talent = script.Players.TryGetValue(span.Giver.ToString(), out var giver) && giver.Talents.Contains(BlueysGambit.TalentId);
                    if (talent) withTalent++;
                    else without++;
                    if (HitDisagreement.Of($"{reportCode} fight {fightId}", pair, talent ? "Protect from a Sylvie with the talent" : "Protect from a Sylvie without the talent") is { } disagreement) disagreements.Add(disagreement);
                }
            }
        }
        output.WriteLine($"under Protect from a Sylvie with the talent: {withTalent}; without: {without}; engine not the log's {disagreements.Count}");
        if (withTalent + without == 0) return;
        Assert.Equal(1718, withTalent);
        Assert.Equal(2082, without);
        Assert.True(disagreements.Count == 0, LogDisagreements.Message("Helena's damage after mitigation under Fluttercall: Protect", withTalent + without, disagreements));
    }
}
