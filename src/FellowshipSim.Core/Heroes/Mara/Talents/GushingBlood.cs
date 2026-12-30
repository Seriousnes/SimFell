using FellowshipSim.Core.Heroes.Mara.Abilities;

namespace FellowshipSim.Core.Heroes.Mara.Talents;

public partial class GushingBlood : Talent
{
    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var mara = (Mara)hero;
        mara.Hemorrhage.ApplicationListeners.Add((ctx, application) =>
        {
            if (application.IsCopy || !hero.Auras.HasAura(MaidenOfDeath.Buff, ctx.CurrentTime)) return;
            var others = ctx.ActiveEnemiesExcept(application.Target).OrderBy(e => mara.Hemorrhage.IsOn(e, ctx)).Take(Tuned.AdditionalMaxTargets);
            mara.Hemorrhage.Spread(ctx, application, others.ToList());
        });
        mara.Hemorrhage.TargetMultipliers.Add((enemy, ctx) => mara.SeethingPoison.IsOn(enemy, ctx) ? Tuned.ChargedDoubleAttackBuilderPoisonBleedMultiplier : 1.0);
    }
}
