using FellowshipSim.Core.Heroes.Helena.Abilities;

namespace FellowshipSim.Core.Heroes.Helena.Talents;

public partial class PunishingStrikes : Talent
{
    public const int BuffEffectId = 3095;
    public static readonly ProcKey ProcKey = ProcKey.Of("punishing_strikes");

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect(TalentName, BuffEffectId, maxStacks: t.Of<Tuning>().MaxStacks));

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        if (hero is not Helena helena) return;
        hero.AddDefensiveProc(ProcKey, (ctx, _) => hero.Auras.Apply(Buff, ctx.CurrentTime, setStacks: Tuned.StacksAtProc));
        var roll = new ControlledRandomBool();
        hero.FightBegun += _ => roll.Reset();
        hero.OnDamageTaken += (taken, hit, ctx) =>
        {
            if (hero.FollowsLog || taken.Outcome != IncomingHitOutcome.Block || !roll.Roll(ctx, ProcKey, Tuned.ProcChance, hit.Enemy)) return;
            hero.Auras.Apply(Buff, ctx.CurrentTime, setStacks: Tuned.StacksAtProc);
        };
        var empowered = false;
        hero.OnCastResolving += cast =>
        {
            if (cast.Ability is not MeasuredStrike measuredStrike)
            {
                empowered = false;
                return;
            }
            empowered = hero.Auras.HasAura(Buff, cast.Time);
            measuredStrike.PunishingStrikesDamage = empowered ? Tuned.DamageMultiplier : 1.0;
            if (empowered) hero.Auras.ConsumeStack(Buff, cast.Time);
        };
        helena.VeteranOfWarMultipliers.Add((_, source) => source is MeasuredStrike && empowered ? Tuned.CooldownReducementMultiplier : 1.0);
    }
}
