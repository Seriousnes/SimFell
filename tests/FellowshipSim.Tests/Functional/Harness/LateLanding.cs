using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;

namespace FellowshipSim.Tests.Functional;

public sealed class LateLanding(IOutcomeSource inner, double seconds) : OutcomeSourceDecorator(inner)
{
    public override HitOutcome ResolveHit(in HitRequest hit, SimulationContext ctx) =>
        base.ResolveHit(hit, ctx) with { LandingDelay = SimTime.FromSeconds(seconds) };
}
