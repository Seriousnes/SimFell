using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Core.Customization.ProtectiveEnchants;

public partial class TheWolf : ProtectiveEnchant
{
    public const int BuffEffectId = 2857;

    public const int HealEffectId = 2856;

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect("The Wolf's Guile", BuffEffectId,
        t.Of<Tuning>().ProtectiveEnchantDuration));

    public static AuraDef? BuffOf(int heroId, Tunings? tunings = null)
    {
        var from = tunings ?? Tunings.Default;
        return DamageReductionOf(heroId, from.Of<Tuning>()) is { } reduction
            ? from.Aura(Buff).WithModifiers(StatModifier.More(StatType.IncomingDamageMultiplier, Math.Max(0.0, 1.0 - reduction)))
            : null;
    }

    public override int Id => ProtectiveEnchantId;
    public override string Name => ProtectiveEnchantName;

    public override void Bind(Hero hero)
    {
        if (MaxHealthHealShareOf(hero.Record.Id, Tuned) is not { } healShare || BuffOf(hero.Record.Id, Tunings) is not { } buff) return;
        hero.Register(buff);
        if (TriggerAbilityIdOf(hero.Record.Id) is not { } triggerId)
        {
            hero.LoggedSituationalAuras.Add(buff);
            return;
        }
        var heal = new Heal(hero);
        hero.OnCastCompleted += (ability, _, now) =>
        {
            if (ability.Id != triggerId || hero.SimContext is not { } ctx) return;
            heal.HealHealthShare(ctx, ctx.HeroMember, healShare);
            hero.Auras.Apply(buff, now);
        };
    }

    private sealed class Heal(Hero owner) : Ability(owner, LogIds.Effect(HealEffectId), "The Wolf's Guile")
    {
        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
