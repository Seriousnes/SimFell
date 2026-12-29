using FellowshipSim.Core.Heroes.Tariq.Abilities;

using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Core.Heroes.Tariq.Talents;

public partial class BloodAndThunder : Talent
{
    public const int TalentId = 74;
    public const string TalentName = "Blood & Thunder";
    public const double ProcChance = 0.20;
    public const double ActivationToLightningDelay = 0.2;
    public static readonly ProcKey ProcKey = ProcKey.Of("blood_and_thunder");

    public sealed partial class Tuning : RecordTuning;

    public Tuning Tuned => field ??= Tunings.Of<Tuning>();

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        if (hero.GetAbility<HeavyStrike>() is not { } heavyStrike || hero.GetAbility<ChainLightning>() is not { } chainLightning) return;
        var freeChain = new FreeChainLightning(hero, chainLightning, this, Tuned.ActivationToLightningDelay);
        heavyStrike.Struck += (ctx, target) =>
        {
            if (ctx.Outcomes.RollProc(ProcKey, Tuned.ProcChance, ctx, target)) freeChain.Cast(ctx, target);
        };
    }
}
