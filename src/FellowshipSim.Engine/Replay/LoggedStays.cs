namespace FellowshipSim.Engine.Replay;

public sealed class LoggedStays
{
    private readonly Dictionary<UnitRef, List<Stay>> _stays;
    private readonly double _tolerance;

    private readonly record struct Stay(double FirstHit, double LastHit);

    public LoggedStays(ReplayScript script, int damageLogId, double periodSeconds, ReplayOptions options)
    {
        _tolerance = options.AuraToleranceSeconds;
        _stays = script.Observations.Damage.Where(d => d.AbilityId == damageLogId)
            .GroupBy(d => d.Target)
            .ToDictionary(g => g.Key, g => Stays(g.Select(d => d.Time).Order(), periodSeconds + _tolerance));
    }

    public List<EnemyTarget> Inside(IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx)
    {
        var now = ctx.CurrentTime.TotalSeconds;
        return candidates.Where(e => _stays.TryGetValue(new UnitRef(e.Id, e.InstanceId), out var stays) && stays.Any(s => Covers(s, now))).ToList();
    }

    private bool Covers(Stay stay, double now) => stay.FirstHit <= now + _tolerance && stay.LastHit >= now - _tolerance;

    private static List<Stay> Stays(IEnumerable<double> hits, double longestGap)
    {
        var stays = new List<Stay>();
        foreach (var hit in hits)
        {
            if (stays.Count > 0 && hit - stays[^1].LastHit <= longestGap) stays[^1] = stays[^1] with { LastHit = hit };
            else stays.Add(new Stay(hit, hit));
        }
        return stays;
    }
}
