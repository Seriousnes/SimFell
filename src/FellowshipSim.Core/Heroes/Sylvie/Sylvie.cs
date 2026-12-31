using FellowshipSim.Core.Heroes.Sylvie.Abilities;
using FellowshipSim.Core.Heroes.Sylvie.Talents;

namespace FellowshipSim.Core.Heroes.Sylvie;

public sealed partial class Sylvie : Hero
{
    public static readonly ResourceDef Mana = new("Mana", Max: HeroMaxMana, Initial: HeroMana);

    public const int HealerSpiritOfHeroismEffectId = 2277;

    public static readonly AuraDef SpiritOfHeroismBuff = AuraDef.Effect("Spirit of Heroism", HealerSpiritOfHeroismEffectId, SpiritOfHeroismSeconds,
        modifiers: StatModifier.Add(StatType.Haste, SpiritOfHeroismHaste)) with { KeepsOnDeath = true };

    public override AuraDef SpiritOfHeroismAura => SpiritOfHeroismBuff;

    public int PinkFlutterflies => Tuned.HeroMaxResourcesTertiary;

    public static readonly TalentSlot[] TalentTree = TalentSlot.Tree(
        TalentSlot.InRow(1, 2,    NettleToThePetal.TalentId,      SynchronizedFluttering.TalentId, VerdantRestoration.TalentId),
        TalentSlot.InRow(2, 1,    BloominBoomshrooms.TalentId,    NaturalKnowledge.TalentId,       EveryOtherFlutter.TalentId),
        TalentSlot.InRow(3, 2,    Symbiosis.TalentId,             SavingGrace.TalentId,            ShimmeringWings.TalentId),
        TalentSlot.InRow(4, 1,    SproutingNettles.TalentId,      NurturedHaven.TalentId,          BlueysGambit.TalentId),
        TalentSlot.InRow(5, 3,    NaturalProtector.TalentId,      Flutterswift.TalentId,           FlowerPower.TalentId),
        TalentSlot.InRow(6, 1,    RowdyRootsap.TalentId,          TrailingRestoration.TalentId,    InBloom.TalentId));

    public override IReadOnlyList<TalentSlot> TalentTreeSlots => TalentTree;

    public static readonly double DragonMaxHealthShare = 0.10;

    public override PerkHeroRow PerkRow { get; } = new(LifePetal.AbilityId, DragonMaxHealthShare);

    public override MainStat MainStat => HeroMainStat;

    public override IReadOnlyList<AuraDef> MemberAuras { get; } = [SafeHaven.Buff, Customization.Legendaries.DryadsHaven.Reduction];

    public double ManaMax => Resources.Get(Mana).Max;

    public double ManaHeld => ResourceAmount(Mana);

    public ManaRegeneration ManaRegeneration { get; private set; } = null!;

    public FluttercallHeal FluttercallHeal { get; private set; } = null!;
    public FluttercallRestoreLife RestoreLife { get; private set; } = null!;
    public LifePetal LifePetal { get; private set; } = null!;
    public HeartBloom HeartBloom { get; private set; } = null!;
    public SafeHaven SafeHaven { get; private set; } = null!;
    public IronleafWard IronleafWard { get; private set; } = null!;
    public PricklyVine PricklyVine { get; private set; } = null!;
    public Nettlebolt Nettlebolt { get; private set; } = null!;
    public Shroomsplosion Shroomsplosion { get; private set; } = null!;
    public FluttercallProtect Protect { get; private set; } = null!;

    public SylvieGarden Garden { get; } = new();

    public List<Func<PartyMember, SimTime, double>> FlutterflyHealMultipliers { get; } = new();

    public List<Func<Ability, SimTime, double>> ManaCostMultipliers { get; } = new();

    public event Action<SimulationContext, PartyMember, HealingDone>? FlutterflyHealed;

    internal void RaiseFlutterflyHealed(SimulationContext ctx, PartyMember member, HealingDone done) => FlutterflyHealed?.Invoke(ctx, member, done);

    public double FlutterflyHealing(PartyMember member, SimTime now)
    {
        var factor = Protect.FlutterflyHealing(member, now) * (1.0 + PricklyVine.Tuned.FlutterflyHealingPerVine * Garden.Vines(now));
        for (var i = 0; i < FlutterflyHealMultipliers.Count; i++) factor *= FlutterflyHealMultipliers[i](member, now);
        return factor;
    }

    public double ManaCostOf(Ability ability, double cost, SimTime now)
    {
        var factor = Protect.ManaCostFactor(now);
        for (var i = 0; i < ManaCostMultipliers.Count; i++) factor *= ManaCostMultipliers[i](ability, now);
        return cost * factor;
    }

    public override void TakeLoggedMemberAbsorbed(SimulationContext ctx, PartyMember member, int absorbLogId, double amount)
    {
        foreach (var absorb in member.Absorbs)
        {
            if (!ReferenceEquals(absorb.Caster, this) || LogIds.Effect(absorb.EffectId) != absorbLogId) continue;
            member.TakeLoggedAbsorbedPart(absorb, amount, ctx);
            return;
        }
    }

    public void SpendMana(double amount, SimulationContext ctx) => SpendResource(Mana, amount, ctx);

    public void GainMana(double amount, SimulationContext ctx) => GainResource(Mana, amount, ctx);

    public override void Initialize()
    {
        Tunings.NoteRecord(typeof(TrailingRestoration));
        AddResource(Mana, Tuned.HeroMaxMana, Tuned.HeroMana);
        SpiritRefundResource = Mana;
        ClassDamageTuning = Tuned.HeroBalancingDamageAura;
        ClassHealTuning = Tuned.HeroBalancingHealAura;
        Stats.BaseHealth = Tuned.HeroBaseHealth;
        Stats.StaminaToMaxHealth = Tuned.HeroStaminaToMaxHealthMultiplier;
        ManaRegeneration = new ManaRegeneration(this, Mana, Tuned.HeroManaRegenRate, Tuned.HeroManaRegenTickTime,
            Tuned.HeroOutOfCombatManaRegenRate, Tuned.HeroOutOfCombatManaRegenTickTime);

        Abilities.Add(FluttercallHeal = new FluttercallHeal(this));
        Abilities.Add(RestoreLife = new FluttercallRestoreLife(this));
        Abilities.Add(LifePetal = new LifePetal(this));
        Abilities.Add(HeartBloom = new HeartBloom(this));
        Abilities.Add(SafeHaven = new SafeHaven(this));
        Abilities.Add(IronleafWard = new IronleafWard(this));
        Abilities.Add(PricklyVine = new PricklyVine(this));
        Abilities.Add(Nettlebolt = new Nettlebolt(this));
        Abilities.Add(Shroomsplosion = new Shroomsplosion(this));
        Abilities.Add(new FluttercallJubilee(this));
        Abilities.Add(new EnfeeblingRootsap(this));
        Abilities.Add(new CureAilment(this));
        Abilities.Add(new HiddenTrail(this));
        Abilities.Add(Protect = new FluttercallProtect(this));
        Abilities.Add(new FluttercallEmbrace(this));

        OnSpiritRefund += (_, _, ctx) => PricklyVine.Spawn(ctx, CurrentTarget);
    }

    public event Action<SimulationContext, PartyMember>? MemberDied;

    public event Action<PartyMember>? MemberJoined;

    private readonly HashSet<PartyMember> _watched = new(ReferenceEqualityComparer.Instance);

    private SimulationContext? _fight;

    private void WatchParty(SimulationContext ctx)
    {
        if (!ReferenceEquals(_fight, ctx)) _watched.Clear();
        _fight = ctx;
        foreach (var member in ctx.Party)
        {
            if (!_watched.Add(member)) continue;
            MemberJoined?.Invoke(member);
            member.Died += (dead, c) =>
            {
                if (c != _fight) return;
                if (dead.IsHero) EndNaturalSelection(c);
                MemberDied?.Invoke(c, dead);
            };
            member.Revived += (revived, c) => { if (c == _fight) ReturnNaturalSelection(c, revived); };
        }
    }

    private double? _importedMaxHealth;

    public override void FinalizeBuild() => _importedMaxHealth = Stats.LoggedMaxHealth;

    private void BeginNaturalSelection(SimulationContext ctx)
    {
        if (FollowsLog) return;
        Auras.Apply(NaturalSelection.Buff, ctx.CurrentTime);
        if (_importedMaxHealth is { } imported)
        {
            Stats.LoggedMaxHealth = Stats.MaxHealthWithoutStamina(imported, Stats.StaminaFactor(Auras.FoldOf(StatType.Stamina, ctx.CurrentTime)));
        }
        ctx.HeroMember.Health.Fill();
    }

    private void EndNaturalSelection(SimulationContext ctx)
    {
        if (FollowsLog) return;
        foreach (var member in ctx.Party)
        {
            member.Actor.Auras.Remove(NaturalSelection.Buff, ctx.CurrentTime);
            if (member.Health.Current > member.Health.Max) member.Health.Set(member.Health.Max, ctx);
        }
    }

    private void ReturnNaturalSelection(SimulationContext ctx, PartyMember revived)
    {
        if (FollowsLog || ctx.HeroMember.Health.IsDead) return;
        foreach (var member in ctx.Party)
        {
            if ((revived.IsHero || member == revived) && !member.Health.IsDead) member.Actor.Auras.Apply(NaturalSelection.Buff, ctx.CurrentTime);
        }
    }

    public override void OnPartyMade(SimulationContext ctx)
    {
        WatchParty(ctx);
        if (FollowsLog) return;
        foreach (var member in ctx.Party.Where(m => !m.IsHero))
        {
            if (member.Spec.StaminaGiven) member.Actor.Stats.Stamina /= NaturalSelection.StaminaMultiplier;
            member.Actor.Auras.Apply(NaturalSelection.Buff, ctx.CurrentTime);
        }
    }

    protected override void OnFightBegins(SimulationContext ctx)
    {
        WatchParty(ctx);
        BeginNaturalSelection(ctx);
        ManaRegeneration.Start(ctx);
        Protect.BeginFight(ctx);
    }

    public override void ResetForIteration()
    {
        ResetCombatState();
        Garden.Reset();
        FluttercallHeal.ResetState();
        RestoreLife.ResetState();
        LifePetal.ResetState();
        HeartBloom.ResetState();
    }
}
