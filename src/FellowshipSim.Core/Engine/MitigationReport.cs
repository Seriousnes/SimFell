namespace FellowshipSim.Core.Engine;

public sealed record MitigationReport(
    double Unmitigated,
    double Avoided,
    double Armor,
    double Avoidance,
    double Blocked,
    double DamageReduction,
    double Debuffed,
    double Absorbed,
    double Amount);
