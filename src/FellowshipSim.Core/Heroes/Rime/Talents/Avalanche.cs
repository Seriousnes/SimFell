using FellowshipSim.Core.Heroes.Rime.Abilities;

namespace FellowshipSim.Core.Heroes.Rime.Talents;

public partial class Avalanche : Talent
{
    public double AnyExtraChance => Tuned.MultiStrikeChanceToStrikeTwice + Tuned.MultiStrikeChanceToStrikeTrice;
    public double SecondExtraChance => Tuned.MultiStrikeChanceToStrikeTrice / AnyExtraChance;
    public const int CometsFromStrikingTwice = 1;
    public const int CometsFromStrikingTrice = 2;
    public static readonly ProcKey ProcKey = ProcKey.Of("avalanche");
    public static readonly ProcKey SecondProcKey = ProcKey.Of("avalanche_second");
    public static readonly ProcKey RisingTalonsProcKey = ProcKey.Of("avalanche_rising_talons");
    public static readonly ProcKey RisingTalonsSecondProcKey = ProcKey.Of("avalanche_rising_talons_second");

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var comet = hero.GetAbility<IceComet>();
        if (comet == null) return;
        comet.Struck += (ctx, strike) =>
        {
            var extra = RollExtraComets(ctx, ProcKey, SecondProcKey);
            for (var pulse = 1; pulse <= extra; pulse++) comet.Repeat(ctx, strike, pulse);
        };
        if (hero.GetAbility<RisingTalons>() is not { } talons) return;
        talons.Cast += (ctx, target) =>
        {
            var extra = RollExtraComets(ctx, RisingTalonsProcKey, RisingTalonsSecondProcKey);
            if (extra > 0) comet.FreeCast(ctx, target, source: this, countsAsCast: false, comet.FreeImpactDelaySeconds, extra);
        };
    }

    private int RollExtraComets(SimulationContext ctx, ProcKey anyKey, ProcKey secondKey)
    {
        if (!ctx.Outcomes.RollProc(anyKey, AnyExtraChance, ctx)) return 0;
        return (int)(ctx.Outcomes.RollProc(secondKey, SecondExtraChance, ctx) ? Tuned.CometsFromStrikingTrice : Tuned.CometsFromStrikingTwice);
    }
}
