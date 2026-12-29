namespace FellowshipSim.Core.Heroes.Xavian.Abilities;

public sealed class PeriodicValue(double periodSeconds, double durationSeconds)
{
    private SimTime _end;

    public double PerTick { get; private set; }

    public PeriodicEffect? Effect { get; set; }

    public void Start(double added, SimTime now)
    {
        _end = now + SimTime.FromSeconds(durationSeconds);
        PerTick = added / TicksFrom(durationSeconds);
    }

    public bool AddTo(SimulationContext ctx, double added)
    {
        if (Effect is not { } effect) return false;
        var now = ctx.CurrentTime;
        var timer = effect.PeriodTimer is { IsActive: true } running ? running : null;
        var untilTick = timer == null ? 0.0 : Math.Max(0.0, (timer.DueTime - now).TotalSeconds);
        var sinceTick = (now - effect.LastTickTime).TotalSeconds;
        var ticksLeft = TicksLeft((_end - now).TotalSeconds, untilTick, sinceTick);
        if (!effect.Refresh(ctx, durationSeconds)) return false;
        PerTick = (ticksLeft * PerTick + added) / TicksFrom(durationSeconds - untilTick);
        _end = now + SimTime.FromSeconds(durationSeconds);
        return true;
    }

    private double TicksFrom(double seconds) => Math.Floor(durationSeconds / periodSeconds) + seconds % periodSeconds / periodSeconds;

    private double TicksLeft(double remaining, double untilTick, double sinceTick)
    {
        var whole = Math.Ceiling(Math.Max(0.0, remaining - untilTick) / periodSeconds);
        var part = remaining >= untilTick ? (remaining - untilTick) % periodSeconds / periodSeconds : (sinceTick + remaining) / periodSeconds;
        return whole + part + (part == 0.0 ? 1.0 : 0.0);
    }
}
