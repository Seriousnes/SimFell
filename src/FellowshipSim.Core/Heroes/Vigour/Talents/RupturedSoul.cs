namespace FellowshipSim.Core.Heroes.Vigour.Talents;

public partial class RupturedSoul : Talent
{
    private sealed class Explosion : Ability
    {
        public Explosion(Vigour owner) : base(owner, TalentId, TalentName) =>
            BaseCoefficient = Tunings.Of<Tuning>().DamageToAoeRemainingDamageMultiplier;

        public override void Execute(SimulationContext ctx, EnemyTarget target) { }

        public void Deal(SimulationContext ctx, EnemyTarget dying, double periodsLeft)
        {
            var amount = BaseDamage(ctx, target: null, periodsLeft);
            var nearby = ctx.ActiveEnemies.Where(e => e != dying).ToList();
            foreach (var enemy in ctx.Outcomes.SelectTargets(DamageLogId, nearby, ctx))
                ctx.ApplyDamage(Owner, enemy, amount, DamageLogId, TallyName, canCrit: false, 0.0, 1.0);
        }
    }

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var vigour = (Vigour)hero;
        var explosion = new Explosion(vigour);
        var soulbrand = vigour.Soulbrand.Tuned;
        vigour.Soulbrand.BrandedEnemyDied += (ctx, dying, secondsLeft) =>
        {
            var hasteFactor = 1.0 + vigour.GetHaste(ctx.CurrentTime);
            var ticks = Math.Ceiling(secondsLeft / (soulbrand.AbilityPeriod / hasteFactor) - Tolerance.CountRounding);
            vigour.GainRunes(ticks * soulbrand.ResourceFractionGainPerTick * Tuned.DamageToAoeResourceGainMultiplier / hasteFactor, ctx);
            if (secondsLeft > 0) explosion.Deal(ctx, dying, secondsLeft / soulbrand.AbilityPeriod);
        };
    }
}
