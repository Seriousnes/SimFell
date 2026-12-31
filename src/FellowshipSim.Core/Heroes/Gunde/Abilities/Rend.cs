using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Heroes.Gunde.Abilities;

public sealed partial class Rend : GundeAbility
{
    public const int DebuffEffectId = 3231;

    public static readonly AuraDef Debuff = AuraDef.Effect(AbilityName, DebuffEffectId, maxStacks: 9999) with { Duration = SimTime.Infinite };

    private readonly Dictionary<EnemyTarget, Bleed> _bleeds = new();
    private SimulationContext? _fight;

    public Rend(Gunde owner) : base(owner, AbilityId, AbilityName) { }

    public double TickRate { get; set; } = 1.0;

    private double TickSeconds => Tuned.AbilityPeriod;

    private int TicksPerApplication => (int)Math.Floor((Tuned.AbilityDuration + Tolerance.Rounding) / Tuned.AbilityPeriod);

    private int Ticks => (int)Math.Round(TicksPerApplication * TickRate);

    private double TickPeriodSeconds => TickSeconds / TickRate;

    public event Action<SimulationContext, EnemyTarget, int>? Ticked;

    public void Apply(SimulationContext ctx, EnemyTarget target, double damage)
    {
        if (damage <= 0.0 || target == null || target.IsSleeping) return;
        var ticks = Ticks;
        if (ticks <= 0) return;
        NewFight(ctx);
        if (!_bleeds.TryGetValue(target, out var bleed))
        {
            bleed = new Bleed();
            _bleeds[target] = bleed;
        }
        bleed.Applications.Add(new Application(damage / TicksPerApplication, ticks));
        bleed.Effect ??= PeriodicEffect.BeginHasted(ctx, Gunde, AbilityName, double.PositiveInfinity, TickPeriodSeconds, tickOnStart: false,
            partialFinalTick: false, (c, _) => Tick(c, target), damageLogId: AbilityId, target: target, damageOverTime: true,
            tickHaste: GamePeriodicEffects.HasteByEffect[DebuffEffectId]);
        UpdateDebuff(target, ctx.CurrentTime);
    }

    public double Remaining(EnemyTarget target)
    {
        if (!_bleeds.TryGetValue(target, out var bleed)) return 0.0;
        var left = 0.0;
        foreach (var application in bleed.Applications) left += application.PerTick * application.TicksLeft;
        return left;
    }

    public double RawTotal(EnemyTarget target) => Remaining(target) / TickRate;

    public bool IsOn(EnemyTarget target) => _bleeds.ContainsKey(target);

    public double Consume(SimulationContext ctx, EnemyTarget target)
    {
        var left = Remaining(target);
        if (_bleeds.Remove(target, out var bleed)) bleed.Effect?.Stop(ctx);
        target.Auras.Remove(Debuff, ctx.CurrentTime);
        return left;
    }

    public void Reset()
    {
        _bleeds.Clear();
        _fight = null;
    }

    private void NewFight(SimulationContext ctx)
    {
        if (_fight == ctx) return;
        _bleeds.Clear();
        _fight = ctx;
        ctx.EnemyDemising += (c, enemy) =>
        {
            if (_bleeds.Remove(enemy, out var bleed)) bleed.Effect?.Stop(c);
        };
    }

    private void Tick(SimulationContext ctx, EnemyTarget target)
    {
        if (!_bleeds.TryGetValue(target, out var bleed)) return;
        var enemiesWithRend = _bleeds.Count;
        var damage = 0.0;
        var applications = bleed.Applications;
        for (var i = 0; i < applications.Count; i++)
        {
            var application = applications[i];
            damage += application.PerTick;
            applications[i] = application with { TicksLeft = application.TicksLeft - 1 };
        }
        applications.RemoveAll(a => a.TicksLeft <= 0);
        if (applications.Count == 0)
        {
            bleed.Effect?.Stop(ctx);
            _bleeds.Remove(target);
            target.Auras.Remove(Debuff, ctx.CurrentTime);
        }

        ctx.ApplyDamage(Gunde, target, damage * Gunde.DamageMultiplierAgainst(target, ctx.CurrentTime), AbilityId, TallyName, canCrit: false, 0.0, 1.0,
            forcedCrit: false);
        UpdateDebuff(target, ctx.CurrentTime);
        Ticked?.Invoke(ctx, target, enemiesWithRend);
        Gunde.CheckSunderedFlesh(ctx, target, RawTotal(target));
    }

    private void UpdateDebuff(EnemyTarget target, SimTime now)
    {
        if (!_bleeds.ContainsKey(target)) return;
        var strength = Math.Max(1.0, Gunde.PrimaryAttribute(now));
        var stacks = Math.Max(1, (int)Math.Round(RawTotal(target) / strength, MidpointRounding.AwayFromZero));
        target.Auras.Apply(Debuff, now, setStacks: Math.Min(stacks, Debuff.MaxStacks));
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target) { }

    private sealed class Bleed
    {
        public List<Application> Applications { get; } = new();
        public PeriodicEffect? Effect { get; set; }
    }

    private readonly record struct Application(double PerTick, int TicksLeft);
}
