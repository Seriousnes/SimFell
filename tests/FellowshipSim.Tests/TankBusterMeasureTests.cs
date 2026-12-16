using System.Globalization;
using System.Text;
using System.Text.Json;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Dungeons;
using FellowshipSim.Core.Engine;
using FellowshipSim.Engine.Replay;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class TankBusterMeasureTests(ITestOutputHelper output)
{
    private sealed record BusterHit(string Fight, int Level, string Hero, string Boss, long Ability, string AbilityName, DamageSchool School,
        string Preset, int HitType, double Base, double Unmitigated, double Amount, double Absorbed, double AbsorbLeft, double MaxHealth, double HealthBefore,
        double AbsorbBefore, double? WarningSeconds, double? HealthAtCast, int HitsOfCast, bool Death)
    {
        public double HealthLost => LoggedHit.HealthLostOf(Amount, Absorbed, AbsorbLeft);

        public double AfterMitigation => HealthLost + Absorbed;

        public double Share => Unmitigated > 0 ? AfterMitigation / Unmitigated : 0;

        public bool Landed => HitType is (int)RawHitType.Hit or (int)RawHitType.Critical or (int)RawHitType.Block;

        public double AtDefaultLevel => Base * DifficultyScaling.At(DungeonProfile.DefaultDifficulty)!.Damage * Share / MaxHealth;
    }

    private const string MeasuredTankFight = "3q9Za4BWJmVLgHy1_fight16";

    private readonly record struct ResourceRead(double Health, double Max, double Absorb);

    [Fact]
    public void Each_Logged_Tank_Buster_Of_The_Patch()
    {
        if (Environment.GetEnvironmentVariable("TANK_BUSTER_MEASURE") != "1")
        {
            output.WriteLine("Set TANK_BUSTER_MEASURE=1, with the fights in data/fights.");
            return;
        }
        var groupName = Environment.GetEnvironmentVariable("TANK_BUSTER_MEASURE_GROUP") is { Length: > 0 } named ? named : PatternReader.TankBuster;
        var lowest = int.TryParse(Environment.GetEnvironmentVariable("TANK_BUSTER_MEASURE_LOWEST"), out var configured) ? configured : 0;
        var busters = new List<BusterHit>();
        var bossSeconds = 0.0;
        var fights = 0;
        foreach (var (path, raw) in DefaultPatternFights.Of([.. DefaultPatternFights.Fights, MeasuredTankFight]))
        {
            var name = Path.GetFileName(path).Replace(".raw.json", "");
            var reading = PatternReader.Read(raw, fight: name);
            bossSeconds += reading.BossSeconds;
            fights++;
            var groups = reading.Groups.Where(g => g.Name == groupName && g.Target == IncomingHitTarget.Tank && g.Phase == IncomingHitPhase.Boss).ToList();
            foreach (var group in groups)
            {
                var school = group.School ?? group.Schools.MaxBy(s => s.Value).Key;
                busters.AddRange(Read(name, raw, group.CastList, school));
            }
        }
        busters = [.. busters.Where(b => b.Level >= lowest)];

        var text = new StringBuilder();
        text.AppendLine(CultureInfo.InvariantCulture, $"{fights} files, {bossSeconds:F0} boss seconds, {busters.Count} boss {groupName} hits on the tank at level {lowest} or above");
        text.AppendLine("Share is damage after mitigation before absorbs over unmitigated damage. E40 is that damage at Eternal 40's damage scale over the logged max health.");
        foreach (var hit in busters)
        {
            text.AppendLine(CultureInfo.InvariantCulture,
                $"{hit.Fight} L{hit.Level} {hit.Hero} {hit.Boss} | {hit.AbilityName} {hit.Ability} {hit.School} {hit.Preset} hit={hit.HitType} base={hit.Base:F0} unmit={hit.Unmitigated:F0} " +
                $"share={hit.Share:F3} after={hit.AfterMitigation / hit.MaxHealth:F2} lost={hit.HealthLost / hit.MaxHealth:F2} e40={hit.AtDefaultLevel:F2} " +
                $"before={hit.HealthBefore / hit.MaxHealth:F2} absorb={hit.AbsorbBefore / hit.MaxHealth:F2} warn={Text(hit.WarningSeconds)} atCast={Text(hit.HealthAtCast / hit.MaxHealth)} " +
                $"hits={hit.HitsOfCast} death={hit.Death}");
        }
        text.AppendLine();
        foreach (var byAbility in busters.GroupBy(b => b.AbilityName).OrderByDescending(g => g.Count()))
        {
            var list = byAbility.ToList();
            var landedHits = list.Where(b => b.Landed).ToList();
            text.AppendLine(CultureInfo.InvariantCulture,
                $"{byAbility.Key}: {list.Count} hits, {string.Join("/", list.Select(b => $"{b.School} {b.Preset}").Distinct())}, hit types {string.Join(" ", list.GroupBy(b => b.HitType).Select(g => $"{(RawHitType)g.Key}:{g.Count()}"))}, " +
                $"median base {Median(landedHits.Select(b => b.Base)):F0}, median share {Median(landedHits.Select(b => b.Share)):F3}, " +
                $"median warning {Median(list.Where(b => b.WarningSeconds != null).Select(b => b.WarningSeconds!.Value)):F2} ({list.Count(b => b.WarningSeconds != null)} with a cast), hits a cast {string.Join(",", list.Select(b => b.HitsOfCast).Distinct())}");
        }
        text.AppendLine();
        var landed = busters.Where(b => b.Landed).ToList();
        text.AppendLine(CultureInfo.InvariantCulture, $"Rate: one every {bossSeconds / busters.Count:F1} boss seconds; landed {landed.Count}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Schools: {string.Join(" ", busters.GroupBy(b => b.School).Select(g => $"{g.Key}:{g.Count()}"))}; presets {string.Join(" ", busters.GroupBy(b => b.Preset).Select(g => $"{g.Key}:{g.Count()}"))}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Hit types: {string.Join(" ", busters.GroupBy(b => b.HitType).Select(g => $"{(RawHitType)g.Key}:{g.Count()}"))}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Base: mean {landed.Average(b => b.Base):F1}, median {Median(landed.Select(b => b.Base)):F1}");
        foreach (var bySchool in landed.GroupBy(b => b.School))
            text.AppendLine(CultureInfo.InvariantCulture, $"Share, {bySchool.Key}: mean {bySchool.Average(b => b.Share):F3}; by hero {string.Join(", ", bySchool.GroupBy(b => b.Hero).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Average(b => b.Share):F3} ({g.Count()})"))}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Share, both schools, by hero: {string.Join(", ", landed.GroupBy(b => b.Hero).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Average(b => b.Share):F3} ({g.Count()})"))}");
        text.AppendLine(CultureInfo.InvariantCulture, $"After mitigation over max health at Eternal 40: {Quantiles(landed.Select(b => b.AtDefaultLevel))}; at or above 1: {landed.Count(b => b.AtDefaultLevel >= 1)} of {landed.Count}");
        text.AppendLine(CultureInfo.InvariantCulture, $"After mitigation over max health as logged: {Quantiles(landed.Select(b => b.AfterMitigation / b.MaxHealth))}; at or above 1: {landed.Count(b => b.AfterMitigation >= b.MaxHealth)}; after absorbs at or above 1: {landed.Count(b => b.HealthLost >= b.MaxHealth)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Health before over max: {Quantiles(landed.Select(b => b.HealthBefore / b.MaxHealth))}; at full {landed.Count(b => b.HealthBefore >= b.MaxHealth)} of {landed.Count}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Health at cast start over max: {Quantiles(landed.Where(b => b.HealthAtCast != null).Select(b => b.HealthAtCast!.Value / b.MaxHealth))}; at full {landed.Count(b => b.HealthAtCast >= b.MaxHealth)} of {landed.Count(b => b.HealthAtCast != null)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Absorbs before over max: {Quantiles(landed.Select(b => b.AbsorbBefore / b.MaxHealth))}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Warning seconds, the boss's begincast of the hit's ability ({busters.Count(b => b.WarningSeconds != null)} of {busters.Count}): {Quantiles(busters.Where(b => b.WarningSeconds != null).Select(b => b.WarningSeconds!.Value))}");
        text.AppendLine(CultureInfo.InvariantCulture, $"Deaths {busters.Count(b => b.Death)}");
        output.WriteLine(text.ToString());
        if (Environment.GetEnvironmentVariable("TANK_BUSTER_MEASURE_OUT") is { Length: > 0 } file) File.WriteAllText(file, text.ToString());
    }

    private static string Text(double? value) => value is { } number ? number.ToString("F2", CultureInfo.InvariantCulture) : "-";

    private static double Median(IEnumerable<double> values) => PatternGroup.Median([.. values]);

    private static string Quantiles(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        if (sorted.Count == 0) return "none";
        return string.Join(", ", new[] { 0.1, 0.25, 0.5, 0.75, 0.9 }.Select(q => $"p{q * 100:F0} {sorted[(int)Math.Min(sorted.Count - 1, q * sorted.Count)]:F2}"));
    }

    private static ResourceRead? ResourcesOf(JsonElement logEvent, int unit)
    {
        var side = Int(logEvent, "targetID") == unit ? "targetResources" : Int(logEvent, "sourceID") == unit ? "sourceResources" : null;
        if (side == null || !logEvent.TryGetProperty(side, out var read) || !read.TryGetProperty("hitPoints", out _)) return null;
        return new ResourceRead(Num(read, "hitPoints"), Num(read, "maxHitPoints"), Num(read, "absorb"));
    }

    private static int InstanceOf(JsonElement logEvent) => logEvent.TryGetProperty("sourceInstance", out var instance) ? instance.GetInt32() : 1;

    private static IEnumerable<BusterHit> Read(string fight, byte[] raw, List<PatternCast> casts, DamageSchool school)
    {
        using var document = JsonDocument.Parse(raw, new JsonDocumentOptions { MaxDepth = 256 });
        var rootElement = document.RootElement;
        var start = rootElement.GetProperty("fight").GetProperty("startTime").GetDouble();
        var actorList = rootElement.GetProperty("master_data").GetProperty("actors").EnumerateArray().ToList();
        var actors = actorList.ToDictionary(a => a.GetProperty("id").GetInt32(), a => a.GetProperty("name").GetString() ?? "");
        var heroes = actorList.Where(a => a.GetProperty("type").GetString() == "Player").ToDictionary(a => a.GetProperty("id").GetInt32(), a => a.GetProperty("subType").GetString() ?? "");
        var abilities = rootElement.GetProperty("master_data").GetProperty("abilities").EnumerateArray()
            .GroupBy(a => (long)a.GetProperty("gameID").GetDouble()).ToDictionary(g => g.Key, g => g.First().GetProperty("name").GetString() ?? "");
        var events = rootElement.GetProperty("events").EnumerateArray().ToList();
        var level = (int)Num(events.FirstOrDefault(e => Str(e, "type") == "dungeonstart"), "level");
        var players = heroes.Keys.ToHashSet();
        foreach (var cast in casts)
        {
            foreach (var hit in cast.Hits)
            {
                var at = start + hit.Seconds * SimTime.MillisecondsPerSecond;
                var index = -1;
                for (var i = 0; i < events.Count; i++)
                {
                    var candidate = events[i];
                    if (Str(candidate, "type") != "damage" || Int(candidate, "targetID") != hit.Target || Math.Abs(Num(candidate, "timestamp") - at) >= 1
                        || players.Contains(Int(candidate, "sourceID")) || (long)Num(candidate, "abilityGameID") == IncomingHitTerms.ThornsAbilityId) continue;
                    if (index < 0 || Num(candidate, "unmitigatedAmount") > Num(events[index], "unmitigatedAmount")) index = i;
                }
                if (index < 0) continue;
                var damage = events[index];
                var time = Num(damage, "timestamp");
                var source = Int(damage, "sourceID");
                var instance = InstanceOf(damage);
                var ability = (long)Num(damage, "abilityGameID");
                ResourceRead? before = null;
                for (var i = index - 1; i >= 0 && before == null; i--) before = ResourcesOf(events[i], hit.Target);
                double? castAt = null;
                for (var i = index - 1; i >= 0 && Num(events[i], "timestamp") > time - 10_000; i--)
                {
                    var candidate = events[i];
                    if (Str(candidate, "type") is not ("begincast" or "beginchannel") || Int(candidate, "sourceID") != source || InstanceOf(candidate) != instance
                        || (long)Num(candidate, "abilityGameID") != ability) continue;
                    castAt = Num(candidate, "timestamp");
                    break;
                }
                double? healthAtCast = null;
                if (castAt is { } castTime)
                {
                    for (var i = index - 1; i >= 0 && healthAtCast == null; i--)
                    {
                        if (Num(events[i], "timestamp") <= castTime) healthAtCast = ResourcesOf(events[i], hit.Target)?.Health;
                    }
                }
                var hitsOfCast = events.Count(e => Str(e, "type") == "damage" && Int(e, "targetID") == hit.Target && Int(e, "sourceID") == source
                    && (long)Num(e, "abilityGameID") == ability && Math.Abs(Num(e, "timestamp") - time) <= 3000);
                var death = events.Skip(index).TakeWhile(e => Num(e, "timestamp") <= time + 100).Any(e => Str(e, "type") == "death" && Int(e, "targetID") == hit.Target);
                var preset = IncomingHitTerms.CreatureHitOf((int)ability)?.CalculationPreset ?? "-";
                yield return new BusterHit(fight, level, heroes.GetValueOrDefault(hit.Target, "?"), actors.GetValueOrDefault(source, "?"), ability,
                    abilities.GetValueOrDefault(ability, "?"), school, preset, Int(damage, "hitType"), hit.Base, Num(damage, "unmitigatedAmount"),
                    Num(damage, "amount"), Num(damage, "absorbed"), ResourcesOf(damage, hit.Target)?.Absorb ?? 0, before?.Max ?? 1, before?.Health ?? 0, before?.Absorb ?? 0,
                    castAt is { } began ? (time - began) / SimTime.MillisecondsPerSecond : null, healthAtCast, hitsOfCast, death);
            }
        }
    }

    private static string Str(JsonElement logEvent, string property) =>
        logEvent.ValueKind == JsonValueKind.Object && logEvent.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private static double Num(JsonElement logEvent, string property) =>
        logEvent.ValueKind == JsonValueKind.Object && logEvent.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    private static int Int(JsonElement logEvent, string property) =>
        logEvent.ValueKind == JsonValueKind.Object && logEvent.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? (int)value.GetDouble() : -1;
}
