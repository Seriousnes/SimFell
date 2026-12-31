using FellowshipSim.Core.Heroes.Rime.Abilities;

namespace FellowshipSim.Core.Heroes.Rime.Talents;

public partial class FrostweaversWrath : Talent
{
    public const int EffectId = 2305;
    public const int MaxStacks = 2;
    public static readonly ProcKey ProcKey = ProcKey.Of("frostweavers_wrath");

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect("Frostweaver's Wrath", EffectId, t.Of<Tuning>().BuffDuration, t.Of<Tuning>().MaxStacks) with { IsProc = true });

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        void Roll(ResourceDef resource, SimulationContext ctx)
        {
            if (resource == Rime.WinterOrbsResource && ctx.Outcomes.RollProc(ProcKey, Tuned.ProcChance, ctx)) hero.Auras.Apply(Buff, ctx.CurrentTime);
        }
        hero.OnResourceGained += (resource, _, _, ctx) => Roll(resource, ctx);
        hero.OnResourceRefunded += (resource, _, ctx) => Roll(resource, ctx);
        EnemyTarget? lastCastTarget = null;
        hero.FightBegun += _ => lastCastTarget = null;
        hero.OnCastResolving += cast =>
        {
            if (cast.Source == null && cast.Target != null && cast.Ability.TargetedOffensive) lastCastTarget = cast.Target;
        };
        double CritChanceNow(SimulationContext ctx) =>
            hero.Auras.HasAura(Buff, ctx.CurrentTime) ? Tuned.TalentChanceOnOrbGainNextSpenderCritIncreaseBuffCritChance : 0.0;
        foreach (var comets in hero.Abilities.OfType<IceComet>()) comets.ImpactCritChanceBonuses.Add(CritChanceNow);
        foreach (var blasts in hero.Abilities.OfType<GlacialBlast>()) blasts.HitCritChanceBonuses.Add(CritChanceNow);
        foreach (var spender in hero.Abilities.Where(ability => ability is IceComet or GlacialBlast))
        {
            hero.OnDamageDealtBy(spender.DamageLogId, (in dmg) =>
            {
                if (dmg.Target == lastCastTarget && hero.Auras.HasAura(Buff, dmg.Timestamp)) hero.Auras.ConsumeStack(Buff, dmg.Timestamp);
            });
        }
    }
}
