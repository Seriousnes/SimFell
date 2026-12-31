using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Heroes.Ardeos.Abilities;

public abstract class DamageOverTime : Ability
{
    private const int MaxDebuffStacks = 99;

    protected DamageOverTime(Ardeos owner, int effectId, string name, double periodSeconds, double durationSeconds, DotStacking stacking)
        : base(owner, LogIds.Effect(effectId), name)
    {
        BasePeriod = periodSeconds;
        Duration = durationSeconds;
        Stacking = stacking;
        TickHaste = GamePeriodicEffects.HasteByEffect[effectId];
        Debuff = DebuffOf(effectId);
        AplName = AuraSlots.NameOfAura(name);
        owner.AddDot(this);
    }

    public AuraName AplName { get; }

    public double BasePeriod { get; }

    public double Duration { get; set; }

    public DotStacking Stacking { get; }

    public double RefreshCarryoverFraction { get; protected set; }

    public TickHaste TickHaste { get; private set; }

    public double BaseTicks => Duration / BasePeriod;

    public int MaxStacks { get; protected set; } = 1;

    public double CindersPerTick { get; protected set; }

    public double CinderChance { get; protected set; } = 1.0;

    public int CinderRollsPerTick { get; set; } = 1;

    public bool PartialFinalTick { get; protected set; } = true;

    public int StacksPerTick { get; protected set; }

    public AuraDef Debuff { get; private set; }

    public List<Func<SimulationContext, DotInstance, double>> TickCritChanceBonuses { get; } = new();

    public event Action<SimulationContext, DotInstance, double>? Ticked;

    private Ardeos Ardeos => (Ardeos)Owner;

    public virtual double StackMultiplier(DotInstance dot) => 1.0;

    public virtual double TickDamage(SimulationContext ctx, DotInstance dot) =>
        Stacking == DotStacking.Accumulate ? dot.TickAmount : BaseDamage(ctx, dot.Target, StackMultiplier(dot));

    public double DamagePerSecond(SimulationContext ctx, DotInstance dot) =>
        TickDamage(ctx, dot) * Ardeos.Dots.Rate(this, ctx.CurrentTime) / BasePeriod;

    protected void UseEffect(int effectId)
    {
        DamageLogId = LogIds.Effect(effectId);
        TickHaste = GamePeriodicEffects.HasteByEffect[effectId];
        Debuff = DebuffOf(effectId);
    }

    private AuraDef DebuffOf(int effectId) => AuraDef.Effect(Name, effectId, maxStacks: MaxDebuffStacks);

    internal void Tick(SimulationContext ctx, DotInstance dot, double fraction)
    {
        var now = ctx.CurrentTime;
        var target = dot.Target;
        if (CindersPerTick > 0) RollForCinders(ctx, target);
        var extraCrit = 0.0;
        foreach (var bonus in TickCritChanceBonuses) extraCrit += bonus(ctx, dot);
        if (Stacking == DotStacking.Accumulate)
        {
            var amount = dot.TickAmount * fraction;
            var critChance = CritChanceBonus + extraCrit;
            var critMultiplier = CritMultiplierAt(now);
            ctx.ApplyDamage(Owner, target, DamageLogId, TallyName, critChance > 0, _ => new SimulationContext.HitNumbers(amount, critChance, critMultiplier));
        }
        else
        {
            DealDamage(ctx, target, damageMultiplier: fraction * StackMultiplier(dot), extraCritChance: extraCrit);
        }
        if (StacksPerTick > 0) Ardeos.Dots.AddStacks(ctx, dot, StacksPerTick);
        Ticked?.Invoke(ctx, dot, fraction);
    }

    private void RollForCinders(SimulationContext ctx, EnemyTarget target)
    {
        var cinders = CindersPerTick / (1.0 + Owner.GetHaste(ctx.CurrentTime));
        for (var roll = 0; roll < CinderRollsPerTick; roll++)
        {
            if (Ardeos.RollForTickCinders(ctx, CinderChance)) Ardeos.GainCinders(cinders, ctx, target);
        }
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target) { }
}
