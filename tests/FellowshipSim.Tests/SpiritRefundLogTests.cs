using FellowshipSim.Core.Domain;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class SpiritRefundLogTests(ITestOutputHelper output)
{
    private readonly record struct Row(string Hero, string Fight, double Rolls, double Expected, double Procs);

    [Fact]
    public async Task Logged_Spirit_Refunds_Are_Within_3_Deviations_Of_The_Chance()
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        var rows = new List<Row>();
        foreach (var (reportCode, fightId, playerId) in library.ListDownloadedFights())
        {
            var raw = await library.GetRawFightBytesAsync(null, reportCode, fightId, playerId);
            if (LoggedScripts.Of(raw, playerId, $"{reportCode} {fightId}", output) is not { Character: not null } script) continue;
            if (script.FightDate is not { } date || !GamePatch.Current.Covers(date, null)) continue;
            var result = new ReplayDriver(ReplayDriver.CreateHero(script), script, new ReplayOptions { StopOnFirstFailure = false }).Run();
            if (result.ProcStats.FirstOrDefault(p => p.Key == Hero.SpiritRefundProc.Name) is not { } stats) continue;
            rows.Add(new Row(script.Player.Hero!, $"{reportCode} {fightId} p{playerId}", stats.Rolls, stats.ExpectedProcs, stats.Procs));
        }
        foreach (var hero in rows.GroupBy(r => r.Hero).OrderBy(g => g.Key))
        {
            output.WriteLine($"{hero.Key}: {hero.Count()} fights, {hero.Sum(r => r.Rolls)} rolls, {hero.Sum(r => r.Expected):F1} expected, {hero.Sum(r => r.Procs)} logged, {Deviations(hero):F2} deviations");
            foreach (var row in hero) output.WriteLine($"   {row.Fight}: {row.Rolls} rolls, {row.Expected:F1} expected, {row.Procs} logged");
        }
        output.WriteLine($"all: {rows.Sum(r => r.Rolls)} rolls, {rows.Sum(r => r.Expected):F1} expected, {rows.Sum(r => r.Procs)} logged, {Deviations(rows):F2} deviations");
        Assert.True(Math.Abs(Deviations(rows)) <= 3, "the logged Spirit Refunds are over 3 standard deviations from the expected number");
        foreach (var hero in rows.GroupBy(r => r.Hero)) Assert.True(Math.Abs(Deviations(hero)) <= 3, $"{hero.Key}: {Deviations(hero):F2} deviations");
    }

    private static double Deviations(IEnumerable<Row> rows)
    {
        var all = rows.Where(r => r.Rolls > 0).ToList();
        var variance = all.Sum(r => r.Expected * (1 - r.Expected / r.Rolls));
        return variance <= 0 ? 0 : (all.Sum(r => r.Procs) - all.Sum(r => r.Expected)) / Math.Sqrt(variance);
    }
}
