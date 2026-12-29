using FellowshipSim.Core.Heroes.Xavian.Abilities;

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
        hero.Register(dot.Debuff);
        hero.FightBegun += _ => _hot = null;
        xavian.BrilliantFlash.Dealt += (ctx, enemy, dealt) => dot.Apply(ctx, enemy, dealt * Tuned.DotHotDirectValueToPeriodicValueScaler);
        xavian.BrilliantFlash.SelfHealed += (ctx, done) => AddHeal(ctx, xavian, done.Raw * Tuned.DotHotDirectValueToPeriodicValueScaler);
    }

    private PeriodicValue? _hot;

    private void AddHeal(SimulationContext ctx, Xavian xavian, double amount)
    {
        if (amount <= 0 || Tuned.DotHotDuration <= 0) return;
        if (_hot is { } running && running.AddTo(ctx, amount)) return;
        var hot = new PeriodicValue(Tuned.DotHotPeriod, Tuned.DotHotDuration);
        hot.Start(amount, ctx.CurrentTime);
        _hot = hot;
        hot.Effect = PeriodicEffect.BeginHasted(ctx, xavian, TalentName, Tuned.DotHotDuration, Tuned.DotHotPeriod, tickOnStart: false,
            partialFinalTick: true,
            onTick: (c, fraction) =>
            {
                if (c.HeroMember.Health.IsDead)
                {
                    hot.Effect?.Stop(c);
                    return;
                }
                c.ApplyHeal(xavian, xavian.BrilliantFlash, c.HeroMember, hot.PerTick * fraction, canCrit: false, 0.0, 1.0, 0.0, periodic: true,
                    LogIds.Effect(HotEffectId));
            });
    }
}
