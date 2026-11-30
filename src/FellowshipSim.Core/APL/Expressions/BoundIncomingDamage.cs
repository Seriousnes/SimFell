namespace FellowshipSim.Core.APL.Expressions;

/// <summary>
/// A value of <see cref="PropertyExpression.IncomingDamageValues"/> over the last <paramref name="window"/>
/// (<c>incoming_damage_&lt;n&gt;s</c>, <c>member.incoming_hits_&lt;n&gt;s.pct</c>, <c>tank.incoming_damage_&lt;n&gt;s</c>). A
/// hit adds to it in an event, and a hit leaves it <paramref name="window"/> after it landed with no event, so the value
/// breaks there.
/// </summary>
internal sealed class BoundIncomingDamage(PropertyExpression.IncomingDamageValue value, SimTime window) : BoundNumeric
{
    public override double EvaluateNumeric(SimulationContext ctx) => NumericAt(ctx, ctx.CurrentTime);

    internal override SimTime Until(SimulationContext ctx) => value.Leaves(ctx, window);

    internal override double NumericAt(SimulationContext ctx, SimTime time) => value.At(ctx, time, window);
}
