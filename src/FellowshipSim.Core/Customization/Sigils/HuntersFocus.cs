namespace FellowshipSim.Core.Customization.Sigils;

/// <summary>
/// Sigil 42: "Your targeted offensive abilities grant you Haste rating for a time, stacking up to a maximum.
/// The Haste is lost if you use a targeted offensive ability on any other enemy." (effect 2141, "Trait : Focused Haste")
/// Only abilities with <see cref="Ability.TargetedOffensive"/> count.
/// </summary>
public partial class HuntersFocus : Sigil
{
    public const int BuffEffectId = 2141;

    /// <summary>Effect 2141's duration (Trait.OffensiveAbilityHasteRatingStacking.Duration), restarted by each stack.</summary>
    public const double DurationSeconds = 8.0;

    /// <summary>Effect 2141's maxStacks (Trait.OffensiveAbilityHasteRatingStacking.MaxStacks).</summary>
    public const int MaxStacks = 5;

    /// <summary>The Haste buff; <see cref="Bind"/> gives it its rank's Haste rating.</summary>
    public static readonly AuraDef Buff = AuraDef.Effect("Trait : Focused Haste", BuffEffectId, DurationSeconds, MaxStacks);

    public override int Id => SigilId;
    public override string Name => SigilName;

    public override void Bind(Hero hero)
    {
        var aura = hero.Register(Buff.WithModifiers(StatModifier.Add(StatType.HasteRating, ForRank(Constants.AdditionalHasteRatingByRank))));
        EnemyTarget? focus = null;
        hero.OnCastCompleted += (ability, target, now) =>
        {
            // A cast whose hit picks its enemy counts on the enemy it struck. Combat logs, the 26 Sylvie slices of patch 0.5.1.0:
            // a Twilight Skybolt cast (target -1) whose hit struck another enemy than the focus logs removebuff and applybuff
            // of 1002141 in the cast's millisecond (kYCNMwGW6cRKngr2 fight 2 @ 108.657), and 402 of the 495 pre-cast checks
            // with the engine's stacks off the log's came within 8 s of a Skybolt cast.
            // A cast that healed an ally gives no stack, no refresh and no removal. Game data (game-data-authority, build
            // 26320967): GA_Trait_Passive_OffensiveAbilityHasteRatingStacking (ability 1481) returns at the commit when the
            // cast's target is friendly or neutral (ubergraph 1227 to 1554), and every Skybolt cast passes its query (abilityTags
            // Skill.Offensive and Targeted). Combat logs, the 26 Sylvie slices of patch 0.5.1.0: all 1,505 Twilight Skybolt
            // casts that struck an enemy log an event of 1002141 within 50 ms, and none of the 659 that healed a member does,
            // except 35 within 5 ms of a Nettlebolt, Prickly Vine or Shroomsplosion cast (gZdryvDb9th8XxqM fight 5 @ 18.102 and
            // 18.769; @ 552.945, with the buff's removal 8 s after its refresh at 546.030).
            if (ability.HealedAlly != null) return;
            var enemy = ability.StruckEnemy ?? target;
            if (enemy == null || !ability.TargetedOffensive) return;
            if (focus != null && focus != enemy) hero.Auras.Remove(aura, now);
            focus = enemy;
            hero.Auras.Apply(aura, now);
        };
    }
}
