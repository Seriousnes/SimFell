namespace FellowshipSim.Core.Heroes.Helena.Talents;

public partial class SecondWind : Talent
{
    public const int BuffEffectId = 1215;
    public static readonly ProcKey ProcKey = ProcKey.Of("second_wind");

    public const int BuildUpStacks = 29;
    public const double MaxHealthSharePerStack = 0.01;

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect(TalentName, BuffEffectId, t.Of<Tuning>().ToughnessBuffDuration,
        modifiers: StatModifier.More(StatType.PrimaryAttributeMultiplier, t.Of<Tuning>().ToughnessBuffStrengthMultiplier)));

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        hero.AddDefensiveProc(ProcKey, (ctx, _) => hero.Auras.Apply(Buff, ctx.CurrentTime));
        if (hero is not Helena helena) return;
        var stacks = 0.0;
        var full = false;
        hero.FightBegun += _ =>
        {
            stacks = 0.0;
            full = false;
        };
        helena.ToughnessReduced += (amount, ctx) =>
        {
            if (hero.FollowsLog) return;
            if (hero.Auras.HasAura(Buff, ctx.CurrentTime)) return;
            if (full)
            {
                full = false;
                hero.Auras.Apply(Buff, ctx.CurrentTime);
                return;
            }
            stacks += amount / (Tuned.MaxHealthSharePerStack * ctx.HeroMember.Health.Max);
            if (stacks < Tuned.BuildUpStacks) return;
            stacks = 0.0;
            full = true;
        };
    }
}
