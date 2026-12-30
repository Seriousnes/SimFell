namespace FellowshipSim.Core.Heroes.Vigour.Talents;

public partial class DivineLight : Talent
{
    public const int BuffEffectId = 3103;
    public const int BuffMaxStacks = 4;
    public const int ProcEffectId = 3104;
    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect(TalentName, BuffEffectId, maxStacks: t.Of<Tuning>().BuffMaxStacks));
    public static readonly AuraDef Proc = AuraDef.Effect("Divine Light: Proc", ProcEffectId);

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var vigour = (Vigour)hero;
        vigour.CircleOfLight.Empowerment = Proc;
        vigour.CircleOfLight.EmpoweredHealMultiplier = Tuned.PowerMultiplier;
        vigour.CircleOfLight.EmpowermentSpent += ctx => vigour.Auras.Remove(Buff, ctx.CurrentTime);
        vigour.RadiantBlast.Blasted += ctx =>
        {
            var now = ctx.CurrentTime;
            if (vigour.Auras.HasAura(Proc, now)) return;
            vigour.Auras.Apply(Buff, now);
            if (vigour.Auras.GetStacks(Buff, now) >= Tuned.StacksAtProc) vigour.Auras.Apply(Proc, now);
        };
    }
}
