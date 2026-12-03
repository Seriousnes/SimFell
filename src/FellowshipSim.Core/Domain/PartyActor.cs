namespace FellowshipSim.Core.Domain;

/// <summary>
/// A party member other than the hero: its name, its role and the auras the hero gives it, with its stats and hero record
/// from its <see cref="PartyMemberSpec"/>. The hero alone casts.
/// </summary>
public sealed class PartyActor : Actor
{
    public PartyActor(PartyMemberSpec spec, GameHeroRecord record)
    {
        Name = spec.Name;
        Role = spec.Role;
        Stats = new StatBlock
        {
            BaseHealth = record.BaseHealth,
            StaminaToMaxHealth = record.StaminaToMaxHealthMultiplier,
            Stamina = spec.Stamina,
            Armor = spec.Armor,
            PrimaryStat = spec.PrimaryStat,
            CritRating = spec.CritRating,
            HasteRating = spec.HasteRating,
            ExpertiseRating = spec.ExpertiseRating,
            SpiritRating = spec.SpiritRating,
        };
    }

    /// <summary>The member's role, from its <see cref="PartyMemberSpec"/>.</summary>
    public Role Role { get; }
}
