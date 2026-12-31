using FellowshipSim.Core.Heroes.Meiko.Abilities;

namespace FellowshipSim.Core.Heroes.Meiko.Talents;

public partial class PerfectStorm : Talent
{
    private static readonly TallyName TalentTallyName = TallyName.Of(TalentName);

    public static readonly ProcKey ProcKey = ProcKey.Of("perfect_storm");
    public const int DamageId = 2310;
    public const double MostHasteMultiplier = 2.0;

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        if (hero is not Meiko meiko || hero.GetAbility<LashingStormkick>() is not { } lashing) return;
        lashing.Kicked += (ctx, target, multiplier) =>
        {
            var chance = Tuned.Chance * Math.Min(1.0 + hero.GetHaste(ctx.CurrentTime), Tuned.MostHasteMultiplier);
            if (!meiko.PerfectStormRepeat.Roll(ctx, ProcKey, chance, target)) return;
            ctx.Schedule(SimTime.FromSeconds(Tuned.DelayBetweenStrikes),
                c => lashing.Kick(c, target, multiplier * Tuned.DamageMultiplier, DamageId, TalentTallyName), TalentName);
        };
    }
}
