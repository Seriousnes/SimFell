namespace FellowshipSim.Engine.Replay;

internal static class LoggedEffectHits
{
    public const int FallDamageEffectId = 7;

    public const int BindingIceEffectId = 51;

    public const int BloodShardsAbilityId = 148;

    public const int BloodShardsEffectId = 57;

    public const int BurningEffectId = 144;

    public const int IceColdWaterEffectId = 150;

    public const int ChannelRitualAbilityId = 1429;

    public const int ChannelRitualEffectId = 232;

    public const int CelestialBurstAbilityId = 457;

    public const int CelestialBurstEffectId = 528;

    public const int ExplosiveDeathAbilityId = 539;

    public const int ExplosiveDeathEffectId = 637;

    public const int FreezingPoolEffectId = 846;

    public const int VexiraFallDamageEffectId = 2135;

    public const int StormShieldLightningStrikeAbilityId = 1946;

    public const int StormShieldLightningStrikeEffectId = 2701;

    public const int BurstingBloodEffectId = 2994;

    private static readonly Dictionary<int, CreatureAbilityHit> ByLogId = new()
    {
        [LogIds.Effect(FallDamageEffectId)] = Hit(FallDamageEffectId, DamageSchool.Physical, EffectCalculationPresets.Empty),
        [LogIds.Effect(BindingIceEffectId)] = Hit(BindingIceEffectId, DamageSchool.Magic, EffectCalculationPresets.EnemyMagicalArea),
        [BloodShardsAbilityId] = Hit(BloodShardsEffectId, DamageSchool.Magic, EffectCalculationPresets.EnemyMagicalDirect),
        [LogIds.Effect(BurningEffectId)] = Hit(BurningEffectId, DamageSchool.Magic, EffectCalculationPresets.FlatMagicalTargetScaling),
        [LogIds.Effect(IceColdWaterEffectId)] = Hit(IceColdWaterEffectId, DamageSchool.Magic, EffectCalculationPresets.FlatTrue),
        [ChannelRitualAbilityId] = Hit(ChannelRitualEffectId, DamageSchool.Magic, EffectCalculationPresets.EnemyMagicalArea),
        [CelestialBurstAbilityId] = Hit(CelestialBurstEffectId, DamageSchool.Magic, EffectCalculationPresets.EnemyMagicalArea),
        [ExplosiveDeathAbilityId] = Hit(ExplosiveDeathEffectId, DamageSchool.Physical, EffectCalculationPresets.EnemyPhysicalArea),
        [LogIds.Effect(FreezingPoolEffectId)] = Hit(FreezingPoolEffectId, DamageSchool.Magic, EffectCalculationPresets.EnemyMagicalArea),
        [LogIds.Effect(VexiraFallDamageEffectId)] = Hit(VexiraFallDamageEffectId, DamageSchool.Physical, EffectCalculationPresets.FlatPhysicalTargetScaling),
        [StormShieldLightningStrikeAbilityId] = Hit(StormShieldLightningStrikeEffectId, DamageSchool.Magic, EffectCalculationPresets.EnemyMagicalDirect),
        [LogIds.Effect(BurstingBloodEffectId)] = Hit(BurstingBloodEffectId, DamageSchool.Physical, EffectCalculationPresets.EnemyMagicalArea),
    };

    public static CreatureAbilityHit? Of(int logId) => ByLogId.GetValueOrDefault(logId);

    private static CreatureAbilityHit Hit(int effectId, DamageSchool school, EffectCalculationPreset preset) =>
        new() { EffectId = effectId, School = school, CalculationPreset = preset.Name };
}
