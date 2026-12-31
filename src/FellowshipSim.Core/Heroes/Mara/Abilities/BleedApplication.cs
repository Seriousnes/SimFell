namespace FellowshipSim.Core.Heroes.Mara.Abilities;

public readonly record struct BleedApplication(EnemyTarget Target, double DurationSeconds, double PeriodScaler);
