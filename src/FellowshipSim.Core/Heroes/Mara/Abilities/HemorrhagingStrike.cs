namespace FellowshipSim.Core.Heroes.Mara.Abilities;

public partial class HemorrhagingStrike : Finisher
{
    public const double Coefficient = 2.8665;

    public HemorrhagingStrike(Mara owner) : base(owner, AbilityId, AbilityName)
    {
        TargetedOffensive = true;
        BaseCoefficient = Coefficient;
        EnergyCost = Tunings.Of<Tuning>().AbilityCost;
    }

    public double BleedSeconds(int points) => Tuned.BaseDuration + Tuned.DurationIncreasePerComboPoint * points;

    protected override void Strike(SimulationContext ctx, EnemyTarget target, int points)
    {
        DealDamage(ctx, target);
        Mara.Hemorrhage.ApplyFromStrike(ctx, target, BleedSeconds(points));
    }
}
