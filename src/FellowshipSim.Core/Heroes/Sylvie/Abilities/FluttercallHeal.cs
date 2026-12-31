using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Heroes.Sylvie.Abilities;

public partial class FluttercallHeal : SylvieAbility
{
    public const int HealEffectId = 1445;

    public static readonly double AssignedSeconds = 1_000_000;

    private readonly record struct AssignedFlutterfly(PartyMember Member, PeriodicEffect Ticks, SimTime Since);

    public static readonly AuraDef Assigned = AuraDef.Effect(AbilityName, HealEffectId);

    private readonly List<AssignedFlutterfly> _assigned = new();

    public bool Overcharged { get; set; }

    public int OverchargedTargets { get; set; }

    public FastStart? FastStart { get; set; }

    public List<Func<PartyMember, SimTime, double>> HealMultipliers { get; } = new();

    public FluttercallHeal(Sylvie owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        CastTime = SimTime.FromSeconds(AbilityCastTime);
        ManaCost = Tunings.Of<Tuning>().AbilityCost;
        TargetKind = AbilityTargetKind.LivingMember;
        HealLogId = LogIds.Effect(HealEffectId);
        owner.MemberDied += Release;
    }

    protected override bool CanCast(SimulationContext ctx, bool explain, out CastRefusal refusal) =>
        HasAvailable(ctx, 1, this, explain, out refusal) && base.CanCast(ctx, explain, out refusal);

    internal bool HasAvailable(SimulationContext ctx, int count, Ability ability, bool explain, out CastRefusal refusal)
    {
        var available = Available(ctx.CurrentTime);
        refusal = available >= count ? default
            : new(CastRefusalKind.Requirement, explain ? $"{ability.Name} needs {count} available Pink Flutterflies (have {available})" : null);
        return available >= count;
    }

    public int Available(SimTime now)
    {
        _beckoned.RemoveAll(b => b.Until <= now);
        return Math.Max(0, Sylvie.PinkFlutterflies - _beckoned.Count);
    }

    public override double ManaCostNow(SimTime now) =>
        base.ManaCostNow(now) * (Overcharged ? SynchronizedFlutteringManaMultiplier : 1.0);

    public double SynchronizedFlutteringManaMultiplier { get; set; } = 1.0;

    public int AssignedCount => _assigned.Count;

    public bool HasFlutterfly(PartyMember member)
    {
        foreach (var flutterfly in _assigned) if (ReferenceEquals(flutterfly.Member, member)) return true;
        return false;
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        PayMana(ctx);
        if (Overcharged)
        {
            var most = Math.Min(OverchargedTargets, Sylvie.PinkFlutterflies);
            var members = ctx.Party.Where(member => !member.Health.IsDead).Take(most).ToList();
            if (!Acquire(ctx, members.Count, healed: null)) return;
            foreach (var member in members) Send(ctx, member);
        }
        else Assign(ctx, CastTargetMember(ctx));
    }

    public void Assign(SimulationContext ctx, PartyMember member)
    {
        if (Acquire(ctx, 1, member)) Send(ctx, member);
    }

    private void Send(SimulationContext ctx, PartyMember member)
    {
        CallAwayFrom(ctx, member);

        var fast = FastStart;
        var ticks = PeriodicEffect.BeginHasted(ctx, Owner, Name, AssignedSeconds, fast?.Period ?? BasePeriod, tickOnStart: false,
            partialFinalTick: false, onTick: (c, _) => Tick(c, member), tickHaste: GamePeriodicEffects.HasteByEffect[HealEffectId]);
        if (fast is { } fastStart) ctx.ScheduleTimer(SimTime.FromSeconds(fastStart.Seconds), _ => { if (ticks.IsActive) ticks.ChangePeriod(BasePeriod); }, "Flutterswift ends");
        _assigned.Add(new(member, ticks, ctx.CurrentTime));
        member.Actor.Auras.Apply(Assigned, ctx.CurrentTime);
    }

    public void Beckon(SimulationContext ctx, PartyMember member, int count, double heldSeconds)
    {
        if (!Acquire(ctx, count, healed: null)) return;
        for (var i = 0; i < count; i++) _beckoned.Add(new(member, ctx.CurrentTime + SimTime.FromSeconds(heldSeconds)));
    }

    private readonly record struct BeckonedFlutterfly(PartyMember Member, SimTime Until);

    private readonly List<BeckonedFlutterfly> _beckoned = new();

    private bool Acquire(SimulationContext ctx, int count, PartyMember? healed)
    {
        var available = Available(ctx.CurrentTime);
        if (available < count) return false;
        for (var i = available - _assigned.Count; i < count; i++) CallAway(ctx, FirstToLeave(healed));
        return true;
    }

    private int FirstToLeave(PartyMember? healed)
    {
        var index = 0;
        for (var i = 1; i < _assigned.Count; i++)
            if (HealthShareUnlessHealed(i, healed) > HealthShareUnlessHealed(index, healed)) index = i;
        return index;
    }

    private double HealthShareUnlessHealed(int index, PartyMember? healed) =>
        ReferenceEquals(_assigned[index].Member, healed) ? -1.0 : _assigned[index].Member.Health.Share;

    private void CallAwayFrom(SimulationContext ctx, PartyMember member)
    {
        var index = _assigned.FindIndex(a => ReferenceEquals(a.Member, member));
        if (index >= 0) CallAway(ctx, index);
    }

    private void Release(SimulationContext ctx, PartyMember member)
    {
        CallAwayFrom(ctx, member);
        _beckoned.RemoveAll(b => ReferenceEquals(b.Member, member));
    }

    private void CallAway(SimulationContext ctx, int index)
    {
        var (member, ticks, _) = _assigned[index];
        _assigned.RemoveAt(index);
        ticks.Stop(ctx);
        member.Actor.Auras.Remove(Assigned, ctx.CurrentTime);
    }

    private double BasePeriod => Tuned.HotTickPeriod;

    private void Tick(SimulationContext ctx, PartyMember member)
    {
        var factor = 1.0;
        for (var i = 0; i < HealMultipliers.Count; i++) factor *= HealMultipliers[i](member, ctx.CurrentTime);
        FlutterflyHeal(ctx, member, Tuned.HotIntellectCoefficientPerTick * factor, periodic: true, HealLogId);
    }

    internal void ResetState()
    {
        _assigned.Clear();
        _beckoned.Clear();
    }
}
