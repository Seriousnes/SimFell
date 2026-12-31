using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Heroes.Xavian.Abilities;

public sealed class XavianDot(Xavian owner, int effectId, string name, double periodSeconds, double durationSeconds)
{
    public int DamageLogId { get; } = LogIds.Effect(effectId);
    public string Name { get; } = name;
    public TallyName TallyName { get; } = TallyName.Of(name);
    public double PeriodSeconds { get; } = periodSeconds;
    public double DurationSeconds { get; } = durationSeconds;

    public AuraDef Debuff { get; } = AuraDef.Effect(name, effectId, durationSeconds);

    private readonly Dictionary<EnemyTarget, PeriodicValue> _active = new();
    private SimulationContext? _fight;

    private void SameFight(SimulationContext ctx)
    {
        if (_fight == ctx) return;
        _active.Clear();
        ctx.EnemyDemising += (c, enemy) => Remove(c, enemy);
        _fight = ctx;
    }

    public void Apply(SimulationContext ctx, EnemyTarget target, double damage)
    {
        if (damage <= 0 || DurationSeconds <= 0) return;
        SameFight(ctx);
        var now = ctx.CurrentTime;
        if (_active.TryGetValue(target, out var running))
        {
            if (running.AddTo(ctx, damage))
            {
                target.Auras.Apply(Debuff, now);
                return;
            }
            _active.Remove(target);
            running.Effect?.Stop(ctx);
        }
        else
        {
            owner.TriggerHarmfulEffectApplied(ctx, target);
        }
        var dot = new PeriodicValue(PeriodSeconds, DurationSeconds);
        dot.Start(damage, now);
        _active[target] = dot;
        target.Auras.Apply(Debuff, now);
        dot.Effect = PeriodicEffect.BeginHasted(ctx, owner, Name, DurationSeconds, PeriodSeconds, tickOnStart: false, partialFinalTick: true,
            onTick: (c, fraction) =>
            {
                if (target.IsSleeping) return;
                c.ApplyDamage(owner, target, dot.PerTick * fraction, DamageLogId, TallyName, canCrit: false, 0.0, 1.0, forcedCrit: false);
            },
            onEnd: (c, _) =>
            {
                if (_active.GetValueOrDefault(target) != dot) return;
                _active.Remove(target);
                target.Auras.Remove(Debuff, c.CurrentTime);
            },
            damageLogId: DamageLogId, target: target, damageOverTime: true, tickHaste: GamePeriodicEffects.HasteByEffect[effectId]);
    }

    private void Remove(SimulationContext ctx, EnemyTarget target)
    {
        if (!_active.Remove(target, out var dot)) return;
        dot.Effect?.Stop(ctx);
        target.Auras.Remove(Debuff, ctx.CurrentTime);
    }
}
