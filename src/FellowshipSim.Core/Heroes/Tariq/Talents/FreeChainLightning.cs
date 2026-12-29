using FellowshipSim.Core.Heroes.Tariq.Abilities;

namespace FellowshipSim.Core.Heroes.Tariq.Talents;

public sealed class FreeChainLightning
{
    private readonly ChainLightning _chainLightning;
    private readonly Talent _talent;
    private readonly SimTime _delay;
    private EnemyTarget? _lastEnemyDamaged;

    public FreeChainLightning(Hero hero, ChainLightning chainLightning, Talent talent, double delaySeconds)
    {
        _chainLightning = chainLightning;
        _talent = talent;
        _delay = SimTime.FromSeconds(delaySeconds);
        hero.OnDamageDealt += (in hit) => _lastEnemyDamaged = hit.Target ?? _lastEnemyDamaged;
    }

    public void Cast(SimulationContext ctx, EnemyTarget procTarget) =>
        ctx.Schedule(_delay, c => _chainLightning.FreeCast(c, _lastEnemyDamaged ?? procTarget, _talent), _talent.Name);
}
