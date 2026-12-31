using FellowshipSim.Core.Heroes.Mara.Abilities;

namespace FellowshipSim.Core.Heroes.Mara.Talents;

public partial class GushingBlood : Talent
{
    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var mara = (Mara)hero;
        mara.Hemorrhage.ReapplicationTargets = (ctx, target) => hero.Auras.HasAura(MaidenOfDeath.Buff, ctx.CurrentTime) ? CopyTargets(ctx, mara.Hemorrhage, target) : null;
        mara.Hemorrhage.TargetMultipliers.Add((enemy, ctx) => mara.SeethingPoison.IsOn(enemy, ctx) ? Tuned.ChargedDoubleAttackBuilderPoisonBleedMultiplier : 1.0);
    }

    private IEnumerable<EnemyTarget> CopyTargets(SimulationContext ctx, Hemorrhage bleed, EnemyTarget struck)
    {
        var withoutBleedFirst = ctx.ActiveEnemiesExcept(struck).OrderBy(e => bleed.IsOn(e, ctx)).Take(Tuned.AdditionalMaxTargets).ToList();
        return ctx.Outcomes.SelectApplicationTargets(bleed.DamageLogId, withoutBleedFirst, ctx).Where(e => !e.IsSleeping);
    }
}
