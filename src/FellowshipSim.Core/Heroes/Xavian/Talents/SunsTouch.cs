using FellowshipSim.Core.Heroes.Xavian.Abilities;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Heroes.Xavian.Talents;

public partial class SunsTouch : Talent
{
    public const int DotEffectId = 2725;
    public const int HotEffectId = 2724;

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var xavian = (Xavian)hero;
        var dot = new XavianDot(xavian, DotEffectId, TalentName, Tuned.DotHotPeriod, Tuned.DotHotDuration);
        var hot = new AccumulatingHot(hero, TalentName, Tuned.DotHotDuration, Tuned.DotHotPeriod, GamePeriodicEffects.HasteByEffect[HotEffectId],
            (ctx, member, amount) => xavian.BrilliantFlash.HealAmount(ctx, member, amount, periodic: true));
        hero.Register(dot.Debuff);
        xavian.BrilliantFlash.Dealt += (ctx, enemy, dealt) => dot.Apply(ctx, enemy, dealt * Tuned.DotHotDirectValueToPeriodicValueScaler);
        xavian.BrilliantFlash.SelfHealed += (ctx, done) => hot.Add(ctx, ctx.HeroMember, done.Amount * Tuned.DotHotDirectValueToPeriodicValueScaler);
    }
}
