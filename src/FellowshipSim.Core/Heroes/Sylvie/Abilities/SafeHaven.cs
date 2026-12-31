namespace FellowshipSim.Core.Heroes.Sylvie.Abilities;

public partial class SafeHaven : SylvieAbility
{
    public const int BuffEffectId = 2269;

    public const double MembersCovered = 2.72;

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect(AbilityName, BuffEffectId, t.Of<Tuning>().AbilityDuration,
        modifiers: StatModifier.More(StatType.IncomingHealMultiplier, t.Of<Tuning>().BuffIncomingHealMultiplier)));

    public event Action<SimulationContext, PartyMember>? Covered;

    public event Action<SimulationContext>? Placed;

    public event Action<SimulationContext>? Ended;

    public SafeHaven(Sylvie owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        ManaCost = Tunings.Of<Tuning>().AbilityCost;
        SetCooldown(AbilityCooldown);
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        PayMana(ctx);
        TriggerCooldown(ctx);
        if (!Owner.FollowsLog) Cover(ctx);
        Placed?.Invoke(ctx);
        ctx.Schedule(SimTime.FromSeconds(Tuned.AbilityDuration), c => Ended?.Invoke(c), AbilityName);
    }

    private void Cover(SimulationContext ctx)
    {
        var members = AreaMembers(ctx, Tuned.MembersCovered);
        for (var i = 0; i < members.Count; i++)
        {
            Owner.ApplyMemberAura(members[i], Buff, ctx.CurrentTime);
            Covered?.Invoke(ctx, members[i]);
        }
    }
}
