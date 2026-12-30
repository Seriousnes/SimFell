using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Heroes.Vigour.Talents;

public partial class EnduringLight : Talent
{
    public const int HotEffectId = 2451;

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var circle = ((Vigour)hero).CircleOfLight;
        var hot = new AccumulatingHot(hero, TalentName, Tuned.HotDuration, Tuned.HotPeriod, GamePeriodicEffects.HasteByEffect[HotEffectId],
            (ctx, member, amount) => circle.HealAmount(ctx, member, amount, periodic: true));
        circle.Healed += (ctx, done, member) => hot.Add(ctx, member, (done.Amount + done.Overheal) * Tuned.HealToHotScaler);
    }
}
