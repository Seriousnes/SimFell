namespace FellowshipSim.Core.Heroes.Mara.Abilities;

public readonly record struct BleedApplication(EnemyTarget Target, PeriodicEffect Effect, double DurationSeconds, double PeriodScaler, bool IsCopy);
