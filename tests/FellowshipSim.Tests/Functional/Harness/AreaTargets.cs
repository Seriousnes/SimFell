using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;

namespace FellowshipSim.Tests.Functional;

public sealed class AreaTargets(IOutcomeSource inner, int effectLogId, Func<EnemyTarget, double, bool> isInside) : OutcomeSourceDecorator(inner), IOutcomeSource
{
    public IReadOnlyList<EnemyTarget> SelectApplicationTargets(int effectId, IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx) =>
        effectId == effectLogId ? candidates.Where(e => isInside(e, ctx.CurrentTime.TotalSeconds)).ToList() : Inner.SelectApplicationTargets(effectId, candidates, ctx);
}
