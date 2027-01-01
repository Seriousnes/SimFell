using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Core.Heroes.Aeona;

public sealed partial class DeferredFate(Aeona owner)
{
    public const int AuraEffectId = 2739;
    public const int StaggerEffectId = 2696;

    public const double StaggerShare = 0.3;

    public const double TickSeconds = 3.0;

    public const int Buckets = 5;

    public const double MaxHealthShare = 0.6;

    public sealed partial class Tuning : RecordTuning;

    public Tuning Tuned { get; } = owner.Tunings.Of<Tuning>();

    public static int StaggerLogId => LogIds.Effect(StaggerEffectId);

    public static readonly AuraDef Aura = AuraDef.Effect("Aura of Deferred Fate", AuraEffectId);

    private static readonly DeathCause StaggerCause = new(TallyName.Of(Aura.Name), StaggerLogId);

    public Func<PartyMember, SimTime, double?> ShareOverride { get; set; } = (_, _) => null;

    public event Action<SimulationContext, PartyMember, double>? Staggered;

    public event Action<SimulationContext, PartyMember, double>? Ticked;

    private sealed class Pool(int buckets, SimTime period)
    {
        public readonly double[] Buckets = new double[buckets];
        public SimTime Left = period;
        public SimTime Due;
        public ScheduledEvent Next;
        public bool Running;
    }

    private readonly Dictionary<PartyMember, Pool> _pools = new();
    private SimulationContext? _fight;

    public void Begin(SimulationContext ctx)
    {
        if (!ReferenceEquals(_fight, ctx)) _bound.Clear();
        _fight = ctx;
        _pools.Clear();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Period.Milliseconds);
        if (Tuned.Buckets <= 0) return;
        foreach (var member in ctx.Party)
        {
            _pools[member] = new Pool(Tuned.Buckets, Period);
            member.Actor.Auras.Apply(Aura, ctx.CurrentTime);
            if (!_bound.Add(member)) continue;
            member.HitReductions += (m, amount, c) => c == _fight ? Stagger(c, m, amount) : 0.0;
        }
    }

    private readonly HashSet<PartyMember> _bound = new(ReferenceEqualityComparer.Instance);

    public void Reset() => _pools.Clear();

    public void EmptyAtDeath(SimulationContext ctx, PartyMember member)
    {
        if (_pools.TryGetValue(member, out var pool)) Empty(pool, ctx.CurrentTime);
    }

    public double StaggerOf(PartyMember member) => _pools.TryGetValue(member, out var pool) ? Held(pool) : 0.0;

    private static double Held(Pool pool)
    {
        var sum = 0.0;
        foreach (var bucket in pool.Buckets) sum += bucket;
        return sum;
    }

    private SimTime Period => SimTime.FromSeconds(Tuned.TickSeconds);

    private void Pause(Pool pool, SimTime now)
    {
        if (!pool.Running) return;
        pool.Next.Cancel();
        pool.Left = pool.Due > now ? pool.Due - now : Period;
        pool.Running = false;
    }

    private void Empty(Pool pool, SimTime now)
    {
        Array.Clear(pool.Buckets);
        Pause(pool, now);
    }

    private void Run(SimulationContext ctx, PartyMember member, Pool pool)
    {
        if (pool.Running) return;
        pool.Running = true;
        pool.Due = ctx.CurrentTime + pool.Left;
        pool.Next = ctx.ScheduleAt(pool.Due, c => Tick(c, member, pool), "Stagger");
    }

    private double Stagger(SimulationContext ctx, PartyMember member, double amount)
    {
        if (amount <= 0 || !_pools.TryGetValue(member, out var pool)) return 0.0;
        var share = ShareOverride(member, ctx.CurrentTime) ?? Tuned.StaggerShare;
        var part = amount * share;
        Add(ctx, member, pool, Math.Min(part, Math.Max(0.0, Tuned.MaxHealthShare * member.Health.Max - Held(pool))));
        Staggered?.Invoke(ctx, member, part);
        member.AddStaggered(part);
        return part;
    }

    public void Add(SimulationContext ctx, PartyMember member, double amount)
    {
        if (amount <= 0 || !_pools.TryGetValue(member, out var pool)) return;
        Add(ctx, member, pool, Math.Min(amount, Math.Max(0.0, Tuned.MaxHealthShare * member.Health.Max - Held(pool))));
    }

    private void Add(SimulationContext ctx, PartyMember member, Pool pool, double amount)
    {
        if (amount <= 0) return;
        Run(ctx, member, pool);
        var fraction = (pool.Due - ctx.CurrentTime).TotalSeconds / Period.TotalSeconds;
        var shares = pool.Buckets.Length - 1 + fraction;
        if (shares <= 0)
        {
            pool.Buckets[0] += amount;
            return;
        }
        pool.Buckets[0] += amount * fraction / shares;
        for (var i = 1; i < pool.Buckets.Length; i++) pool.Buckets[i] += amount / shares;
    }

    private void Tick(SimulationContext ctx, PartyMember member, Pool pool)
    {
        if (ctx != _fight) return;
        if (member.Health.IsDead)
        {
            Empty(pool, ctx.CurrentTime);
            return;
        }
        pool.Running = false;
        pool.Left = Period;
        var amount = pool.Buckets[0];
        Array.Copy(pool.Buckets, 1, pool.Buckets, 0, pool.Buckets.Length - 1);
        pool.Buckets[^1] = 0.0;
        if (amount > 0)
        {
            Ticked?.Invoke(ctx, member, amount);
            member.TakeSelfDamage(amount, StaggerCause, ctx);
        }
        if (Held(pool) > 0) Run(ctx, member, pool);
    }

    public double Cleanse(PartyMember member, double amount)
    {
        if (amount <= 0 || !_pools.TryGetValue(member, out var pool)) return 0.0;
        var held = Held(pool);
        if (held <= 0) return 0.0;
        if (amount >= held)
        {
            Empty(pool, _fight!.CurrentTime);
            return held;
        }
        var keep = (held - amount) / held;
        for (var i = 0; i < pool.Buckets.Length; i++) pool.Buckets[i] *= keep;
        return amount;
    }
}
