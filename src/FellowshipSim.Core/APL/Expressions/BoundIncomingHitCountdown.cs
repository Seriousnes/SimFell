namespace FellowshipSim.Core.APL.Expressions;

internal sealed class BoundIncomingHitCountdown(TallyName hit) : BoundNumeric
{
    private static readonly SimTime Warning = SimTime.FromSeconds(DamagePatternRun.WarningSeconds);

    private SimTime HitAt(SimulationContext ctx) => ctx.DamagePattern?.NextAt(hit) ?? SimTime.Infinite;

    private static bool Warned(SimTime at, SimTime time) => at != SimTime.Infinite && time >= at - Warning;

    public override double EvaluateNumeric(SimulationContext ctx) => NumericAt(ctx, ctx.CurrentTime);

    internal override SimTime Until(SimulationContext ctx)
    {
        var at = HitAt(ctx);
        return at == SimTime.Infinite || Warned(at, ctx.CurrentTime) ? at : at - Warning;
    }

    internal override bool IsLevel(SimulationContext ctx) => !Warned(HitAt(ctx), ctx.CurrentTime);

    internal override TimeCurve Curve(SimulationContext ctx) =>
        IsLevel(ctx) ? TimeCurve.Constant(PropertyExpression.NeverIn) : TimeCurve.Line(EvaluateNumeric(ctx), -SimTime.SecondsPerMillisecond);

    internal override double NumericAt(SimulationContext ctx, SimTime time)
    {
        var at = HitAt(ctx);
        return Warned(at, time) ? (at - time).TotalSeconds : PropertyExpression.NeverIn;
    }
}
