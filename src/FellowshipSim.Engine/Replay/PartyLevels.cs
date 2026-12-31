using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

using static FellowshipSim.Engine.Replay.RawFightValue;

namespace FellowshipSim.Engine.Replay;

internal static class PartyLevels
{
    public static FightLevels Read(ReadOnlyMemory<byte> wholeFight, int simulatedPlayer, IReadOnlySet<int> excludedAuras)
    {
        var party = FightParty.Read(wholeFight);
        var members = party.Members.ToDictionary(m => m.ActorId, m => new MemberLevels(m.ActorId, m.Hero, m.ActorId == simulatedPlayer));
        var head = RawFightHead.Read(wholeFight.Span);
        var start = Num(head[RawFightFile.Fight][FellowshipLogsFields.StartTime]);
        var end = Num(head[RawFightFile.Fight][FellowshipLogsFields.EndTime]);
        var hits = PatternReader.Hits(wholeFight);
        var counted = hits.Select(h => new TimedTarget(h.Target, Math.Round(h.Time * SimTime.MillisecondsPerSecond))).ToHashSet();

        var windows = members.Keys.ToDictionary(k => k, _ => new List<TimeWindow>());
        var open = members.Keys.ToDictionary(k => k, _ => new Dictionary<int, double>());
        RawEvents.ForEach(wholeFight, head.EventsStart, (in RawEvent e) =>
        {
            if (e.TargetId is not { } target || !members.TryGetValue(target, out var member)) return;
            var amount = e.Amount.Token == System.Text.Json.JsonTokenType.Number && double.TryParse(e.Amount.Of(wholeFight.Span),
                System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : 0;
            var source = e.SourceId ?? -1;
            var ability = (int)e.AbilityGameId;
            switch (e.Type)
            {
                case RawEventType.Heal when amount > 0 && source != simulatedPlayer && members.ContainsKey(source):
                    if (source == target) member.OwnHeals += amount;
                    else member.PartyHeals += amount;
                    break;
                case RawEventType.Absorbed when amount > 0 && source != simulatedPlayer && members.ContainsKey(source) && e.AttackerId is { } attacker && !members.ContainsKey(attacker)
                    && counted.Contains(new TimedTarget(target, Math.Round(e.Timestamp))):
                    if (source == target) member.OwnAbsorbs += amount;
                    else member.PartyAbsorbs += amount;
                    break;
                case RawEventType.Death:
                    foreach (var (_, at) in open[target]) windows[target].Add(new TimeWindow(at, e.Timestamp));
                    open[target].Clear();
                    break;
                case RawEventType.ApplyBuff or RawEventType.ApplyBuffStack or RawEventType.RefreshBuff when excludedAuras.Contains(ability):
                    open[target].TryAdd(ability, e.Timestamp);
                    break;
                case RawEventType.RemoveBuff when open[target].Remove(ability, out var from):
                    windows[target].Add(new TimeWindow(from, e.Timestamp));
                    break;
            }
        });
        foreach (var (id, auras) in open) foreach (var (_, at) in auras) windows[id].Add(new TimeWindow(at, end));
        var merged = windows.ToDictionary(w => w.Key, w => Merge(w.Value));
        var next = members.Keys.ToDictionary(k => k, _ => 0);

        foreach (var hit in hits)
        {
            if (!members.TryGetValue(hit.Target, out var member)) continue;
            var damageClass = (int)hit.Class;
            member.BeforeAbsorbs += hit.BeforeAbsorbs;
            member.HitCount++;
            var milliseconds = hit.Time * SimTime.MillisecondsPerSecond;
            var own = merged[hit.Target];
            var at = next[hit.Target];
            while (at < own.Count && own[at].End < milliseconds) at++;
            next[hit.Target] = at;
            if (!(at < own.Count && own[at].Start <= milliseconds))
            {
                member.UnmitigatedOutside[damageClass] += hit.Counted;
                member.BeforeAbsorbsOutside[damageClass] += hit.BeforeAbsorbs;
                if (!hit.Avoided) member.LandedOutside[damageClass]++;
            }
        }
        return new FightLevels([.. members.Values], (end - start) / SimTime.MillisecondsPerSecond);
    }

    private static List<TimeWindow> Merge(List<TimeWindow> windows)
    {
        var merged = new List<TimeWindow>();
        foreach (var window in windows.OrderBy(w => w.Start))
        {
            if (merged.Count > 0 && window.Start <= merged[^1].End) merged[^1] = new TimeWindow(merged[^1].Start, Math.Max(merged[^1].End, window.End));
            else merged.Add(window);
        }
        return merged;
    }

    private readonly record struct TimedTarget(int Target, double Milliseconds);
}
