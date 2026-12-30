using FellowshipSim.Core.Heroes.Ardeos.Talents;
using FellowshipSim.Core.Overrides;

namespace FellowshipSim.Core.Heroes.Ardeos.Abilities;

public sealed partial class SearingBlazeDot : DamageOverTime
{
    public const int EffectId = 1820;
    public const int StackingEffectId = 1819;
    public const string EffectName = "Searing Blaze";
    public const double Coefficient = 0.64695;
    public const double PeriodSeconds = 2.0;
    public const double DurationSeconds = 30.0;
    public const double RefreshCarryover = 0.3;
    public const double CindersOverDuration = 15.0;

    public sealed partial class Tuning : RecordTuning;

    public Tuning Tuned => field ??= Tunings.Of<Tuning>();

    private readonly double _damagePerStack;

    public SearingBlazeDot(Ardeos owner) : base(owner, EffectId, EffectName,
        owner.Tunings.Of<Tuning>().PeriodSeconds, owner.Tunings.Of<Tuning>().DurationSeconds, DotStacking.Refresh)
    {
        var tuned = Tunings.Of<Tuning>();
        BaseCoefficient = Coefficient;
        _damagePerStack = owner.Tunings.Of<AgonizingBlaze.Tuning>().StackingBoostPerStackDamageIncrease;
        RefreshCarryoverFraction = tuned.RefreshCarryover;
        CindersPerTick = tuned.CindersOverDuration * tuned.PeriodSeconds / tuned.DurationSeconds;
    }

    public void GainStackEachTick(int maxStacks)
    {
        UseEffect(StackingEffectId);
        MaxStacks = maxStacks;
        StacksPerTick = 1;
        RefreshCarryoverFraction = 0.0;
    }

    public override double StackMultiplier(DotInstance dot) => 1.0 + _damagePerStack * dot.Stacks;
}
