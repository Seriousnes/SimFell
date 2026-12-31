namespace FellowshipSim.Core.Heroes.Rime.Abilities;

public readonly record struct CometStrike(EnemyTarget Target, double Damage, double CritChance, double CritMultiplier, IReadOnlyList<EnemyTarget> EnemiesAtCast);
