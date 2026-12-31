using FellowshipSim.Core.Heroes.Vigour.Abilities;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;

namespace FellowshipSim.Tests;

public class VigourReplayTests
{
    private static async Task<ReplayResult?> Replay(string reportCode, int fightId)
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        foreach (var (code, fight, playerId) in library.ListDownloadedFights())
        {
            if (code != reportCode || fight != fightId) continue;
            var raw = await library.GetRawFightBytesAsync(null, code, fight, playerId);
            if (!ReplayScriptBuilder.Players(raw).Any(p => p.Id == playerId && p.Hero == "Vigour")) continue;
            var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, playerId));
            return new ReplayDriver(ReplayDriver.CreateHero(script), script, new ReplayOptions { StopOnFirstFailure = false }).Run();
        }
        return null;
    }

    [Theory]
    [InlineData("D1fBhVPkwYKXWbpr", 1, 1231, 11)]
    [InlineData("XyGpcHjNaAzgk7mW", 22, 2064, 7)]
    public async Task Dawnbreaker_Orb_Hits_Strike_The_Logged_Enemy(string reportCode, int fightId, int logHits, int unmatchedAtMost)
    {
        if (await Replay(reportCode, fightId) is not { } result) return;
        var orb = DawnbreakerOrb.AbilityId;
        var matched = result.AllHits.Where(h => h.AbilityId == orb && h.Log != null && h.LandedTime.HasValue).Select(h => h.Log!).ToHashSet();
        var log = result.LogDamage.Where(h => h.AbilityId == orb).ToList();
        Assert.Equal(logHits, log.Count);
        Assert.InRange(log.Count(h => !matched.Contains(h)), 0, unmatchedAtMost);
    }
}
