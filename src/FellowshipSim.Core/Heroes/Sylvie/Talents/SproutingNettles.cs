namespace FellowshipSim.Core.Heroes.Sylvie.Talents;

public partial class SproutingNettles : Talent
{
    public static readonly ProcKey ProcKey = ProcKey.Of("sprouting_nettles");
    public const int BuffEffectId = 1419;

    public static readonly AuraDef Buff = AuraDef.Effect(TalentName, BuffEffectId) with { IsProc = true };

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var sylvie = (Sylvie)hero;
        var ppm = new RealPpm(ProcKey, Tuned.PPM);
        sylvie.Nettlebolt.CritChanceBonus += Tuned.AdditionalCrit;
        sylvie.FlutterflyHealed += (ctx, _, _) =>
        {
            if (ppm.Roll(hero, ctx)) hero.Auras.Apply(Buff, ctx.CurrentTime);
        };
        var hadProcAtStart = false;
        hero.OnCastStarted += (ability, _, now) =>
        {
            if (ability == sylvie.Nettlebolt) hadProcAtStart = hero.Auras.HasAura(Buff, now);
        };
        sylvie.Nettlebolt.BoltsOfCast = ctx =>
        {
            if (!hadProcAtStart || !hero.Auras.HasAura(Buff, ctx.CurrentTime)) return 1;
            hero.Auras.Remove(Buff, ctx.CurrentTime);
            return 1 + Tuned.AdditionalProjectiles;
        };
    }
}
