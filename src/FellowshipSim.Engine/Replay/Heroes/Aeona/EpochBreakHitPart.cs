using FellowshipSim.Core.Heroes.Aeona.Abilities;

namespace FellowshipSim.Engine.Replay.Heroes.Aeona;

internal sealed class EpochBreakHitPart(ReplayScript script) : IHeroHitPart
{
    private static readonly int PauseLogId = LogIds.Effect(EpochBreak.MemberEffectId);

    private readonly List<TimeWindow> _pausedSpans = PausedSpans(script);

    public bool HealthPaused(double time) => _pausedSpans.Exists(span => time >= span.Start && time <= span.End);

    private static List<TimeWindow> PausedSpans(ReplayScript script)
    {
        var events = script.Observations.Auras.Where(a => a.AbilityId == PauseLogId && a.Target.Id == script.Player.Id).OrderBy(a => a.Time).ToList();
        var spans = new List<TimeWindow>();
        for (var i = 0; i < events.Count; i++)
        {
            if (!events[i].IsGain) continue;
            var end = events.Skip(i + 1).FirstOrDefault(a => a.IsLoss);
            spans.Add(new TimeWindow(events[i].Time, end?.Time ?? events[i].Time + EpochBreak.AbilityDuration));
        }
        return spans;
    }
}
