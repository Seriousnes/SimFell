using FellowshipSim.Core.Heroes.Xavian;
using FellowshipSim.Core.Heroes.Xavian.Abilities;

namespace FellowshipSim.Core.Customization.Legendaries;

public partial class FortressInTheSands : Legendary
{
    public const int ReductionEffectId = 3367;

    public const double ReductionIncomingDamageMultiplier = 0.8;

    public static readonly AuraDef Reduction = AuraDef.Tuned(t => AuraDef.Effect("Fortress in the Sands", ReductionEffectId,
        t.Of<SolarShield.Tuning>().BuffDuration,
        modifiers: StatModifier.More(StatType.IncomingDamageMultiplier, t.Of<Tuning>().ReductionIncomingDamageMultiplier)));

    public const int ExhaustedEffectId = 2658;

    public static readonly AuraDef Exhausted = AuraDef.Tuned(t => AuraDef.Effect("Fortress in the Sands: Exhausted", ExhaustedEffectId,
        t.Of<Tuning>().DeathPreventionCooldown) with { KeepsOnDeath = true });

    public override void Bind(Hero hero)
    {
        if (hero is not Xavian xavian) return;
        xavian.SolarShield.Shielded += (ctx, _) => hero.Auras.Apply(Reduction, ctx.CurrentTime);
        xavian.SolarShield.UsedUp += ctx => hero.Auras.Remove(Reduction, ctx.CurrentTime);
        hero.FightBegun += ctx => ctx.HeroMember.HitReductions += (member, amount, c) => PreventDeath(xavian, member, amount, c);
    }

    private static double PreventDeath(Xavian xavian, PartyMember member, double amount, SimulationContext ctx)
    {
        var health = member.Health.Current;
        if (!ctx.Deaths || amount <= health + 1.0 || xavian.Auras.HasAura(Exhausted, ctx.CurrentTime)) return 0.0;
        xavian.Auras.Apply(Exhausted, ctx.CurrentTime);
        xavian.SolarShield.Shield(ctx);
        return amount - (health - 1.0);
    }
}
