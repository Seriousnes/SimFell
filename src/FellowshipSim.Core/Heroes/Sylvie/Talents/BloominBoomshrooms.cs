namespace FellowshipSim.Core.Heroes.Sylvie.Talents;

public partial class BloominBoomshrooms : Talent
{
    public const int HealEffectId = 2241;

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var shroom = ((Sylvie)hero).Shroomsplosion;
        shroom.TargetAllies(Tuned.AllyTargetHealMaxNumOfMinionsToAlly);
        shroom.Exploded += (ctx, member) =>
        {
            if (member is { Health.IsDead: false })
                shroom.Heal(ctx, member, Tuned.AllyTargetHealHealIntellectCoefficient, logId: LogIds.Effect(HealEffectId));
        };
    }
}
