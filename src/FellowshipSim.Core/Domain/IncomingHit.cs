namespace FellowshipSim.Core.Domain;

public readonly record struct IncomingHit(EnemyTarget Enemy, int AbilityId, string AbilityName, double Amount, DamageSchool School,
    EffectCalculationFlags Flags, bool Periodic = false, TallyName? AbilityTallyName = null, double EnemyDamageScale = 1.0,
    IncomingHitKind? Kind = null);
