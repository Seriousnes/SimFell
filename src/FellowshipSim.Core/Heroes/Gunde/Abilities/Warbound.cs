namespace FellowshipSim.Core.Heroes.Gunde.Abilities;

public partial class Warbound : GundeAbility
{

    public Warbound(Gunde owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        BaseCoefficient = Tunings.Of<Tuning>().StrengthCoefficient;
        SetCooldown(AbilityCooldown, AbilityCharges);
        IgnoresGcd = true;
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        foreach (var enemy in AreaTargets(ctx, target)) DealDamage(ctx, enemy);
    }
}
