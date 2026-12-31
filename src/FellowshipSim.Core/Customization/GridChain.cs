namespace FellowshipSim.Core.Customization;

public sealed class GridChain
{
    private readonly Action<SimulationContext, double> _run;
    private readonly string _name;
    private SimulationContext? _started;

    public GridChain(Hero hero, double periodSeconds, Action<SimulationContext, double> run, string name)
    {
        Period = periodSeconds;
        _run = run;
        _name = name;
        hero.FightBegun += _ => _started = null;
    }

    public double Period { get; internal set; }

    public void Start(SimulationContext ctx)
    {
        if (ReferenceEquals(_started, ctx)) return;
        _started = ctx;
        var period = SimTime.FromSeconds(Period).Milliseconds;
        var now = ctx.CurrentTime.Milliseconds;
        var window = now / period * period;
        _run(ctx, (now - window) / SimTime.MillisecondsPerSecond);
        ctx.ScheduleAt(SimTime.FromMilliseconds(window + period), c => Run(c, ctx), _name);
    }

    private void Run(SimulationContext ctx, SimulationContext fight)
    {
        if (!ReferenceEquals(_started, fight)) return;
        _run(ctx, 0.0);
        ctx.ScheduleAt(ctx.CurrentTime + SimTime.FromSeconds(Period), x => Run(x, fight), _name);
    }
}
