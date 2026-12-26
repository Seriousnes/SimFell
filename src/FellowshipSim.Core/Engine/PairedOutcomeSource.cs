namespace FellowshipSim.Core.Engine;

public sealed class PairedOutcomeSource() : RandomOutcomeSource(new SimulationRng())
{
    private const int KindShift = 56;

    private readonly Dictionary<long, Stream> _streams = new();
    private ulong _seed;
    private int _fight;

    public void Begin(SimulationContext ctx, int seed)
    {
        _seed = SimulationRng.SeedHash(seed);
        _fight++;
        ctx.Outcomes = this;
        ctx.PatternRng = Of(RollKind.Pattern, 0).Rng;
    }

    protected override SimulationRng Rolls(RollKind kind, long id) => Of(kind, id).Rng;

    protected override SimulationRng PartyRolls(RollKind kind, long id, SimulationContext ctx) => Of(kind, id).Rng;

    public override bool RollProc(ProcKey procKey, double chance, SimulationContext ctx, EnemyTarget? target = null)
    {
        if (chance <= 0) return false;
        if (chance >= 1) return true;
        var stream = Of(RollKind.Proc, procKey.StreamId);
        stream.ProcAfter ??= Exponential(stream.Rng);
        stream.ProcAfter += Math.Log(1.0 - chance);
        if (stream.ProcAfter > 0) return false;
        stream.ProcAfter = null;
        return true;
    }

    private static double Exponential(SimulationRng rng) => -Math.Log(1.0 - rng.NextDouble());

    private Stream Of(RollKind kind, long id)
    {
        var key = ((long)kind << KindShift) ^ id;
        if (!_streams.TryGetValue(key, out var stream)) _streams[key] = stream = new Stream();
        if (stream.Fight == _fight) return stream;
        stream.Fight = _fight;
        stream.ProcAfter = null;
        stream.Rng.Seed(SimulationRng.StreamHash(_seed, (ulong)key));
        return stream;
    }

    private sealed class Stream
    {
        public SimulationRng Rng { get; } = new();
        public int Fight { get; set; }
        public double? ProcAfter { get; set; }
    }
}
