namespace FellowshipSim.Core.Engine;

public sealed record DamageTakenReport(
    string Name,
    int Id,
    string Creature,
    double Hits,
    double Unmitigated,
    double Mitigated,
    double Blocked,
    double Absorbed,
    double Amount,
    double Misses,
    double Dodges,
    double Parries,
    double Blocks,
    double Crits,
    double Share,
    double Avoided = 0,
    double Debuffed = 0,
    double Armor = 0,
    double Avoidance = 0,
    double DamageReduction = 0);
