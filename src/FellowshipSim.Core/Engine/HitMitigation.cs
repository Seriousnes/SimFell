namespace FellowshipSim.Core.Engine;

public readonly record struct HitMitigation(double Unmitigated, double Armor, double Avoidance, double Blocked, double Remaining);
