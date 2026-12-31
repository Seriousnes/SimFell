namespace FellowshipSim.Core.Customization.RelicPassives;

public partial class AccursedTrophy : RelicPassive
{
    public const int EffectId = 3269;

    public const double DurationSeconds = 20.0;

    public const double PrimaryStatBonus = 1.2;

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect("Drakheim's Absolution", EffectId,
        t.Of<Tuning>().DurationSeconds, int.MaxValue,
        modifiers: StatModifier.More(StatType.PrimaryAttribute, t.Of<Tuning>().PrimaryStatBonus)));

    public override int Id => RelicPassiveId;
    public override string Name => RelicPassiveName;
    public override IReadOnlyList<RelicItem> Items => RelicPassiveItems;

    public override void Bind(Hero hero)
    {
        var buff = Tunings.Aura(Buff);
        var applicationTime = buff.Duration + SimTime.FromSeconds(buff.ExpiryLagSeconds);
        hero.OnCastCompleted += (ability, _, now) =>
        {
            if (ability.Category != AbilityCategory.Spirit) return;
            hero.Auras.Apply(buff, now);
            if (buff.Duration != SimTime.Infinite) hero.SimContext?.ScheduleAt(now + applicationTime, ctx => EndApplication(hero, buff, now, ctx.CurrentTime), buff.Name);
        };
    }

    private static void EndApplication(Hero hero, AuraDef buff, SimTime appliedAt, SimTime now)
    {
        if (hero.Auras.Get(buff, now) is { Stacks: > 1 } aura && aura.AppliedAt <= appliedAt) hero.Auras.ConsumeStack(buff, now);
    }
}
