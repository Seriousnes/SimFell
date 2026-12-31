using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Heroes.Meiko.Abilities;

namespace FellowshipSim.Core.Heroes.Meiko.Talents;

public partial class ShatteringObelisk : Talent
{
    private static readonly TallyName TalentTallyName = TallyName.Of(TalentName);

    public static readonly ProcKey PulseProcKey = ProcKey.Of("shattering_obelisk_pulse");
    public const int PulseEffectId = 2261;

    public static int PulseLogId => LogIds.Effect(PulseEffectId);

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        hero.AddLoggedPulse(PulseProcKey, (ctx, _) =>
        {
            foreach (var enemy in ctx.Outcomes.SelectTargets(PulseLogId, ctx.ActiveEnemies, ctx))
            {
                hero.DealDefensiveProcHit(ctx, enemy, PulseLogId, TalentTallyName);
            }
        });
        if (hero.GetAbility<TwinSoulsBulwark>() is not { } bulwark) return;
        bulwark.SiblingScale = Tuned.TauntTotemTalentIncreasedHealthAndDurationMaxHealthMultiplier;
        bulwark.SiblingDurationScale = Tuned.TauntTotemTalentIncreasedHealthAndDurationDurationMultiplier;
        var gathered = 0.0;
        hero.OnCastCompleted += (ability, _, _) =>
        {
            if (ability == bulwark) gathered = 0;
        };
        bulwark.SiblingHit += (ctx, taken) =>
        {
            if (bulwark.SiblingHealth <= 0) return;
            gathered += taken;
            if (!CrossesThreshold((bulwark.SiblingHealth + taken) / bulwark.SiblingMaxHealth, bulwark.SiblingHealth / bulwark.SiblingMaxHealth)) return;
            Pulse(hero, ctx, gathered);
            gathered = 0;
        };
        bulwark.SiblingEnded += (ctx, _, left) =>
        {
            Pulse(hero, ctx, left > 0 ? left : gathered);
            gathered = 0;
        };
    }

    private bool CrossesThreshold(double before, double after)
    {
        var difference = Tuned.IncomingDamageToDamageHealthThresholdDifference;
        return difference > 0 && ThresholdsPassed(after, difference) > ThresholdsPassed(before, difference);
    }

    private static double ThresholdsPassed(double health, double difference) => Math.Floor((1.0 - health) / difference + Tolerance.Rounding);

    private static double WindMultiplier(Hero hero) =>
        hero.Legendaries.OfType<EarthenSkin>().FirstOrDefault()?.Tuned.BuffAfterDestroyedWindDamageIncrease ?? 1.0;

    private void Pulse(Hero hero, SimulationContext ctx, double gathered)
    {
        if (gathered <= 0) return;
        var enemies = ctx.Outcomes.SelectTargets(PulseLogId, ctx.ActiveEnemies, ctx);
        if (enemies.Count == 0) return;
        var now = ctx.CurrentTime;
        var amount = gathered * Tuned.IncomingDamageToDamagePercentageOfDamageTaken * WindMultiplier(hero) * (1.0 + hero.Expertise(now)) * hero.ClassDamageTuning;
        double threshold = Tuned.IncomingDamageToDamageTargetCountDamageScalingThreshold;
        var falloff = enemies.Count > threshold ? Math.Sqrt(threshold / enemies.Count) : 1.0;
        foreach (var enemy in enemies) ctx.ApplyDamage(hero, enemy, amount * falloff, PulseLogId, TalentTallyName, canCrit: false, 0.0, 1.0);
    }
}
