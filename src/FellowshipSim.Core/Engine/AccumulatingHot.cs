namespace FellowshipSim.Core.Engine;

public sealed class AccumulatingHot(Hero hero, string name, double durationSeconds, double periodSeconds, TickHaste tickHaste,
    Action<SimulationContext, PartyMember, double> heal)
{
    private sealed class Pool
    {
        public SimTime End;
        public double PerTick;
        public PeriodicEffect? Effect;
    }

    private readonly Dictionary<PartyMember, Pool> _pools = new(ReferenceEqualityComparer.Instance);
    private SimulationContext? _fight;

    public void Add(SimulationContext ctx, PartyMember member, double amount)
    {
        if (amount <= 0.0 || durationSeconds <= 0.0 || member.Health.IsDead) return;
        if (_fight != ctx)
        {
            _pools.Clear();
            _fight = ctx;
        }
        var now = ctx.CurrentTime;
        var ticksPerDuration = durationSeconds / periodSeconds;
        var end = now + SimTime.FromSeconds(durationSeconds);
        if (_pools.TryGetValue(member, out var running))
        {
            var left = Math.Max(0.0, (running.End - now).TotalSeconds) / periodSeconds * running.PerTick;
            if (running.Effect is { } effect && effect.Refresh(ctx, durationSeconds))
            {
                running.PerTick = (amount + left) / ticksPerDuration;
                running.End = end;
                return;
            }
        }
        var pool = new Pool { End = end, PerTick = amount / ticksPerDuration };
        _pools[member] = pool;
        pool.Effect = PeriodicEffect.BeginHasted(ctx, hero, name, durationSeconds, periodSeconds, tickOnStart: false, partialFinalTick: true,
            onTick: (c, fraction) =>
            {
                if (member.Health.IsDead) pool.Effect?.Stop(c);
                else heal(c, member, pool.PerTick * fraction);
            }, tickHaste: tickHaste);
    }
}
