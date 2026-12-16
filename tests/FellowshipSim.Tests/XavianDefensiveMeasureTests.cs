using System.Globalization;
using System.Text;
using System.Text.Json;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Xavian.Abilities;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class XavianDefensiveMeasureTests(ITestOutputHelper output)
{
    private const string XavianSubType = "Xavian";
    private const string PlayerType = "Player";
    private const string CastType = "cast";
    private const string DamageType = "damage";
    private const string RemoveBuff = "removebuff";
    private const string TypeProperty = "type";
    private const string TargetProperty = "targetID";
    private const string SourceProperty = "sourceID";
    private const string AbilityProperty = "abilityGameID";
    private const string TimestampProperty = "timestamp";
    private const double WindowSeconds = 1.5;
    private const double SecondsPerMinute = 60;

    private sealed record Defensive(string Name, int AbilityId, int[] EffectIds);

    private static readonly Defensive[] Defensives =
    [
        new(SolarShield.AbilityName, SolarShield.AbilityId, [SolarShield.Buff.LogId]),
        new(ShiningHalo.AbilityName, ShiningHalo.AbilityId, [ShiningHalo.Buff.LogId]),
        new(DecreeOfTheSun.AbilityName, DecreeOfTheSun.AbilityId, [DecreeOfTheSun.Immunity.LogId, DecreeOfTheSun.DamageReduction.LogId]),
    ];

    private readonly record struct Span(double Start, double End);

    private sealed record TankHit(string Name, PatternCastHit Hit);

    private sealed record MetHit(string Group, bool[] Up, double[] SinceCast, double Unmitigated, double AfterMitigation);

    [Fact]
    public void Defensives_Of_Logged_Xavian_Tanks_At_Boss_Mechanics()
    {
        if (Environment.GetEnvironmentVariable("XAVIAN_DEFENSIVE_MEASURE") != "1")
        {
            output.WriteLine("Set XAVIAN_DEFENSIVE_MEASURE=1, with the fights in data/fights.");
            return;
        }
        var hits = new List<MetHit>();
        var casts = new double[Defensives.Length];
        var castsInWarning = new double[Defensives.Length];
        var castsOnOthers = new double[Defensives.Length];
        var perFight = new StringBuilder();
        var seconds = 0.0;
        var fights = 0;
        foreach (var path in WholeFightFiles.All())
        {
            var raw = File.ReadAllBytes(path);
            using var document = JsonDocument.Parse(raw, new JsonDocumentOptions { MaxDepth = 256 });
            var root = document.RootElement;
            var actors = root.GetProperty("master_data").GetProperty("actors").EnumerateArray().ToList();
            var xavians = actors.Where(a => a.GetProperty(TypeProperty).GetString() == PlayerType && a.GetProperty("subType").GetString() == XavianSubType)
                .Select(a => a.GetProperty("id").GetInt32()).ToHashSet();
            if (xavians.Count == 0) continue;
            using (var summary = WholeFight.ToDungeonFight(raw))
            {
                var reportStart = DateTimeOffset.FromUnixTimeMilliseconds((long)summary.RootElement.GetProperty("report_start_time").GetDouble()).UtcDateTime;
                if (!GamePatch.Current.Covers(reportStart, null)) continue;
            }
            PatternReading reading;
            try
            {
                reading = PatternReader.Read(raw, fight: Path.GetFileName(path));
            }
            catch (InvalidDataException)
            {
                continue;
            }
            var groups = reading.Groups.Where(g => g.Name is PatternReader.TankBuster or PatternReader.Spell && g.Target == IncomingHitTarget.Tank && g.Phase == IncomingHitPhase.Boss).ToList();
            var start = root.GetProperty("fight").GetProperty("startTime").GetDouble();
            var end = root.GetProperty("fight").GetProperty("endTime").GetDouble();
            var events = root.GetProperty("events").EnumerateArray().ToList();
            var tankHits = groups.SelectMany(g => g.CastList.SelectMany(c => c.Hits).Where(h => xavians.Contains(h.Target)).Select(h => new TankHit(g.Name, h))).ToList();
            if (tankHits.Count == 0) continue;
            var tank = tankHits.GroupBy(h => h.Hit.Target).MaxBy(g => g.Count())!.Key;
            fights++;
            seconds += (end - start) / SimTime.MillisecondsPerSecond;
            var spans = Defensives.Select(_ => new List<Span>()).ToArray();
            var castTimes = Defensives.Select(_ => new List<double>()).ToArray();
            var openSince = new Dictionary<int, double>();
            foreach (var logEvent in events)
            {
                var type = Str(logEvent, TypeProperty);
                var ability = (int)Num(logEvent, AbilityProperty);
                var time = (Num(logEvent, TimestampProperty) - start) / SimTime.MillisecondsPerSecond;
                for (var d = 0; d < Defensives.Length; d++)
                {
                    if (type == CastType && Int(logEvent, SourceProperty) == tank && ability == Defensives[d].AbilityId && (castTimes[d].Count == 0 || castTimes[d][^1] != time))
                    {
                        castTimes[d].Add(time);
                        if (Int(logEvent, TargetProperty) is var castTarget && castTarget != tank && castTarget > 0) castsOnOthers[d]++;
                    }
                    if (Int(logEvent, TargetProperty) != tank || !Defensives[d].EffectIds.Contains(ability)) continue;
                    if (type == RemoveBuff)
                    {
                        spans[d].Add(new Span(openSince.GetValueOrDefault(ability, 0), time));
                        openSince.Remove(ability);
                    }
                    else if (type.EndsWith("buff", StringComparison.Ordinal)) openSince.TryAdd(ability, time);
                }
            }
            foreach (var (ability, since) in openSince)
            {
                var index = Array.FindIndex(Defensives, d => d.EffectIds.Contains(ability));
                spans[index].Add(new Span(since, (end - start) / SimTime.MillisecondsPerSecond));
            }
            for (var d = 0; d < Defensives.Length; d++)
            {
                casts[d] += castTimes[d].Count;
                castsInWarning[d] += castTimes[d].Count(c => tankHits.Any(h => h.Hit.Target == tank && h.Hit.Seconds - c is >= 0 and <= WindowSeconds));
            }
            var fightMinutes = (end - start) / SimTime.MillisecondsPerSecond / SecondsPerMinute;
            perFight.AppendLine(CultureInfo.InvariantCulture,
                $"{Path.GetFileName(path)} tank {tank} {fightMinutes:F1} min: {string.Join(", ", Defensives.Select((d, i) => $"{d.Name} {castTimes[i].Count} ({castTimes[i].Count / fightMinutes:F2}/min)"))}");
            foreach (var entry in tankHits.Where(h => h.Hit.Target == tank))
            {
                var at = entry.Hit.Seconds;
                var damage = events.Where(e => Str(e, TypeProperty) == DamageType && Int(e, TargetProperty) == tank
                        && Math.Abs(Num(e, TimestampProperty) - start - at * SimTime.MillisecondsPerSecond) < 1)
                    .MaxBy(e => Num(e, "unmitigatedAmount"));
                var unmitigated = Num(damage, "unmitigatedAmount");
                var after = Num(damage, "amount") + Num(damage, "absorbed");
                var up = spans.Select(list => list.Any(s => s.Start <= at && at <= s.End)).ToArray();
                var since = castTimes.Select(list => list.Where(c => c <= at).DefaultIfEmpty(double.NaN).Max() is var last ? at - last : double.NaN).ToArray();
                hits.Add(new MetHit(entry.Name, up, since, unmitigated, after));
            }
        }

        var text = new StringBuilder();
        text.AppendLine(CultureInfo.InvariantCulture, $"{fights} fights with a Xavian tank, {seconds / SecondsPerMinute:F1} minutes");
        for (var d = 0; d < Defensives.Length; d++)
            text.AppendLine(CultureInfo.InvariantCulture, $"{Defensives[d].Name}: {casts[d] / (seconds / SecondsPerMinute):F2} casts a minute, {castsOnOthers[d] / (seconds / SecondsPerMinute):F2} of them on another member, {castsInWarning[d] / (seconds / SecondsPerMinute):F3} a minute within {WindowSeconds} s before a boss mechanic hit on the tank");
        foreach (var byGroup in hits.GroupBy(h => h.Group))
        {
            var list = byGroup.ToList();
            var landed = list.Where(h => h.Unmitigated > 0).ToList();
            text.AppendLine(CultureInfo.InvariantCulture, $"{byGroup.Key}: {list.Count} hits on the tank, share after mitigation before absorbs {landed.Sum(h => h.AfterMitigation) / landed.Sum(h => h.Unmitigated):F3}, mean of each hit's {landed.Average(h => h.AfterMitigation / h.Unmitigated):F3}");
            for (var d = 0; d < Defensives.Length; d++)
            {
                var met = list.Count(h => h.Up[d]);
                var recent = list.Where(h => h.Up[d] && !double.IsNaN(h.SinceCast[d])).Select(h => h.SinceCast[d]).Order().ToList();
                text.AppendLine(CultureInfo.InvariantCulture,
                    $"  {Defensives[d].Name} up at {met} ({(double)met / list.Count:P1}); seconds from its cast to the hit p25 {Quantile(recent, 0.25):F1} p50 {Quantile(recent, 0.5):F1} p75 {Quantile(recent, 0.75):F1}");
            }
            text.AppendLine(CultureInfo.InvariantCulture, $"  none up at {list.Count(h => !h.Up.Any(u => u))}");
        }
        text.Append(perFight);
        output.WriteLine(text.ToString());
        if (Environment.GetEnvironmentVariable("XAVIAN_DEFENSIVE_MEASURE_OUT") is { Length: > 0 } file) File.WriteAllText(file, text.ToString());
    }

    private static double Quantile(List<double> sorted, double quantile) => sorted.Count == 0 ? double.NaN : sorted[(int)Math.Min(sorted.Count - 1, quantile * sorted.Count)];

    private static string Str(JsonElement logEvent, string property) =>
        logEvent.ValueKind == JsonValueKind.Object && logEvent.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private static double Num(JsonElement logEvent, string property) =>
        logEvent.ValueKind == JsonValueKind.Object && logEvent.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    private static int Int(JsonElement logEvent, string property) =>
        logEvent.ValueKind == JsonValueKind.Object && logEvent.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? (int)value.GetDouble() : -1;
}
