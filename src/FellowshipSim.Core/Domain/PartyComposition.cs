namespace FellowshipSim.Core.Domain;

public readonly record struct PartyComposition(int Tanks, int Healers, int Dps)
{
    public const int Size = 4;

    public const string HeroDamageAuraName = "Party composition: damage";

    public const string HealingTakenAuraName = "Party composition: healing taken";

    public const string NoTankAuraName = "No tank";

    public const int HeroDamageEffectId = 3198;

    public const int HealingTakenEffectId = 3199;

    public const int NoTankEffectId = 3203;

    public static PartyComposition Default { get; } = new(Tanks: 1, Healers: 1, Dps: 2);

    private static readonly double[] EnemyHealthByTanks =
    [
        PartyScaling.EnemyHealthModifierLevel0Multiplier, PartyScaling.EnemyHealthModifierLevel1Multiplier, PartyScaling.EnemyHealthModifierLevel2Multiplier,
        PartyScaling.EnemyHealthModifierLevel3Multiplier, PartyScaling.EnemyHealthModifierLevel4Multiplier,
    ];

    private static readonly double[] EnemyPrimaryStatByDps =
    [
        PartyScaling.EnemyPrimaryStatModifierLevel0Multiplier, PartyScaling.EnemyPrimaryStatModifierLevel1Multiplier,
        PartyScaling.EnemyPrimaryStatModifierLevel2Multiplier, PartyScaling.EnemyPrimaryStatModifierLevel3Multiplier,
        PartyScaling.EnemyPrimaryStatModifierLevel4Multiplier,
    ];

    private static readonly double[] HeroDamageByHealers =
    [
        PartyScaling.PlayerDamageModifierLevel0Multiplier, PartyScaling.PlayerDamageModifierLevel1Multiplier, PartyScaling.PlayerDamageModifierLevel2Multiplier,
        PartyScaling.PlayerDamageModifierLevel3Multiplier, PartyScaling.PlayerDamageModifierLevel4Multiplier,
    ];

    private static readonly double[] HealingTakenByHealers =
    [
        PartyScaling.PlayerHealingTakenModifierLevel0Multiplier, PartyScaling.PlayerHealingTakenModifierLevel1Multiplier,
        PartyScaling.PlayerHealingTakenModifierLevel2Multiplier, PartyScaling.PlayerHealingTakenModifierLevel3Multiplier,
        PartyScaling.PlayerHealingTakenModifierLevel4Multiplier,
    ];

    private static readonly double[] EnemyDamageTakenAmpByHealers =
    [
        PartyScaling.NoDpsBonusEnemyDamageTakenAmpRelativeToHealthPercentLevel0, PartyScaling.NoDpsBonusEnemyDamageTakenAmpRelativeToHealthPercentLevel1,
        PartyScaling.NoDpsBonusEnemyDamageTakenAmpRelativeToHealthPercentLevel2, PartyScaling.NoDpsBonusEnemyDamageTakenAmpRelativeToHealthPercentLevel3,
        PartyScaling.NoDpsBonusEnemyDamageTakenAmpRelativeToHealthPercentLevel4,
    ];

    public int Count => Tanks + Healers + Dps;

    public bool IsDefault => this == Default;

    public bool IsValid => Tanks >= 0 && Healers >= 0 && Dps >= 0 && Count == Size;

    public double EnemyHealth => EnemyHealthByTanks[Tanks];

    public double EnemyPrimaryStat => EnemyPrimaryStatByDps[Dps];

    public double HeroDamage => HeroDamageByHealers[Healers];

    public double HealingTaken => HealingTakenByHealers[Healers];

    public double EnemyDamageTakenAmp => EnemyDamageTakenAmpByHealers[Healers];

    public bool NoTank => Tanks == 0;

    public static PartyComposition Of(IEnumerable<Role> roles)
    {
        var composition = new PartyComposition(0, 0, 0);
        foreach (var role in roles) composition = composition.With(role);
        return composition;
    }

    public PartyComposition With(Role role) => role switch
    {
        Role.Tank => this with { Tanks = Tanks + 1 },
        Role.Healer => this with { Healers = Healers + 1 },
        _ => this with { Dps = Dps + 1 },
    };

    public int CountOf(Role role) => role switch
    {
        Role.Tank => Tanks,
        Role.Healer => Healers,
        _ => Dps,
    };

    public static double EnemyDamageTakenFactor(double amp, double healthFraction) => 1.0 + (1.0 - healthFraction) * amp;

    public static double NoTankMultiplier(double atMin, double atMax, double minDifficulty, double maxDifficulty, int difficulty)
    {
        var low = Math.Round(minDifficulty);
        var alpha = Math.Clamp((difficulty - low) / Math.Max(Math.Round(maxDifficulty) - low, 1.0), 0.0, 1.0);
        return atMin + (atMax - atMin) * alpha;
    }

    public static double NoTankPhysical(int difficulty) => NoTankMultiplier(
        PartyScaling.NoTankBonusPlayerIncomingPhysicalDamageMultiplierMultAtMinDungeonDifficulty,
        PartyScaling.NoTankBonusPlayerIncomingPhysicalDamageMultiplierMultAtMaxDungeonDifficulty,
        PartyScaling.NoTankBonusPlayerIncomingPhysicalDamageMultiplierMinDungeonDifficulty,
        PartyScaling.NoTankBonusPlayerIncomingPhysicalDamageMultiplierMaxDungeonDifficulty, difficulty);

    public static double NoTankMagic(int difficulty) => NoTankMultiplier(
        PartyScaling.NoTankBonusPlayerIncomingMagicDamagenMultiplierMultAtMinDungeonDifficulty,
        PartyScaling.NoTankBonusPlayerIncomingMagicDamagenMultiplierMultAtMaxDungeonDifficulty,
        PartyScaling.NoTankBonusPlayerIncomingMagicDamagenMultiplierMinDungeonDifficulty,
        PartyScaling.NoTankBonusPlayerIncomingMagicDamagenMultiplierMaxDungeonDifficulty, difficulty);

    public static double NoTankArea(int difficulty) => NoTankMultiplier(
        PartyScaling.NoTankBonusPlayerIncomingAreaOfEffectDamagenMultiplierMultAtMinDungeonDifficulty,
        PartyScaling.NoTankBonusPlayerIncomingAreaOfEffectDamagenMultiplierMultAtMaxDungeonDifficulty,
        PartyScaling.NoTankBonusPlayerIncomingAreaOfEffectDamagenMultiplierMinDungeonDifficulty,
        PartyScaling.NoTankBonusPlayerIncomingAreaOfEffectDamagenMultiplierMaxDungeonDifficulty, difficulty);

    public IEnumerable<AuraDef> HeroAuras(int difficulty)
    {
        if (IsDefault) yield break;
        yield return AuraDef.Effect(HeroDamageAuraName, HeroDamageEffectId, modifiers: StatModifier.More(StatType.DamageScale, HeroDamage)) with { KeepsOnDeath = true };
        yield return AuraDef.Effect(HealingTakenAuraName, HealingTakenEffectId,
            modifiers: [StatModifier.More(StatType.IncomingHealMultiplier, HealingTaken), StatModifier.More(StatType.IncomingAbsorptionMultiplier, HealingTaken)]) with { KeepsOnDeath = true };
        if (NoTank)
        {
            yield return AuraDef.Effect(NoTankAuraName, NoTankEffectId, modifiers:
            [
                StatModifier.More(StatType.PhysicalIncomingDamageMultiplier, NoTankPhysical(difficulty)),
                StatModifier.More(StatType.MagicalIncomingDamageMultiplier, NoTankMagic(difficulty)),
                StatModifier.More(StatType.AoeIncomingDamageMultiplier, NoTankArea(difficulty)),
            ]) with { KeepsOnDeath = true };
        }
    }
}
