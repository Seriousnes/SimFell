namespace FellowshipSim.Core.Heroes.Elarion.Abilities;

public partial class Multishot : ElarionAbility
{
    public const double EmpoweredCostMultiplier = 0.5;
    public const int EmpoweredMinimumArrows = 3;
    public const int ChargeMaxStacks = 5;
    public const int MaxTargets = 20;

    public static readonly AuraDef Charge = AuraDef.Tuned(t => AuraDef.Internal("Multishot Charge", 0, t.Of<Tuning>().ChargeMaxStacks));

    public override AuraDef? ChargeAura => Charge;

    public List<EmpoweringBuff> EmpoweringBuffs { get; } = new();

    public List<Func<SimTime, bool, double>> DamageMultipliers { get; } = new();

    public event Action<SimulationContext, bool>? Cast;

    public Multishot(Elarion owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        TargetedOffensive = true;
        BaseCoefficient = tuned.AgilityCoefficient;
        FocusCost = tuned.AbilityCost;
        AoeTargetThreshold = tuned.TargetCountThreshold;
        owner.OnDied += ctx => owner.Auras.Remove(Charge, ctx.CurrentTime);
    }

    public sealed record EmpoweringBuff(Func<SimTime, bool> IsUp, Action<SimTime> Use, bool LowersCost = false);

    public override void Connect() =>
        Elarion.GetAbility<HighwindArrow>()!.StruckEnoughForCharge += ctx => Owner.Auras.Apply(Charge, ctx.CurrentTime);

    public bool IsEmpowered(SimTime now) => EmpoweringBuffs.Any(b => b.IsUp(now));

    public override double CostAt(SimTime now) => base.CostAt(now) * (EmpoweringBuffs.Any(b => b.LowersCost && b.IsUp(now)) ? Tuned.EmpoweredCostMultiplier : 1.0);

    protected override bool CanCast(SimulationContext ctx, bool explain, out CastRefusal refusal)
    {
        var now = ctx.CurrentTime;
        if (!Owner.Auras.HasAura(Charge, now) && !IsEmpowered(now))
        {
            refusal = new(CastRefusalKind.Requirement, explain ? $"{Name} needs a Multishot Charge, Skystrider's Supremacy or Focused Expanse" : null);
            return false;
        }
        return base.CanCast(ctx, explain, out refusal);
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        var now = ctx.CurrentTime;
        Pay(ctx, CostAt(now));
        var empowering = EmpoweringBuffs.FirstOrDefault(b => b.IsUp(now));
        var empowered = empowering != null;
        var multiplier = 1.0;
        foreach (var damageMultiplier in DamageMultipliers) multiplier *= damageMultiplier(now, empowered);
        if (empowering != null) empowering.Use(now);
        else Owner.Auras.ConsumeStack(Charge, now);
        var enemies = ctx.ActiveEnemies.Count == 0 && target is { IsSleeping: false } ? [target] : ctx.ActiveEnemies;
        var struck = ctx.Outcomes.SelectTargets(DamageLogId, enemies, ctx);
        if (struck.Count > Tuned.MaxTargets) struck = struck.Take(Tuned.MaxTargets).ToList();
        var falloff = struck.Count > Tuned.TargetCountThreshold ? Math.Sqrt((double)Tuned.TargetCountThreshold / struck.Count) : 1.0;
        for (var i = 0; i < struck.Count; i++) DealDamage(ctx, struck[i], damageMultiplier: multiplier * falloff);
        if (empowered && struck.Count > 0)
        {
            var main = target is { IsSleeping: false } ? target : struck[0];
            for (var i = struck.Count; i < Tuned.EmpoweredMinimumArrows; i++) DealDamage(ctx, main, damageMultiplier: multiplier);
        }
        Cast?.Invoke(ctx, empowered);
    }
}
