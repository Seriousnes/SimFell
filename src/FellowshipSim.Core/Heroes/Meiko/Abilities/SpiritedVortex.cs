namespace FellowshipSim.Core.Heroes.Meiko.Abilities;

public partial class SpiritedVortex : MeikoFinisher
{
    public const int BuffEffectId = 1570;

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect("Spirited Vortex", BuffEffectId, t.Of<Tuning>().AbilityDuration,
        modifiers: StatModifier.Add(StatType.DodgeChance, t.Of<Tuning>().DodgeChanceIncrease)));

    public const int EnfeebledEffectId = 2487;

    public static readonly AuraDef Enfeebled = AuraDef.Tuned(t => AuraDef.Effect("Enfeebled", EnfeebledEffectId, t.Of<Tuning>().EnfeebleDuration,
        modifiers: StatModifier.More(StatType.DamageScale, t.Of<Tuning>().EnfeebleTargetDamageScaleMultiplier)));

    public static readonly AuraDef EnhancedDodge = AuraDef.Tuned(t => AuraDef.Internal("Spirited Vortex: Enhanced Dodge", t.Of<Tuning>().AbilityDuration));

    public const double FirstHitSeconds = 0.5;

    public const double SecondsAfterBuff = 0.1;

    public bool IsHeldAt(SimTime time) =>
        Meiko.HasCombo(First, Second) || _castAt is { } cast && time >= cast && time <= cast + SimTime.FromSeconds(Tuned.FirstHitSeconds);

    public void Reset()
    {
        _castAt = null;
        _vortex = null;
    }

    public double NextDodgeScale { get; set; } = 1.0;

    private PeriodicEffect? _vortex;
    private EnemyTarget? _vortexTarget;
    private SimTime _vortexStart;
    private double _vortexPeriod;
    private int _ticksBeforeRefresh;
    private double _vortexMultiplier = 1.0;
    private SimTime? _castAt;
    private readonly AuraDef _enhancedDodge;

    public SpiritedVortex(Meiko owner) : base(owner, AbilityId, AbilityName, AbilityCategory, Technique.Palm, Technique.Fist)
    {
        var tuned = Tunings.Of<Tuning>();
        BaseCoefficient = tuned.AgilityCoefficient;
        AoeTargetThreshold = tuned.TargetCountDamageScalingThreshold;
        _enhancedDodge = Tunings.Aura(EnhancedDodge);
        Hit += Enfeeble;
        owner.Auras.OnRemoved += (aura, _) =>
        {
            if (aura.Id == Buff.Id && _vortex is { IsActive: true } && owner.SimContext is { } ctx) ctx.Schedule(SimTime.FromSeconds(Tuned.SecondsAfterBuff), EndWithoutBuff, Name);
        };
    }

    private void EndWithoutBuff(SimulationContext ctx)
    {
        if (!Owner.Auras.HasAura(Buff, ctx.CurrentTime)) _vortex?.Stop(ctx);
    }

    private AuraDef EnhancedDodgeAt(double scale) =>
        _enhancedDodge.WithModifiers(StatModifier.Add(StatType.DodgeChance, Tuned.DodgeChanceIncrease * (scale - 1.0)));

    private static void Enfeeble(in DamageContext hit) => hit.Target?.Auras.Apply(Enfeebled, hit.Timestamp);

    protected override void Finish(SimulationContext ctx, EnemyTarget target)
    {
        Meiko.RaiseFinished(ctx, this, target);
        Strike(ctx, target);
    }

    protected override void Strike(SimulationContext ctx, EnemyTarget target)
    {
        _castAt = ctx.CurrentTime;
        Activate(ctx, target, CastDamageMultiplier);
    }

    public void Activate(SimulationContext ctx, EnemyTarget target, double damageMultiplier = 1.0)
    {
        _vortex?.Stop(ctx);
        _vortex = null;
        _vortexTarget = target;
        _vortexMultiplier = damageMultiplier;
        _vortexStart = ctx.CurrentTime;
        _vortexPeriod = Tuned.AbilityPeriod / (1.0 + Owner.GetHaste(ctx.CurrentTime));
        _ticksBeforeRefresh = 0;
        Owner.Auras.Apply(Buff, ctx.CurrentTime);
        if (NextDodgeScale != 1.0) Owner.Auras.Apply(EnhancedDodgeAt(NextDodgeScale), ctx.CurrentTime);
        else Owner.Auras.Remove(EnhancedDodge, ctx.CurrentTime);
        NextDodgeScale = 1.0;
        ctx.Schedule(SimTime.Zero, StartTicks, Name);
    }

    public void ActivateOrRefresh(SimulationContext ctx, EnemyTarget target)
    {
        var now = ctx.CurrentTime;
        if (_vortex is not { } vortex || !Owner.Auras.HasAura(Buff, now))
        {
            Activate(ctx, target);
            return;
        }
        Owner.Auras.Apply(Buff, now);
        if (Owner.Auras.Get(EnhancedDodge, now) is { } enhanced) Owner.Auras.Apply(enhanced.Def, now);
        ctx.Schedule(SimTime.Zero, c =>
        {
            if (_vortex != vortex) return;
            _ticksBeforeRefresh += vortex.TicksFired;
            StartTicks(c);
        }, Name);
    }

    private void StartTicks(SimulationContext ctx)
    {
        _vortex?.Stop(ctx);
        var elapsed = (ctx.CurrentTime - _vortexStart).TotalSeconds;
        var untilNext = Math.Max(0.0, _ticksBeforeRefresh * _vortexPeriod - elapsed);
        var lastTick = (int)Math.Floor((elapsed + Tuned.AbilityDuration + Tuned.SecondsAfterBuff + Tolerance.Rounding) / _vortexPeriod);
        var isWholePeriod = untilNext >= _vortexPeriod;
        _vortex = PeriodicEffect.Begin(ctx, Name, (lastTick - _ticksBeforeRefresh) * _vortexPeriod + untilNext, _vortexPeriod,
            tickOnStart: !isWholePeriod, partialFinalTick: false,
            onTick: (c, _) => DealAoeDamage(c, c.ActiveEnemies.Count == 0 && _vortexTarget is { IsSleeping: false } target ? [target] : c.ActiveEnemies, _vortexMultiplier),
            tickDelaySeconds: isWholePeriod ? 0.0 : untilNext, damageLogId: DamageLogId);
    }
}
