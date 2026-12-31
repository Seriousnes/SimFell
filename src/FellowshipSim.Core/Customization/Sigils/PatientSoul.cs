namespace FellowshipSim.Core.Customization.Sigils;

public partial class PatientSoul : Sigil
{
    public const int BuffEffectId = 2149;

    public const int PersistingBuffEffectId = 2150;

    public const double MaxHealthMultiplier = 1.05;

    public const double Uptime = 1.0;

    private static readonly SimTime StandAndMoveCycle = SimTime.FromSeconds(60.0);

    public static readonly AuraDef Buff = AuraDef.Effect("Patient Soul", BuffEffectId);

    public static readonly AuraDef PersistingBuff = AuraDef.Effect("Patient Soul", PersistingBuffEffectId);

    public override int Id => SigilId;
    public override string Name => SigilName;

    public override void Bind(Hero hero)
    {
        var expertise = StatModifier.Add(StatType.ExpertiseRating, ForRank(Tuned.BuffAdditionalExpertiseRatingByRank));
        var maxHealth = StatModifier.More(StatType.MaxHealth, Tuned.MaxHealthMultiplier);
        hero.LoggedSituationalAuras.Add(PersistingBuff.WithModifiers(expertise, maxHealth));
        if (Tuned.Uptime >= 1) hero.SituationalAuras.Add(Buff.WithModifiers(expertise, maxHealth));
        else if (Tuned.Uptime > 0) BindPartialUptime(hero, expertise);
    }

    private void BindPartialUptime(Hero hero, StatModifier expertise)
    {
        var meanMaxHealth = 1.0 + (Tuned.MaxHealthMultiplier - 1.0) * Tuned.Uptime;
        hero.PassiveAuras.Add(AuraDef.Internal("Patient Soul mean max health", 0, 1, StatModifier.More(StatType.MaxHealth, meanMaxHealth)));
        var buff = Buff.WithModifiers(expertise) with { KeepsOnDeath = true };
        var standing = SimTime.FromSeconds(StandAndMoveCycle.TotalSeconds * Tuned.Uptime);
        var moving = StandAndMoveCycle - standing;
        hero.FightBegun += ctx =>
        {
            var place = SimTime.FromSeconds(ctx.Outcomes.RollDelay(StandAndMoveCycle.TotalSeconds, ctx));
            if (place < standing) Stand(ctx, standing - place);
            else ctx.Schedule(StandAndMoveCycle - place, StandAgain, SigilName);
        };

        void StandAgain(SimulationContext ctx) => Stand(ctx, standing);

        void Stand(SimulationContext ctx, SimTime duration)
        {
            hero.Auras.Apply(buff, ctx.CurrentTime);
            ctx.Schedule(duration, Move, SigilName);
        }

        void Move(SimulationContext ctx)
        {
            hero.Auras.Remove(buff, ctx.CurrentTime);
            ctx.Schedule(moving, StandAgain, SigilName);
        }
    }
}
