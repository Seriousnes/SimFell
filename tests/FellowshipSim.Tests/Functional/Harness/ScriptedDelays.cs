using FellowshipSim.Core.Engine;

namespace FellowshipSim.Tests.Functional;

public sealed class ScriptedDelays(IOutcomeSource inner) : OutcomeSourceDecorator(inner)
{
    public double Share { get; set; }

    public override double RollDelay(double maxSeconds, SimulationContext ctx) => Share * maxSeconds;
}
