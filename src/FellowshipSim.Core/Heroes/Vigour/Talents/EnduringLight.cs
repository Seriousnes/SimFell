namespace FellowshipSim.Core.Heroes.Vigour.Talents;

public partial class EnduringLight : Talent
{
    public const int HotEffectId = 2451;

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var circle = ((Vigour)hero).CircleOfLight;
        var hot = new AccumulatingHot(hero, circle, TalentName, HotEffectId, Tuned.HotDuration, Tuned.HotPeriod);
        circle.Healed += (ctx, done, member) => hot.Add(ctx, member, done.Raw * Tuned.HealToHotScaler);
    }
}
