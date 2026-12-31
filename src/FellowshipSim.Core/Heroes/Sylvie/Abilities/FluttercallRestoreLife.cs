using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Heroes.Sylvie.Abilities;

public partial class FluttercallRestoreLife : SylvieAbility
{
    public const int PollinatingEffectId = 1450;
    public const int HotEffectId = 1448;

    public const int PinkFlutterfliesBeckoned = 2;

    public static readonly AuraDef Pollinating = AuraDef.Tuned(t => AuraDef.Effect("Fluttercall: Restore Life - Pollinating", PollinatingEffectId,
        t.Of<Tuning>().ChargeUpDuration));

    public static readonly AuraDef Hot = AuraDef.Tuned(t => AuraDef.Effect(AbilityName, HotEffectId,
        t.Of<Talents.TrailingRestoration.Tuning>().PinkButterflyDoubleHotDuration));

    public double HotSeconds { get; set; }

    public double DirectCritChance { get; set; }

    public List<Func<PartyMember, SimTime, double>> HotMultipliers { get; } = new();

    private readonly record struct Charge(PartyMember Member, ScheduledEvent Landing);

    private readonly List<Charge> _charges = new();
    private readonly Dictionary<PartyMember, PeriodicEffect> _hots = new();
    private readonly AuraDef _pollinating;
    private readonly AuraDef _hot;

    public FluttercallRestoreLife(Sylvie owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        ManaCost = Tunings.Of<Tuning>().AbilityCost;
        HotSeconds = Tunings.Of<Talents.TrailingRestoration.Tuning>().PinkButterflyDoubleHotDuration;
        _pollinating = Tunings.Aura(Pollinating);
        _hot = Tunings.Aura(Hot);
        TargetKind = AbilityTargetKind.LivingMember;
        owner.MemberDied += Release;
    }

    protected override bool CanCast(SimulationContext ctx, bool explain, out CastRefusal refusal) =>
        Sylvie.FluttercallHeal.HasAvailable(ctx, Tuned.PinkFlutterfliesBeckoned, this, explain, out refusal) && base.CanCast(ctx, explain, out refusal);

    public bool HasHot(PartyMember member) => _hots.TryGetValue(member, out var hot) && hot.IsActive;

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        PayMana(ctx);
        var member = CastTargetMember(ctx);
        var wait = Tuned.ChargeUpDuration / (1.0 + Owner.GetHaste(ctx.CurrentTime));
        Sylvie.FluttercallHeal.Beckon(ctx, member, Tuned.PinkFlutterfliesBeckoned, wait);
        member.Actor.Auras.Apply(_pollinating.WithDuration(wait), ctx.CurrentTime);
        _charges.RemoveAll(charge => !charge.Landing.IsPending);
        _charges.Add(new(member, ctx.Schedule(SimTime.FromSeconds(wait), c => Land(c, member), AbilityName)));
    }

    private void Release(SimulationContext ctx, PartyMember member)
    {
        foreach (var charge in _charges) if (ReferenceEquals(charge.Member, member)) charge.Landing.Cancel();
        _charges.RemoveAll(charge => ReferenceEquals(charge.Member, member));
        if (_hots.Remove(member, out var hot)) hot.Stop(ctx);
    }

    private void Land(SimulationContext ctx, PartyMember member)
    {
        var crit = CritChanceBonus;
        CritChanceBonus += DirectCritChance;
        FlutterflyHeal(ctx, member, Tuned.FlashHealIntellectCoefficient, periodic: false, Id);
        CritChanceBonus = crit;

        member.Actor.Auras.Apply(_hot.WithDuration(HotSeconds), ctx.CurrentTime);
        if (_hots.TryGetValue(member, out var active) && active.Refresh(ctx, HotSeconds)) return;
        active?.Stop(ctx);
        _hots[member] = PeriodicEffect.BeginHasted(ctx, Owner, AbilityName, HotSeconds, Tuned.HotTickPeriod, tickOnStart: false,
            partialFinalTick: true, onTick: (c, fraction) =>
            {
                var factor = fraction;
                for (var i = 0; i < HotMultipliers.Count; i++) factor *= HotMultipliers[i](member, c.CurrentTime);
                FlutterflyHeal(c, member, Tuned.HotIntellectCoefficientPerTick * factor, periodic: true, LogIds.Effect(HotEffectId));
            }, tickHaste: GamePeriodicEffects.HasteByEffect[HotEffectId]);
    }

    internal void ResetState()
    {
        _charges.Clear();
        _hots.Clear();
    }
}
