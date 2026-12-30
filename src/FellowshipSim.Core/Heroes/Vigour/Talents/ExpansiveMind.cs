namespace FellowshipSim.Core.Heroes.Vigour.Talents;

public partial class ExpansiveMind : Talent
{
    public static readonly ProcKey ProcKey = ProcKey.Of("expansive_mind");
    public const int BuffEffectId = 1294;

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect(TalentName, BuffEffectId, t.Of<Tuning>().ManaRegenBuffDuration,
        modifiers: StatModifier.Add(StatType.Spirit, t.Of<Tuning>().ManaRegenBuffStatBonusIncrease)) with { IsProc = true });

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var vigour = (Vigour)hero;
        var ppm = new RealPpm(ProcKey, Tuned.ManaRegenBuffPPM);
        var application = 0;
        vigour.Dawnflare.Cast += ctx =>
        {
            if (!ppm.Roll(hero, ctx)) return;
            hero.Auras.Apply(Buff, ctx.CurrentTime);
            var mine = ++application;
            ScheduleTick(ctx, PeriodicEffect.ServerFrameSeconds);
            var period = Tuned.ManaRegenBuffTickInterval / (1.0 + hero.GetHaste(ctx.CurrentTime));
            for (var t = period; t <= Tuned.ManaRegenBuffDuration + Tolerance.Comparison; t += period) ScheduleTick(ctx, t);

            void ScheduleTick(SimulationContext context, double seconds) => context.Schedule(SimTime.FromSeconds(seconds), c =>
            {
                if (mine == application) vigour.GainMana(Tuned.ManaRegenBuffManaRegenPerTickInPercentage * vigour.ManaMax, c);
            }, TalentName);
        };
    }
}
