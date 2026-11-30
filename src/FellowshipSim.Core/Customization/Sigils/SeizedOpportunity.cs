namespace FellowshipSim.Core.Customization.Sigils;

/// <summary>
/// Sigil 4: "Every set number of Critical Strikes you gain Critical Strike rating for a time. You can not
/// gain stacks while Seized Opportunity is active on you." (counter: effect 2111, buff: effect 2110)
/// </summary>
public partial class SeizedOpportunity : Sigil
{
    public const int CounterEffectId = 2111;
    public const int CritsNeeded = 20;
    public const int BuffEffectId = 2110;
    public const double DurationSeconds = 12.0;

    // Combat logs: the counter and the buff stay through the hero's death (18 deaths, none removed it).
    public static readonly AuraDef Counter = AuraDef.Effect("Seized Opportunity", CounterEffectId, maxStacks: CritsNeeded) with { KeepsOnDeath = true };

    public override int Id => SigilId;
    public override string Name => SigilName;

    public override void Bind(Hero hero)
    {
        var buff = hero.Register(AuraDef.Effect("Seized Opportunity", BuffEffectId, DurationSeconds,
            modifiers: StatModifier.Add(StatType.CritRating, ForRank(Constants.BuffAdditionalCritRatingByRank))) with { KeepsOnDeath = true });
        void Crit(SimTime now)
        {
            if (hero.Auras.HasAura(buff, now)) return;
            var stacks = hero.Auras.Apply(Counter, now).Stacks;
            if (stacks >= Counter.MaxStacks)
            {
                hero.Auras.Remove(Counter, now);
                hero.Auras.Apply(buff, now);
            }
        }
        hero.OnDamageDealt += (in dmg) =>
        {
            if (dmg.IsCrit) Crit(dmg.Timestamp);
        };
        // A heal's crit counts as a hit's does: GA_Trait_Passive_CritsToIncreasedCritRating (ability 1461) waits on
        // Event.Damage.CriticalHit and Event.Healing.CriticalHit with their child tags (ubergraph 928), and the sender
        // (CRCharacterBase +0xB20, 0x1452E4900) gives the healer one for each crit execution of a direct or periodic heal on any
        // target, all-overheal ones too, and none for an absorb's application. The 12 s with no stacks is the listener's
        // Trait.CritsToIncreasedCritRating.CooldownDuration (unhasted WaitDelayCR), the buff's 12 s. Combat logs, the 14
        // Sylvie slices of patch 0.5.1.0 with the sigil: while the buff is down, the damage crits and heal crits equal the
        // counter's stacks in each (3tM2NRFDCnhkqdx6 fight 7: 344 + 492 = 836; Cv2g1xmVtpGnjzL3 fight 13: 379 + 571 = 950;
        // mThk4v1f8WGbBd7Q fight 1: 780 + 1,204 = 1,984).
        hero.OnHealingDone += (done, _, _, ctx) =>
        {
            if (done.IsCrit) Crit(ctx.CurrentTime);
        };
    }
}
