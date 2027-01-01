using FellowshipSim.Core.Customization.Gems;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Customization.Aspects;

public partial class DiamondStrike : Aspect
{
    public const int DamageEffectId = 96;
    public const int AmplifyEffectId = 95;
    public const int HealEffectId = 94;
    public const int HealAmplifyEffectId = 97;
    public static readonly ProcKey ProcKey = ProcKey.Of("diamond_strike");
    public static readonly ProcKey HealProcKey = ProcKey.Of("diamond_strike_heal");
    public const double AmplifySeconds = 20.0;
    public const int AmplifyMaxStacks = 5;
    public const double DamagePerAmplifyStack = 0.40;
    public const double HealPerAmplifyStack = 0.40;
    public const double DamagePerHarmoniousSoulStack = 0.35;

    public static readonly AuraDef Amplified = AuraDef.Tuned(t => AuraDef.Effect("Diamond Strike: Amplified", AmplifyEffectId,
        t.Of<Tuning>().AmplifySeconds, t.Of<Tuning>().AmplifyMaxStacks));

    public static readonly AuraDef HealAmplified = AuraDef.Tuned(t => AuraDef.Effect("Diamond Strike: Amplified", HealAmplifyEffectId,
        t.Of<Tuning>().AmplifySeconds, t.Of<Tuning>().AmplifyMaxStacks));

    public override int Id => AspectId;
    public override string Name => AspectName;

    public override void Bind(Hero hero)
    {
        var beam = new Beam(hero, ForRank(Tuned.DamagePrimaryAttributeCoefficientByRank));
        var rppm = new RealPpm(ProcKey, Tuned.AspectProcsPerMinute);
        hero.OnDamageDealt += (in dmg) =>
        {
            if (dmg.Target is not { } target || dmg.SimContext is not { } ctx || GameAbilityTags.TraitLogIds.Contains(dmg.AbilityId)) return;
            if (!rppm.Roll(hero, ctx, target)) return;
            var now = ctx.CurrentTime;
            var amplified = target.Auras.GetStacks(Amplified, now);
            var harmonious = hero.Gems.OfType<Diamond>().FirstOrDefault()?.HarmoniousSoul;
            var soul = harmonious == null ? 0 : hero.Auras.GetStacks(harmonious, now);
            beam.DealDamage(ctx, target, damageMultiplier: (1.0 + Tuned.DamagePerAmplifyStack * amplified) * (1.0 + Tuned.DamagePerHarmoniousSoulStack * soul));
            target.Auras.Apply(Amplified, now);
        };
        BindHeal(hero);
    }

    private void BindHeal(Hero hero)
    {
        var heal = new StrikeHeal(hero);
        var coefficient = ForRank(Tuned.HealPrimaryAttributeCoefficientByRank);
        var rppm = new RealPpm(HealProcKey, Tuned.AspectProcsPerMinute);
        hero.OnHealingDone += (_, ability, member, ctx) =>
        {
            if (member.Health.IsDead || ability != null && IsTrait(ability)) return;
            if (!rppm.Roll(hero, ctx, member: member)) return;
            var now = ctx.CurrentTime;
            var amplified = member.Actor.Auras.GetStacks(HealAmplified, now);
            heal.Heal(ctx, member, coefficient * (1.0 + Tuned.HealPerAmplifyStack * amplified));
            member.Actor.Auras.Apply(HealAmplified, now);
        };
    }

    private static bool IsTrait(Ability ability) =>
        GameAbilityTags.TraitLogIds.Contains(ability.HealLogId) || GameAbilityTags.TraitLogIds.Contains(ability.Id);

    private sealed class StrikeHeal : Ability
    {
        public StrikeHeal(Hero owner) : base(owner, LogIds.Effect(HealEffectId), AspectName) => HealLogId = LogIds.Effect(HealEffectId);

        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }

    private sealed class Beam : Ability
    {
        public Beam(Hero owner, double coefficient) : base(owner, LogIds.Effect(DamageEffectId), AspectName)
        {
            BaseCoefficient = coefficient;
        }

        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
