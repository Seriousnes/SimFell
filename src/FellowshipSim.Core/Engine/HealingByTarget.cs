namespace FellowshipSim.Core.Engine;

public sealed record HealingByTarget(
    double SelfHealing,
    double SelfOverheal,
    double SelfAbsorbed,
    double OtherHealing,
    double OtherOverheal,
    double OtherAbsorbed,
    double AbsorbApplied,
    double UndamagedHealing,
    double UndamagedOverheal,
    double UndamagedAbsorbApplied,
    double? SelfOverhealShare,
    double? OtherOverhealShare);
