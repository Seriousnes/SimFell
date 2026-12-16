namespace FellowshipSim.Core.Engine;

public sealed record TankReport(
    double? SelfSustainShare,
    double SelfHealing,
    double SelfOverheal,
    double SelfAbsorbed,
    double DamageTaken,
    double Absorbed,
    MitigationReport Mitigation,
    double LethalTankBusters = 0,
    IReadOnlyList<DeathCauseReport>? LethalTankBustersByAbility = null,
    IReadOnlyList<DeathCauseReport>? MissedDefensives = null);
