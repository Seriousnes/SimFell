namespace FellowshipSim.Core.Engine;

public readonly record struct DtpsTotals(
    double Amount,
    double Absorbed,
    double Staggered,
    double OthersAbsorbed,
    double Mitigated,
    double SelfDamage,
    double SelfHealingDeducted,
    double ActiveSeconds);
