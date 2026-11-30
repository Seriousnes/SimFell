namespace FellowshipSim.Core.Customization.Aspects;

/// <summary>
/// Aspect 51: "Your Weapon Ability grants you increased Main Stat and Damage Reduction for a duration equal to
/// a percentage by rank of your Weapon Ability's default cooldown."
/// </summary>
public partial class MartialInitiative : Aspect
{
    public const int BuffEffectId = 2174;
    public const double BuffPrimaryStat = 1.1;
    public const double BuffDamageTaken = 0.85;

    /// <summary>
    /// The share of the duration a refresh keeps of the time left: CRAbilitySystemGlobals
    /// <c>GameplayEffectRefreshDurationCarryOverLimit</c> (DefaultGame.ini; settings.json <c>effectDurationRefresh</c>), for an
    /// effect with <c>EffectLogic.CarryOverDuration</c> and no <c>EffectLogic.Proc</c> (effect 2174; the refresh routine
    /// 0x1452D7CD0 of build 26320967). Combat logs, a refresh lasts the duration and the time left, up to 1.3 x the duration
    /// (Sylvie, 3nm4cBv9ACQw7THd fight 7, 6.4 s: refreshes of 8.192 s with 1.76 s left at 29.516, 7.880 s with 1.45 s left at 36.261, and 8.320 s with 2.59 s
    /// left at 119.510; kYCNMwGW6cRKngr2 fight 2: 7.321 s with 0.89 s left at 22.708, 8.319 s with 2.09 s left at 61.544).
    /// </summary>
    public const double RefreshCarryover = 0.3;

    public static readonly AuraDef Buff = AuraDef.Effect("Martial Initiative", BuffEffectId,
        modifiers: [StatModifier.More(StatType.IncomingDamageMultiplier, BuffDamageTaken), StatModifier.Increased(StatType.PrimaryAttributeMultiplier, BuffPrimaryStat)])
        with { RefreshCarryoverFraction = RefreshCarryover };

    public override int Id => AspectId;
    public override string Name => AspectName;

    public override void Bind(Hero hero)
    {
        double fraction = ForRank(Constants.BuffWeaponCooldownToDurationByRank);
        // The buff comes as the weapon ability's cast resolves, before its own hit or heal: the trait
        // GA_Trait_Passive_WeaponDamageReductionPrimaryStatIncrease (ability 1502) applies it in WaitForAbilityCommit(
        // AbilityType.Weapon), and Twilight Skybolt's graph commits (ubergraph 910) before it makes its damage or heal spec (295),
        // which snapshots the Main Stat. Combat logs, the 26 Sylvie slices of patch 0.5.1.0: the cast,
        // the applybuff of 1002174 and the Twilight Skybolt hit share a millisecond (3nm4cBv9ACQw7THd fight 7 at 237.803), and
        // with the buff given after the hit the hits with no buff up before the cast read 1.05 to 1.14 of the engine's.
        hero.OnCastResolving += cast =>
        {
            if (cast.Ability != hero.WeaponAbility || cast.Source != null) return;
            hero.Auras.Apply(Buff.WithDuration(fraction * cast.Ability.Cooldown.TotalSeconds), cast.Time);
        };
    }
}
