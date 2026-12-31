namespace FellowshipSim.Core.APL.Expressions;

internal sealed class BoundAuraCharges(Hero hero, Ability ability, AuraDef charge, BoundCooldown.CooldownProperty property) : BoundEventValue
{
    private readonly int _maxCharges = hero.Tunings.Aura(charge).MaxStacks;

    public override double EvaluateNumeric(SimulationContext ctx)
    {
        var charges = hero.Auras.GetStacks(charge, ctx.CurrentTime);
        return property switch
        {
            BoundCooldown.CooldownProperty.Ready => charges > 0 ? 1.0 : 0.0,
            BoundCooldown.CooldownProperty.Remains => charges > 0 ? 0.0 : double.MaxValue,
            BoundCooldown.CooldownProperty.FullRechargeTime => charges >= _maxCharges ? 0.0 : double.MaxValue,
            BoundCooldown.CooldownProperty.Duration => ability.Cooldown.TotalSeconds,
            _ => charges,
        };
    }
}
