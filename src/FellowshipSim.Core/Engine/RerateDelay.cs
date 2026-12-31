namespace FellowshipSim.Core.Engine;

public sealed class RerateDelay
{
    private readonly TickHaste _haste;
    private long? _pendingFrame;

    public RerateDelay(SimulationContext ctx, TickHaste haste)
    {
        _haste = haste;
        if (!ctx.InFrameTimers) _pendingFrame = FrameAt(ctx.EffectStart);
    }

    public double SecondsAt(SimulationContext ctx)
    {
        if (!_haste.HasFlag(TickHaste.Delay) || ctx.InFrameTimers) return 0.0;
        var frame = FrameAt(ctx.CurrentTime);
        if (frame == _pendingFrame) return 0.0;
        _pendingFrame = frame;
        return PeriodicEffect.ServerFrameSeconds;
    }

    private static long FrameAt(SimTime now) => (long)Math.Floor(now.TotalSeconds / PeriodicEffect.ServerFrameSeconds + Tolerance.Rounding);
}
