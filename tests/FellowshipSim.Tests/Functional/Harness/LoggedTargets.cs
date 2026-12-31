using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;

namespace FellowshipSim.Tests.Functional;

public sealed class LoggedTargets(IOutcomeSource inner, int damageLogId) : OutcomeSourceDecorator(inner)
{
    public override IReadOnlyList<EnemyTarget> SelectTargets(int selectedLogId, IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx) =>
        selectedLogId == damageLogId ? ctx.ActiveEnemies : base.SelectTargets(selectedLogId, candidates, ctx);
}
