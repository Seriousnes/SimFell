namespace FellowshipSim.Core.Customization.Sigils;

/// <summary>
/// Sigil 42: "Your targeted offensive abilities grant you Haste rating for a time, stacking up to a maximum.
/// The Haste is lost if you use a targeted offensive ability on any other enemy." (effect 2141, "Trait : Focused Haste")
/// Only abilities with <see cref="Ability.TargetedOffensive"/> count.
/// </summary>
public partial class HuntersFocus : Sigil
{
    public const int BuffEffectId = 2141;
    public const double DurationSeconds = 8.0;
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
            var enemy = ability.StruckEnemy ?? target;
            if (enemy == null || !ability.TargetedOffensive) return;
            if (focus != null && focus != enemy) hero.Auras.Remove(aura, now);
            focus = enemy;
            hero.Auras.Apply(aura, now);
        };
    }
}
