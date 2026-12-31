namespace FellowshipSim.Core.Customization.Aspects;

public partial class BraveMachinations : Aspect
{
    public const double ReductionDelaySeconds = 0.33333;

    public override int Id => AspectId;
    public override string Name => AspectName;

    public override void Bind(Hero hero)
    {
        if (hero.WeaponAbility is not { } weapon) return;
        weapon.CritChanceBonus += ForRank(Tuned.BuffAddedWeaponCritChanceByRank);
        var reduction = ForRank(Tuned.CooldownReductionPerWeaponCritByRank);
        var armed = false;
        SimulationContext? fight = null;
        hero.OnCastResolving += cast =>
        {
            if (fight != cast.SimContext)
            {
                fight = cast.SimContext;
                armed = false;
            }
            if (cast.Ability == weapon) armed = true;
        };
        weapon.Hit += (in hit) =>
        {
            if (hit.IsCrit && hit.SimContext is { } ctx) TakeCooldownOff(ctx);
        };
        hero.OnHealingDone += (heal, ability, _, ctx) =>
        {
            if (heal.IsCrit && ability == weapon) TakeCooldownOff(ctx);
        };

        void TakeCooldownOff(SimulationContext ctx)
        {
            if (fight != ctx || !armed) return;
            armed = false;
            ctx.Schedule(SimTime.FromSeconds(Tuned.ReductionDelaySeconds),
                later => hero.ReduceCooldown(weapon, SimTime.FromSeconds(reduction * weapon.Cooldown.TotalSeconds), later.CurrentTime), Name);
        }
    }
}
