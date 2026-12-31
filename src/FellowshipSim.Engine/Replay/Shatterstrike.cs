using FellowshipSim.Core.Dungeons;

namespace FellowshipSim.Engine.Replay;

internal static class Shatterstrike
{
    public const int AbilityId = 756;

    public const int FrozenTargetEffectId = 922;

    public const int UnfrozenTargetEffectId = 924;

    public const int FrozenEffectId = 920;

    public static bool Lands(CreatureAbilityHit hit, bool frozenTarget) =>
        hit.EffectId != (frozenTarget ? UnfrozenTargetEffectId : FrozenTargetEffectId);

    public static IReadOnlyList<TimeWindow> FrozenSpans(ReplayScript script)
    {
        var logId = LogIds.Effect(FrozenEffectId);
        var events = script.Commands
            .Where(c => c.Kind == CommandKind.ExternalAura && c.AbilityId == logId && c.Target?.Id == script.Player.Id)
            .OrderBy(c => c.Time).ToList();
        var spans = new List<TimeWindow>();
        if (events.Count > 0 && IsLoss(events[0])) spans.Add(new TimeWindow(double.NegativeInfinity, events[0].Time));
        for (var i = 0; i < events.Count; i++)
        {
            if (IsLoss(events[i])) continue;
            var end = i + 1 < events.Count ? events[i + 1].Time : events[i].Time + FrozenSeconds;
            spans.Add(new TimeWindow(events[i].Time, end));
        }
        return spans;
    }

    private static readonly double FrozenSeconds = AncientKorosGameCreature.Abilities.Single(s => s.AbilityId == AbilityId)
        .Applies.Single(e => e.Id == FrozenEffectId).Duration!.Value;

    private static bool IsLoss(ReplayCommand command) => command.AuraEventType is LogAuraType.RemoveBuff or LogAuraType.RemoveDebuff;
}
