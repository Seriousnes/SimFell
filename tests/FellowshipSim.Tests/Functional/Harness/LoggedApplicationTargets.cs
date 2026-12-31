using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests.Functional;

public sealed class LoggedApplicationTargets(IOutcomeSource inner, ReplayScript script, int effectLogId) : OutcomeSourceDecorator(inner), IOutcomeSource
{
    private readonly LoggedApplications _lines = new(script, effectLogId);

    public IReadOnlyList<EnemyTarget> SelectApplicationTargets(int effectId, IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx) =>
        effectId == effectLogId ? _lines.Enemies(ctx, new ReplayOptions()) : candidates;
}
