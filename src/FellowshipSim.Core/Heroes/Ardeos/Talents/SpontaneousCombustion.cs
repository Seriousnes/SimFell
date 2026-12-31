using FellowshipSim.Core.Heroes.Ardeos.Abilities;

namespace FellowshipSim.Core.Heroes.Ardeos.Talents;

public partial class SpontaneousCombustion : Talent
{
    public const double ChancePerBaseCritStep = 0.01;

    public static readonly ProcKey SearingBlazeProcKey = ProcKey.Of("spontaneous_combustion_searing_blaze");
    public static readonly ProcKey AgonizingBlazeProcKey = ProcKey.Of("spontaneous_combustion_agonizing_blaze");
    public static readonly ProcKey EngulfingFlamesProcKey = ProcKey.Of("spontaneous_combustion_engulfing_flames");

    private readonly ControlledRandomBool _tickRolls = new();

    public override string Name => TalentName;
    public override int Id => TalentId;

    public double TickChance => Tuned.Chance + Math.Floor(StatBlock.BaseCritChance / Tuned.ExtraPerCritPercentage) * Tuned.ChancePerBaseCritStep;

    public override void Bind(Hero hero)
    {
        hero.FightBegun += _ => _tickRolls.Reset();
        if (hero.GetAbility<SearingBlaze>()?.Dot is { } searing)
        {
            searing.TickCritChanceBonuses.Add((ctx, instance) => ExtraCrit(ctx, instance, searing.StacksPerTick > 0 ? AgonizingBlazeProcKey : SearingBlazeProcKey));
        }
        if (hero.GetAbility<EngulfingFlames>()?.Dot is { } engulfing)
        {
            engulfing.TickCritChanceBonuses.Add((ctx, instance) => ExtraCrit(ctx, instance, EngulfingFlamesProcKey));
        }
    }

    private double ExtraCrit(SimulationContext ctx, DotInstance instance, ProcKey procKey) =>
        _tickRolls.Roll(ctx, procKey, TickChance, instance.Target) ? Tuned.CritChanceAdded : 0.0;
}
