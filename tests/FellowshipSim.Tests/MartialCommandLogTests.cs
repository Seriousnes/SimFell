using System.Text.RegularExpressions;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public partial class MartialCommandLogTests(ITestOutputHelper output)
{
    private const int PartyBuffLogId = 1001240;

    [GeneratedRegex(@"^(.+)_fight(\d+)(?:_p(\d+))?\.raw\.json$")]
    private static partial Regex FightName();

    [Fact]
    public async Task Hits_On_An_Ally_Under_Martial_Command_Take_The_Logs_Damage()
    {
        var hits = 0;
        var close = 0;
        foreach (var file in Directory.Exists(WholeFightFiles.FightsDirectory) ? Directory.GetFiles(WholeFightFiles.FightsDirectory, "*.raw.json") : [])
        {
            if (FightName().Match(Path.GetFileName(file)) is not { Success: true } match) continue;
            var raw = await File.ReadAllBytesAsync(file);
            if (raw.AsSpan().IndexOf("1001240"u8) < 0) continue;
            var fight = $"{match.Groups[1].Value} {match.Groups[2].Value}";
            foreach (var player in ReplayScriptBuilder.Players(raw).Where(p => p.Hero is not (null or "Helena")))
            {
                if (match.Groups[3] is { Success: true } slice && slice.Value != player.Id.ToString()) continue;
                if (GameHeroData.ByName(player.Hero!)?.Role is not Role.Healer) continue;
                if (LoggedScripts.Of(raw, player.Id, fight, output) is not { Character: not null, FightDate: { } date } script || !GamePatch.Current.Covers(date, null)) continue;
                var ratios = Ratios(script);
                var atLog = ratios.Count(r => Math.Abs(r - 1) <= 0.005);
                hits += ratios.Count;
                close += atLog;
                output.WriteLine($"{Path.GetFileName(file)} {player.Hero}: {atLog} of {ratios.Count} hits within 0.5%");
            }
        }
        output.WriteLine($"all: {close} of {hits}");
        Assert.True(close >= 0.85 * hits, $"{close} of {hits} hits within 0.5% of the log");
    }

    private static List<double> Ratios(ReplayScript script)
    {
        var events = script.Commands.Where(c => c.Kind == CommandKind.ExternalAura && c.AbilityId == PartyBuffLogId && c.Target?.Id == script.Player.Id)
            .OrderBy(c => c.Time).ToList();
        var result = new ReplayDriver(ReplayDriver.CreateHero(script), script, new ReplayOptions { StopOnFirstFailure = false }).Run();
        var ratios = new List<double>();
        foreach (var pair in result.HitsTaken)
        {
            var log = pair.Log;
            if (!log.SumHolds || log.Overkill > 0 || pair.LogAfterMitigation < 200 || pair.EngineAfterMitigation <= 0) continue;
            if (pair.Engine.Outcome != IncomingOutcomes.FromHitType(log.HitType)) continue;
            if ((pair.Flags & (EffectCalculationFlags.PhysicalIncomingDamageMultiplier | EffectCalculationFlags.MagicalIncomingDamageMultiplier)) == 0) continue;
            if (events.LastOrDefault(c => c.Time <= log.Time) is not { AuraEventType: LogAuraType.ApplyBuff or LogAuraType.RefreshBuff }) continue;
            ratios.Add(pair.EngineAfterMitigation / pair.LogAfterMitigation);
        }
        return ratios;
    }
}
