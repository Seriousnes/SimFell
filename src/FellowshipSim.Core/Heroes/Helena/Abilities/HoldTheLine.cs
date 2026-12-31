namespace FellowshipSim.Core.Heroes.Helena.Abilities;

public partial class HoldTheLine : HelenaAbility
{
    public const double ReductionSeconds = 10.0;
    public const int EmpoweredEffectId = 2435;
    public const double EmpoweredSeconds = 12.0;
    public const int EmpoweredMaxStacks = 2;
    public const int BarrierEffectId = 2229;

    public static readonly AuraDef Empowered = AuraDef.Tuned(t => AuraDef.Effect("Empowered Shield Slam", EmpoweredEffectId,
        t.Of<Tuning>().EmpoweredSeconds, t.Of<Tuning>().EmpoweredMaxStacks));

    public static readonly AuraDef Barrier = AuraDef.Tuned(t => AuraDef.Effect("Empowered Shield Slam: Barrier", BarrierEffectId,
        t.Of<ShieldSlam.Tuning>().AbsorbProcDuration));

    public const double BarrierLoggedConsumptionScaler = 1.0;

    public const double BarrierCapInPools = 2.0;

    public const double BarrierAddedShareOfCap = 0.25;

    public double BarrierConsumptionScaler { get; set; }

    private readonly ShieldSlam.Tuning _shieldSlam;

    private Ability? _barrierSource;

    public Absorb? BarrierAbsorb { get; private set; }

    public bool BarrierUp(SimTime now) => Helena.Auras.HasAura(Barrier, now) && (Helena.FollowsLog || BarrierAbsorb?.IsActive(now) == true);

    public double BarrierAmount(SimTime now) => _shieldSlam.AbsorbProcStrCoefficient * Helena.PrimaryAttribute(now) * (1.0 + Helena.Expertise(now));

    public double BarrierDamage(SimTime now) => BarrierAmount(now) / BarrierConsumptionScaler;

    private double AddedToBarrier(SimulationContext ctx, double remaining)
    {
        var pool = BarrierAmount(ctx.CurrentTime) * ctx.MemberStat(ctx.HeroMember, StatType.IncomingAbsorptionMultiplier);
        var cap = Math.Round(Tuned.BarrierCapInPools * pool, MidpointRounding.AwayFromZero);
        return Math.Clamp(cap - remaining, 0.0, Tuned.BarrierAddedShareOfCap * cap);
    }

    public Absorb? ApplyBarrier(SimulationContext ctx)
    {
        var source = _barrierSource ??= new BarrierAbility(Helena);
        var now = ctx.CurrentTime;
        var running = Helena.Auras.HasAura(Barrier, now) ? ctx.HeroMember.AbsorbOf(Helena, BarrierEffectId, now) : null;
        Helena.Auras.Apply(Barrier, now);
        if (running != null)
        {
            ctx.RenewAbsorb(running, ctx.HeroMember, AddedToBarrier(ctx, running.Amount), _shieldSlam.AbsorbProcDuration);
            return running;
        }
        return BarrierAbsorb = ctx.ApplyAbsorb(ctx.HeroMember, Helena, BarrierEffectId, BarrierAmount(now), _shieldSlam.AbsorbProcDuration, BarrierConsumptionScaler, source);
    }

    private sealed class BarrierAbility(Helena owner) : Ability(owner, LogIds.Effect(BarrierEffectId), Barrier.Name)
    {
        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }

    public HoldTheLine(Helena owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        _shieldSlam = Tunings.Of<ShieldSlam.Tuning>();
        BarrierConsumptionScaler = tuned.BarrierLoggedConsumptionScaler;
        SetCooldown(AbilityCooldown);
        IgnoresGcd = true;
        VeteranOfWarReductions.Add(new VeteranOfWarReduction(typeof(ShieldSlam), tuned.ReductionSeconds));
        VeteranOfWarReductions.Add(new VeteranOfWarReduction(typeof(ShieldThrow), tuned.ReductionSeconds));
        VeteranOfWarReductions.Add(new VeteranOfWarReduction(typeof(ShieldsUp), tuned.ReductionSeconds));
        VeteranOfWarReductions.Add(new VeteranOfWarReduction(typeof(Shockwave), tuned.ReductionSeconds));
    }

    public void UseChargesWithHaste(int charges) => ChangeCooldown(addedCharges: charges - DefaultCharges, scalesWithHaste: true);

    public override void Connect()
    {
        if (Helena.GetAbility<ShieldSlam>() is { } shieldSlam)
        {
            shieldSlam.Slammed += ctx =>
            {
                if (!Helena.Auras.HasAura(Empowered, ctx.CurrentTime)) return;
                Helena.Auras.ConsumeStack(Empowered, ctx.CurrentTime);
                ApplyBarrier(ctx);
            };
        }
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        if (Helena.GetAbility<ShieldSlam>() is { } shieldSlam) Helena.CooldownOf(shieldSlam).ResetAll();
        Helena.Auras.Apply(Empowered, ctx.CurrentTime);
        ApplyVeteranOfWar(ctx);
    }
}
