namespace FellowshipSim.Core.Domain;

public readonly record struct DamageTaken(double Unmitigated, double Mitigated, double Blocked, double Absorbed, double Amount,
    IncomingHitOutcome Outcome, double Avoided = 0, double Debuffed = 0, double Armor = 0, double Avoidance = 0, double DamageReduction = 0,
    double Staggered = 0, double OthersAbsorbed = 0, double HitReduced = 0);
