namespace FellowshipSim.Core.Engine;

public static class DamagePatternDefaults
{
    public static readonly IncomingHitKind BossAutoAttack =
        new("boss_auto_attack_tank", IncomingHitTarget.Tank, DamageSchool.Physical, "EnemyPhysicalAutoAttack", 337.9, 1.114, Phase: IncomingHitPhase.Boss, Spread: 2, IntervalSigma: 1.14, AutoAttack: true);

    public static readonly IncomingHitKind BossAutoAttackOnOthers =
        new("boss_auto_attack_not_tank", IncomingHitTarget.NotTank, DamageSchool.Physical, "EnemyPhysicalAutoAttack", 196.9, 20.718, Phase: IncomingHitPhase.Boss, Spread: 2, IntervalSigma: 1.13, AutoAttack: true);

    public static readonly IncomingHitKind BossPhysicalTankBuster =
        new("boss_tank_buster_physical", IncomingHitTarget.Tank, DamageSchool.Physical, "EnemyPhysicalDirect", 1231, 395.66, Phase: IncomingHitPhase.Boss, Spread: 0.55, IntervalSigma: 0.8);

    public static readonly IncomingHitKind BossTankBuster =
        new("boss_tank_buster_magic", IncomingHitTarget.Tank, DamageSchool.Magic, "EnemyMagicalArea", 1436.5, 98.919, Phase: IncomingHitPhase.Boss, Spread: 0.75, IntervalSigma: 0.53);

    public static readonly IncomingHitKind BossPhysicalHitOnTank =
        new("boss_physical_hit_tank", IncomingHitTarget.Tank, DamageSchool.Physical, "EnemyPhysicalAutoAttack", 257.2, 14.925, Phase: IncomingHitPhase.Boss, Spread: 2, IntervalSigma: 1.24);

    public static readonly IncomingHitKind BossPhysicalHit =
        new("boss_physical_hit_not_tank", IncomingHitTarget.NotTank, DamageSchool.Physical, "EnemyPhysicalArea", 284, 56.572, Phase: IncomingHitPhase.Boss, Spread: 2, IntervalSigma: 1.12);

    public static readonly IncomingHitKind BossSpellOnTank =
        new("boss_spell_tank", IncomingHitTarget.Tank, DamageSchool.Magic, "EnemyMagicalArea", 308, 29.385, Phase: IncomingHitPhase.Boss, Spread: 1.63, IntervalSigma: 1.04);

    public static readonly IncomingHitKind BossSpell =
        new("boss_spell_not_tank", IncomingHitTarget.NotTank, DamageSchool.Magic, "EnemyMagicalDirect", 320.4, 24.73, Phase: IncomingHitPhase.Boss, Spread: 2, IntervalSigma: 0.99);

    public static readonly IncomingHitKind BossAoe =
        new("boss_aoe", IncomingHitTarget.All, DamageSchool.Magic, "EnemyMagicalArea", 142.5, 11.83, Phase: IncomingHitPhase.Boss, Spread: 2, IntervalSigma: 1.29);

    public static readonly IncomingHitKind BossDotOnTank =
        new("boss_dot_tank", IncomingHitTarget.Tank, DamageSchool.Magic, "EnemyMagicalOT", 198.9, 48.02, Period: 1.5, Duration: 4.5, Phase: IncomingHitPhase.Boss, Spread: 2, IntervalSigma: 0.8);

    public static readonly IncomingHitKind BossDotOnAll =
        new("boss_dot_all", IncomingHitTarget.All, DamageSchool.Magic, "EnemyMagicalOT", 83.1, 87.64, Period: 1, Duration: 2, Phase: IncomingHitPhase.Boss, Spread: 1.77, IntervalSigma: 0.8);

    public static readonly IncomingHitKind BossDot =
        new("boss_dot_not_tank", IncomingHitTarget.NotTank, DamageSchool.Magic, "EnemyMagicalOT", 92.6, 9.376, Period: 1.5, Duration: 2, Phase: IncomingHitPhase.Boss, Spread: 2, IntervalSigma: 1.01);

    public static readonly IncomingHitKind TrashAutoAttack =
        new("trash_auto_attack_tank", IncomingHitTarget.Tank, DamageSchool.Physical, "EnemyPhysicalAutoAttack", 170.9, 0.469, Phase: IncomingHitPhase.Trash, Spread: 1.84, IntervalSigma: 1.34, AutoAttack: true);

    public static readonly IncomingHitKind TrashAutoAttackOnOthers =
        new("trash_auto_attack_not_tank", IncomingHitTarget.NotTank, DamageSchool.Physical, "EnemyPhysicalAutoAttack", 157.2, 5.277, Phase: IncomingHitPhase.Trash, Spread: 2, IntervalSigma: 1.26, AutoAttack: true);

    public static readonly IncomingHitKind TrashPhysicalHitOnTank =
        new("trash_physical_hit_tank", IncomingHitTarget.Tank, DamageSchool.Physical, "EnemyPhysicalAutoAttack", 248.3, 4.842, Phase: IncomingHitPhase.Trash, Spread: 2, IntervalSigma: 1.41);

    public static readonly IncomingHitKind TrashPhysicalHitOnTwo =
        new("trash_physical_hit_random_2", IncomingHitTarget.Random, DamageSchool.Physical, "EnemyPhysicalArea", 199.2, 41.846, Count: 2, Phase: IncomingHitPhase.Trash, Spread: 2, IntervalSigma: 1.21);

    public static readonly IncomingHitKind TrashPhysicalHit =
        new("trash_physical_hit_not_tank", IncomingHitTarget.NotTank, DamageSchool.Physical, "EnemyPhysicalDirect", 182.3, 16.828, Phase: IncomingHitPhase.Trash, Spread: 2, IntervalSigma: 1.39);

    public static readonly IncomingHitKind TrashSpellOnTank =
        new("trash_spell_tank", IncomingHitTarget.Tank, DamageSchool.Magic, "EnemyMagicalDirect", 320.9, 15.389, Phase: IncomingHitPhase.Trash, Spread: 1.03, IntervalSigma: 1.2);

    public static readonly IncomingHitKind TrashAoe =
        new("trash_aoe", IncomingHitTarget.All, DamageSchool.Magic, "EnemyMagicalArea", 162.9, 36.405, Phase: IncomingHitPhase.Trash, Spread: 2, IntervalSigma: 1.32);

    public static readonly IncomingHitKind TrashDot =
        new("trash_dot_all", IncomingHitTarget.All, DamageSchool.Magic, "EnemyMagicalOT", 68.8, 59.062, Period: 1, Duration: 2, Phase: IncomingHitPhase.Trash, Spread: 2, IntervalSigma: 1.1);

    public static IReadOnlyList<IncomingHitKind> Hits { get; } =
    [
        BossAutoAttack, BossAutoAttackOnOthers, BossPhysicalTankBuster, BossTankBuster, BossPhysicalHitOnTank, BossPhysicalHit, BossSpellOnTank, BossSpell, BossAoe,
        BossDotOnTank, BossDotOnAll, BossDot,
        TrashAutoAttack, TrashAutoAttackOnOthers, TrashPhysicalHitOnTank, TrashPhysicalHitOnTwo, TrashPhysicalHit, TrashSpellOnTank, TrashAoe,
        TrashDot,
    ];
}
