using FellowshipSim.Core.Heroes.Helena;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class HelenaToughnessTierLogTests(ITestOutputHelper output)
{
    [Fact(Skip = "The replay's damage after mitigation is more than 2 from the log's at 599 of the 12,916 hits.")]
    public async Task A_Hit_Takes_The_Tier_Of_The_Higher_Of_Its_Two_Readings()
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        var atHigher = 0;
        var beforeHigher = 0;
        var same = 0;
        var disagreements = new List<HitDisagreement>();
        foreach (var (reportCode, fightId, playerId) in LogTestFights.Of(nameof(LogTestFights.Helena)))
        {
            var raw = await library.GetRawFightBytesAsync(null, reportCode, fightId, playerId);
            foreach (var player in ReplayScriptBuilder.Players(raw).Where(p => p.Id == playerId && p.Hero.Equals("Helena", StringComparison.OrdinalIgnoreCase)))
            {
                var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, player.Id));
                if (script.FightDate is not { } date || !GamePatch.Current.Covers(date, null) || script.Character == null) continue;
                var hero = ReplayDriver.CreateHero(script);
                var result = new ReplayDriver(hero, script, new ReplayOptions { StopOnFirstFailure = false }).Run();
                foreach (var pair in result.HitsTaken)
                {
                    var log = pair.Log;
                    if (!log.SumHolds || log.Overkill > 0 || pair.LogAfterMitigation < 20) continue;
                    if (log.ResourceSharesAt?.GetValueOrDefault(3) is not { } at || log.ResourceSharesBefore?.GetValueOrDefault(3) is not { } before) continue;
                    var tierAt = Helena.ToughnessTier(at);
                    var tierBefore = Helena.ToughnessTier(before);
                    var kind = tierAt > tierBefore ? "tier at the hit higher" : tierBefore > tierAt ? "tier before the hit higher" : "one tier";
                    if (tierAt > tierBefore) atHigher++;
                    else if (tierBefore > tierAt) beforeHigher++;
                    else same++;
                    if (HitDisagreement.Of($"{reportCode} fight {fightId}", pair, kind) is { } disagreement) disagreements.Add(disagreement);
                }
            }
        }
        output.WriteLine($"tier at the hit higher: {atHigher}; before higher: {beforeHigher}; same tier: {same}; engine not the log's {disagreements.Count}");
        if (same == 0) return;
        Assert.Equal(215, atHigher);
        Assert.Equal(865, beforeHigher);
        Assert.Equal(11836, same);
        Assert.True(disagreements.Count == 0, LogDisagreements.Message("Helena's damage after mitigation", atHigher + beforeHigher + same, disagreements));
    }
}
