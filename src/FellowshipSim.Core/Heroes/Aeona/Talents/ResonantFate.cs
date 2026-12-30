namespace FellowshipSim.Core.Heroes.Aeona.Talents;

public partial class ResonantFate : Talent
{
    public const int StacksEffectId = 2584;
    public const int ReductionEffectId = 3259;
    public const int ExhaustedEffectId = 2586;
    public const int StacksToConsume = 100;
    public const double OverhealShare = 0.25;

    public static readonly AuraDef Stacks = AuraDef.Tuned(t => AuraDef.Effect(TalentName, StacksEffectId, maxStacks: t.Of<Tuning>().StacksToConsume));
    public static readonly AuraDef Reduction = AuraDef.Tuned(t => AuraDef.Effect(TalentName + ": Damage Reduction", ReductionEffectId,
        t.Of<Tuning>().OverhealToDamageReductionDuration,
        modifiers: StatModifier.More(StatType.IncomingDamageMultiplier, t.Of<Tuning>().OverhealToDamageReductionIncomingDamageMultiplier)));
    public static readonly AuraDef Exhausted = AuraDef.Tuned(t => AuraDef.Effect("Resonant Fate: Exhausted", ExhaustedEffectId, t.Of<Tuning>().TalentCooldown));

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var aeona = (Aeona)hero;
        var gathered = 0.0;
        aeona.PassiveAuras.Add(Stacks);
        aeona.FightBegun += _ => gathered = 0.0;
        aeona.Relayed += (ctx, done) =>
        {
            var now = ctx.CurrentTime;
            if (done.Overheal <= 0 || aeona.Auras.HasAura(Exhausted, now)) return;
            var most = Tuned.MaxIntellectCoefficient * aeona.Stats.PrimaryStat;
            gathered = Math.Min(most, gathered + Tuned.OverhealShare * done.Overheal);
            var stacks = gathered >= most ? Tuned.StacksToConsume : (int)Math.Floor(Tuned.StacksToConsume * gathered / most);
            if (stacks > 1) aeona.Auras.Apply(Stacks, now, setStacks: stacks);
        };
        aeona.AmendFate.Amended += (ctx, member, cleansed) =>
        {
            var now = ctx.CurrentTime;
            if (cleansed <= 0 || aeona.Auras.HasAura(Exhausted, now) || aeona.Auras.GetStacks(Stacks, now) < Tuned.StacksToConsume) return;
            gathered = 0.0;
            aeona.Auras.Apply(Stacks, now, setStacks: 1);
            member.Actor.Auras.Apply(Reduction, now);
            aeona.Auras.Apply(Exhausted, now);
        };
    }
}
