using FellowshipSim.Core.Heroes.Mara;
using FellowshipSim.Core.Heroes.Mara.Abilities;

namespace FellowshipSim.Core.Customization.Legendaries;

public partial class FromTheShadows : Legendary
{
    public const int CloneComboPoints = 6;
    public const double ClonePower = 1.0;
    public static readonly ProcKey ProcKey = ProcKey.Of("from_the_shadows");

    public override void Bind(Hero hero)
    {
        if (hero is not Mara mara || mara.GetAbility<QueensFang>() is not { } queensFang) return;
        mara.Hemorrhage.ApplicationPeriodMultipliers.Add(Tuned.TickPeriodMultiplier);
        var roll = new ControlledRandomBool();
        hero.FightBegun += _ => roll.Reset();
        hero.OnDamageDealt += (in hit) =>
        {
            if (hit.AbilityId != mara.Hemorrhage.DamageLogId || hit.Amount <= 0 || hit.Target is not { } target || hit.SimContext is not { } ctx) return;
            if (roll.Roll(ctx, ProcKey, Tuned.ActivationChancePerTarget, target)) queensFang.CloneStrike(ctx, target, Tuned.CloneComboPoints, Tuned.ClonePower);
        };
    }
}
