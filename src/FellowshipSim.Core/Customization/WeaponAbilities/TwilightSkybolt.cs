namespace FellowshipSim.Core.Customization.WeaponAbilities;

/// <summary>
/// Weapon ability 156 (weapon power 350): "Deals (955.2% of Intellect) damage to target enemy or (1910.4% of Intellect)
/// healing to target ally. Each time Twilight Skybolt is cast, you gain 1 stack of Eclipse, causing the next Twilight
/// Skybolt to deal 30% more damage or 30% more healing for each stack you have up to 2 stacks. Eclipse stacks reset every 3
/// casts. Twilight Skybolt gains Cooldown Acceleration equal to your Haste. Can be cast during Global Cooldown." Instant, 2
/// charges of 20 s, the charges recharging with Haste added to their rate (game data <c>cooldownTimeRateScalesOff</c>: Haste
/// alone). An action list casts it on an enemy, and with <c>target_ally=1</c> on a party member. A cast on a member (<see cref="Hero.CastMember"/>) or with no enemy heals a
/// member: in a replay the member the log's heal names, in a sim the cast's member or the member with the least health share.
/// </summary>
public partial class TwilightSkybolt : Ability
{
    /// <summary>Game data: effect 70 "Twilight Skybolt: Eclipse" of ability 156.</summary>
    public const int EclipseEffectId = 70;

    /// <summary>Casts in one Eclipse cycle: the third cast spends the stacks ("Eclipse stacks reset every 3 casts").</summary>
    public const int CastsPerEclipseCycle = 3;

    public static readonly AuraDef Eclipse = AuraDef.Effect("Twilight Skybolt: Eclipse", EclipseEffectId,
        maxStacks: Constants.PowerChargeMaxCharges);

    public TwilightSkybolt(Hero owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        TargetedOffensive = true;
        BaseCoefficient = Constants.DamagePrimaryAttributeCoefficient;
        SetCooldown(AbilityCooldown, AbilityCharges);
        ChargesRechargeWithHaste = true;
        IgnoresGcd = true;
        HealsAnAlly = true;
    }

    /// <summary>The power of the cast now: 1 + Eclipse's bonus a stack times the stacks held.</summary>
    public double EclipseMultiplier(SimTime now) => 1.0 + Constants.PowerChargeBonusPerStack * Owner.Auras.GetStacks(Eclipse, now);

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        var now = ctx.CurrentTime;
        double power = EclipseMultiplier(now);
        StruckEnemy = null;
        HealedAlly = null;
        if (Owner.CastMember == null && target is { IsSleeping: false }) DealDamage(ctx, StruckEnemy = EnemyStruck(ctx, target), power);
        else if (HealedMember(ctx) is { } member) Heal(ctx, HealedAlly = member, Constants.HealPrimaryAttributeCoefficient * power);
        if (Owner.Auras.GetStacks(Eclipse, now) >= CastsPerEclipseCycle - 1) Owner.Auras.Remove(Eclipse, now);
        else Owner.Auras.Apply(Eclipse, now);
    }

    /// <summary>
    /// The enemy the bolt strikes: the cast's target in a sim; in a replay the enemy of the log's hit (every cast of it names
    /// target -1). Combat logs, the 26 Sylvie slices of patch 0.5.1.0: 81 of 1,505 hits struck another enemy than the
    /// player's target, each logged in the millisecond of the cast (3nm4cBv9ACQw7THd fight 7 @ 29.515, Cv2g1xmVtpGnjzL3 fight
    /// 13 @ 499.113, CwmX2Tb8GA6hyc1v fight 8 @ 91.500).
    /// </summary>
    private EnemyTarget EnemyStruck(SimulationContext ctx, EnemyTarget target) =>
        ctx.Outcomes.ChooseTarget(Id, ctx.ActiveEnemies, ctx, preferred: target) is { IsSleeping: false } struck ? struck : target;

    private PartyMember? HealedMember(SimulationContext ctx)
    {
        if (Owner.FollowsLog && ctx.Outcomes.SelectMembers(Id, ctx.Party, 1, ctx) is [var logged, ..]) return logged;
        return Owner.CastMember ?? PartyTargets.LeastHealth(ctx);
    }
}
