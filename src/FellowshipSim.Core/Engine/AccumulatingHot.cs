using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Engine;

public sealed class AccumulatingHot(Hero hero, Ability ability, string name, int effectId, double durationSeconds, double periodSeconds)
{
    private readonly Dictionary<PartyMember, PeriodicValue> _hots = new(ReferenceEqualityComparer.Instance);
    private SimulationContext? _fight;

    public void Add(SimulationContext ctx, PartyMember member, double amount)
    {
        if (amount <= 0.0 || durationSeconds <= 0.0 || member.Health.IsDead) return;
        if (_fight != ctx)
        {
            _hots.Clear();
            _fight = ctx;
        }
        if (_hots.TryGetValue(member, out var running) && running.AddTo(ctx, amount)) return;
        var hot = new PeriodicValue(periodSeconds, durationSeconds);
        hot.Start(amount, ctx.CurrentTime);
        _hots[member] = hot;
        hot.Effect = PeriodicEffect.BeginHasted(ctx, hero, name, durationSeconds, periodSeconds, tickOnStart: false, partialFinalTick: true,
            onTick: (c, fraction) =>
            {
                if (member.Health.IsDead) hot.Effect?.Stop(c);
                else c.ApplyHeal(hero, ability, member, hot.PerTick * fraction, canCrit: false, 0.0, 1.0, 0.0, periodic: true, LogIds.Effect(effectId), incomingMultiplier: false);
            }, tickHaste: GamePeriodicEffects.HasteByEffect[effectId]);
    }
}
