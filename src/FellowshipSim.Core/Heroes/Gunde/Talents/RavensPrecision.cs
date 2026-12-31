using FellowshipSim.Core.Heroes.Gunde.Abilities;

namespace FellowshipSim.Core.Heroes.Gunde.Talents;

public partial class RavensPrecision : Talent
{
    public const int DamageEffectId = 3220;

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var gunde = (Gunde)hero;
        var explosion = new Explosion(gunde);
        gunde.FeatherCollected += ctx => explosion.DealAoeDamage(ctx, ctx.ActiveEnemies);
    }

    private sealed class Explosion : Ability
    {
        public Explosion(Gunde owner) : base(owner, LogIds.Effect(DamageEffectId), TalentName)
        {
            var tuned = Tunings.Of<Tuning>();
            BaseCoefficient = tuned.DotTransferTalentExplosionOnPickupStrengthCoefficient;
            AoeTargetThreshold = tuned.DotTransferTalentExplosionOnPickupTargetThresholdScaling;
        }

        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
