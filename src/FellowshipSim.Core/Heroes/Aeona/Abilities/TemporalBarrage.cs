namespace FellowshipSim.Core.Heroes.Aeona.Abilities;

public partial class TemporalBarrage : AeonaAbility
{
    public static readonly ProcKey ChronaCritKey = ProcKey.Of("aeona_temporal_barrage_chrona_crit");

    public event Action<SimulationContext>? Bolted;

    public event Action<PartyMember>? EmpoweredHeal;

    public Func<SimTime, bool> Empowered { get; set; } = _ => false;

    public double EmpoweredMultiplier { get; set; } = 1.0;

    public int CleaveTargets { get; set; }

    public double CleaveMultiplier { get; set; }

    public double CleaveChrona { get; set; }

    public TemporalBarrage(Aeona owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        TargetedOffensive = true;
        BaseCoefficient = tuned.DamageIntellectCoefficient;
        SetCooldown(AbilityCooldown, scalesWithHaste: true);
        SetChannel(tuned.AbilityChannelTime, tuned.AbilityChannelTick);
        ManaCost = tuned.AbilityCost;
        HealsAnAlly = true;
        Dealt += (ctx, _, dealt, _) => Aeona.Relay(ctx, this, dealt);
    }

    private readonly List<EnemyTarget> _cleaved = new();
    private bool _empowered;
    private bool _cleaveChosen;
    private double? _intellect;

    protected override double ScalingStat(SimTime now) => _intellect ?? base.ScalingStat(now);

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        var now = ctx.CurrentTime;
        _empowered = Empowered(now);
        _cleaveChosen = false;
        _intellect = Owner.PrimaryAttribute(now);
        TriggerCooldown(ctx);
        PayCosts(ctx);
        HealedAlly = Owner.CastMember;
        StruckEnemy = HealedAlly == null ? EnemyStruck(ctx, target) : null;
        OnChannelTick(ctx, target, 1.0);
    }

    public override void OnChannelBegin(SimulationContext ctx)
    {
        var milliseconds = Tuned.AbilityChannelTime * SimTime.MillisecondsPerSecond / (1.0 + Owner.GetHaste(ctx.CurrentTime));
        ChannelDuration = SimTime.FromMilliseconds((long)Math.Ceiling(milliseconds));
    }

    private EnemyTarget EnemyStruck(SimulationContext ctx, EnemyTarget target) =>
        ctx.Outcomes.ChooseTarget(DamageLogId, ctx.ActiveEnemies, ctx, preferred: target) is { IsSleeping: false } struck ? struck : target;

    public override void OnChannelTick(SimulationContext ctx, EnemyTarget target, double fraction)
    {
        if (StruckEnemy is { IsSleeping: false } primary)
        {
            GainChronaRollingCrit(ctx, ChronaCritKey, Tuned.ResourceGain, Tuned.ResourceGainCrit, primary);
            if (_empowered) Cleave(ctx, primary, fraction);
            DealReported(ctx, primary, _empowered ? fraction * EmpoweredMultiplier : fraction);
        }
        else if (HealedMember(ctx) is { } member)
        {
            GainChronaRollingCrit(ctx, ChronaCritKey, Tuned.ResourceGain, Tuned.ResourceGainCrit);
            Heal(ctx, member, Tuned.HealIntellectCoefficient * fraction * ScalingStat(ctx.CurrentTime) / Owner.PrimaryAttribute(ctx.CurrentTime));
            if (_empowered) EmpoweredHeal?.Invoke(member);
        }
        Bolted?.Invoke(ctx);
    }

    private void Cleave(SimulationContext ctx, EnemyTarget primary, double fraction)
    {
        if (!_cleaveChosen || Owner.FollowsLog) ChooseCleaved(ctx, primary);
        foreach (var enemy in _cleaved)
        {
            if (!enemy.IsSleeping) DealReported(ctx, enemy, fraction * CleaveMultiplier);
            Aeona.GainChrona(ctx, CleaveChrona, enemy);
        }
    }

    private void ChooseCleaved(SimulationContext ctx, EnemyTarget primary)
    {
        _cleaveChosen = true;
        _cleaved.Clear();
        foreach (var enemy in ctx.Outcomes.SelectTargets(DamageLogId, ctx.ActiveEnemiesExcept(primary), ctx))
        {
            if (_cleaved.Count >= CleaveTargets) return;
            if (enemy != primary) _cleaved.Add(enemy);
        }
    }

    private PartyMember? HealedMember(SimulationContext ctx)
    {
        if (Owner.FollowsLog && ctx.Outcomes.SelectMembers(Id, ctx.Party, 1, ctx) is [var logged, ..]) return logged;
        return Owner.CastMember ?? PartyTargets.LeastHealth(ctx);
    }
}
