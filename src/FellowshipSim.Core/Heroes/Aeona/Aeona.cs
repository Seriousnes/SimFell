using FellowshipSim.Core.Heroes.Aeona.Abilities;

namespace FellowshipSim.Core.Heroes.Aeona;

public sealed partial class Aeona : Hero
{
    public static readonly ResourceDef Mana = new("Mana", Max: HeroMaxMana, Initial: HeroMana);

    public static readonly ResourceDef Chrona = new("Chrona", Max: HeroMaxResources, Initial: HeroResources);

    public static readonly AuraDef SpiritOfHeroismBuff = AuraDef.Effect("Spirit of Heroism", 2277, SpiritOfHeroismSeconds,
        modifiers: StatModifier.Add(StatType.Haste, SpiritOfHeroismHaste)) with { KeepsOnDeath = true };

    public override AuraDef SpiritOfHeroismAura => SpiritOfHeroismBuff;

    public const int ClairvoyanceEffectId = 3261;

    public const double ClairvoyanceSeconds = 12.0;

    public const int ClairvoyanceMaxStacks = 3;

    public static readonly AuraDef Clairvoyance = AuraDef.Tuned(t => AuraDef.Effect("Clairvoyance", ClairvoyanceEffectId,
        t.Of<Tuning>().ClairvoyanceSeconds, t.Of<Tuning>().ClairvoyanceMaxStacks));

    public const int ChronomaticShellEffectId = 3154;

    public const double ChronomaticShellIncomingDamageMultiplier = 0.9;

    public static readonly AuraDef ChronomaticShell = AuraDef.Tuned(t => AuraDef.Effect("Chronomatic Shell", ChronomaticShellEffectId,
        modifiers: StatModifier.More(StatType.IncomingDamageMultiplier, t.Of<Tuning>().ChronomaticShellIncomingDamageMultiplier)));

    public override IReadOnlyList<TalentSlot> TalentTreeSlots => HeroTalentTree;

    public override MainStat MainStat => HeroMainStat;

    public ManaRegeneration ManaRegen { get; private set; } = null!;

    public DeferredFate DeferredFate { get; private set; } = null!;

    public override IReadOnlyList<int> MemberEffectLogIds { get; } =
        [LogIds.Effect(DeferredFate.AuraEffectId), DeferredFate.StaggerLogId];

    public override double StaggerOf(PartyMember member) => DeferredFate.StaggerOf(member);

    public double ManaMax => Resources.Get(Mana).Max;
    public double ManaHeld => ResourceAmount(Mana);
    public double ChronaHeld => ResourceAmount(Chrona);

    public ControlledRandomBool ChronaCrits { get; } = new();

    public List<Func<SimTime, double>> ChronaGainMultipliers { get; } = new();

    public List<Func<SimTime, double>> RelayHealMultipliers { get; } = new();

    public event Action<SimulationContext, HealingDone>? Relayed;

    public event Action<SimulationContext, AeonaAbility>? ChronaSpent;

    internal void RaiseChronaSpent(SimulationContext ctx, AeonaAbility ability) => ChronaSpent?.Invoke(ctx, ability);

    public event Action<SimulationContext, AeonaAbility, PartyMember, double>? StaggerCleansed;

    internal void RaiseStaggerCleansed(SimulationContext ctx, AeonaAbility ability, PartyMember member, double amount) =>
        StaggerCleansed?.Invoke(ctx, ability, member, amount);

    public List<Func<SimulationContext, bool, bool>> FreeChronaSpenders { get; } = new();

    public TimeShard TimeShard { get; private set; } = null!;
    public EchoesOfRuin EchoesOfRuin { get; private set; } = null!;
    public EntropysClaim EntropysClaim { get; private set; } = null!;
    public UnfoldingDoom UnfoldingDoom { get; private set; } = null!;
    public TemporalBarrage TemporalBarrage { get; private set; } = null!;
    public FlashRevision FlashRevision { get; private set; } = null!;
    public AmendFate AmendFate { get; private set; } = null!;
    public RestoreContinuity RestoreContinuity { get; private set; } = null!;
    public Oblivion Oblivion { get; private set; } = null!;
    public FleetingHour FleetingHour { get; private set; } = null!;
    public EpochBreak EpochBreak { get; private set; } = null!;

    public override void Initialize()
    {
        ManaRegen = new ManaRegeneration(this, Mana, Tuned.HeroManaRegenRate, Tuned.HeroManaRegenTickTime,
            Tuned.HeroOutOfCombatManaRegenRate, Tuned.HeroOutOfCombatManaRegenTickTime);
        Tunings.NoteRecord(typeof(DeferredFate));
        Tunings.NoteRecord(typeof(ConvergingTimelines));
        DeferredFate = new DeferredFate(this);
        MemberDied += DeferredFate.EmptyAtDeath;
        DeferredFate.Staggered += (ctx, member, amount) => RaiseMemberEffect(LogIds.Effect(DeferredFate.AuraEffectId), member, amount, ctx);
        DeferredFate.Ticked += (ctx, member, amount) => RaiseMemberEffect(DeferredFate.StaggerLogId, member, amount, ctx);

        AddResource(Mana, Tuned.HeroMaxMana, Tuned.HeroMana);
        AddResource(Chrona, Tuned.HeroMaxResources, Tuned.HeroResources);
        SpiritRefundResource = Mana;
        ClassDamageTuning = Tuned.HeroBalancingDamageAura;
        ClassHealTuning = Tuned.HeroBalancingHealAura;
        PassiveAuras.Add(ChronomaticShell);

        Abilities.Add(TimeShard = new TimeShard(this));
        Abilities.Add(EchoesOfRuin = new EchoesOfRuin(this));
        Abilities.Add(EntropysClaim = new EntropysClaim(this));
        Abilities.Add(UnfoldingDoom = new UnfoldingDoom(this));
        Abilities.Add(TemporalBarrage = new TemporalBarrage(this));
        Abilities.Add(FlashRevision = new FlashRevision(this));
        Abilities.Add(AmendFate = new AmendFate(this));
        Abilities.Add(RestoreContinuity = new RestoreContinuity(this));
        Abilities.Add(Oblivion = new Oblivion(this));
        Abilities.Add(FleetingHour = new FleetingHour(this));
        Abilities.Add(EpochBreak = new EpochBreak(this));
        Abilities.Add(new TimeSkip(this));
        Abilities.Add(new RevertMagic(this));
        Abilities.Add(new Intercession(this));

        OnSpiritRefund += (_, _, ctx) => Auras.Apply(Clairvoyance, ctx.CurrentTime);
        FreeChronaSpenders.Add((ctx, spend) =>
        {
            var now = ctx.CurrentTime;
            if (Auras.GetStacks(Clairvoyance, now) == 0) return false;
            if (spend) Auras.ConsumeStack(Clairvoyance, now);
            return true;
        });
        ChronaSpent += (ctx, _) => Auras.Apply(ConvergingTimelines.Buff, ctx.CurrentTime);
    }

    public bool InEpochBreak(SimTime now) => Auras.HasAura(EpochBreak.Buff, now);

    public bool ChronaSpenderIsFree(SimulationContext ctx, bool spend)
    {
        foreach (var free in FreeChronaSpenders)
        {
            if (free(ctx, spend)) return true;
        }
        return false;
    }

    public void GainChrona(SimulationContext ctx, double amount, EnemyTarget? from = null)
    {
        if (amount <= 0) return;
        var now = ctx.CurrentTime;
        if (InEpochBreak(now)) return;
        foreach (var multiplier in ChronaGainMultipliers) amount *= multiplier(now);
        GainResource(Chrona, amount, ctx, from);
    }

    public void GainMana(SimulationContext ctx, double amount) => GainResource(Mana, amount, ctx);

    public double RelayHealMultiplier(SimTime now)
    {
        var multiplier = 1.0;
        foreach (var relayMultiplier in RelayHealMultipliers) multiplier *= relayMultiplier(now);
        return multiplier;
    }

    public void Relay(SimulationContext ctx, Ability ability, double damage)
    {
        if (damage <= 0) return;
        var member = RelayMember(ctx, ability);
        if (member != null) RelayTo(ctx, ability, member, damage * RelayHealMultiplier(ctx.CurrentTime));
    }

    public void MassRelay(SimulationContext ctx, Ability ability, double damage, double share)
    {
        if (damage <= 0) return;
        var heal = damage * share * RelayHealMultiplier(ctx.CurrentTime);
        var party = ctx.Party;
        for (var i = 0; i < party.Count; i++)
        {
            if (!party[i].Health.IsDead) RelayTo(ctx, ability, party[i], heal);
        }
    }

    private void RelayTo(SimulationContext ctx, Ability ability, PartyMember member, double heal)
    {
        var done = ability.HealAmount(ctx, member, heal);
        Relayed?.Invoke(ctx, done);
    }

    private PartyMember? RelayMember(SimulationContext ctx, Ability ability)
    {
        if (FollowsLog && ctx.Outcomes.SelectMembers(ability.Id, ctx.Party, 1, ctx) is [var logged, ..]) return logged;
        if (PartyTargets.LeastHealth(ctx) is not { } least) return null;
        var tied = ctx.Party.Where(member => !member.Health.IsDead && member.Health.Share <= least.Health.Share).ToList();
        return tied.Count > 1 && ctx.Outcomes.SelectMembers(ability.Id, tied, 1, ctx) is [var picked, ..] ? picked : least;
    }

    protected override void OnFightBegins(SimulationContext ctx)
    {
        ManaRegen.Start(ctx);
        DeferredFate.Begin(ctx);
    }

    public override void TakeLoggedMemberAbsorbed(SimulationContext ctx, PartyMember member, int absorbLogId, double amount)
    {
        if (absorbLogId == LogIds.Effect(DeferredFate.AuraEffectId)) DeferredFate.Add(ctx, member, amount);
        else base.TakeLoggedMemberAbsorbed(ctx, member, absorbLogId, amount);
    }

    public override void ResetForIteration()
    {
        ResetCombatState();
        DeferredFate.Reset();
        FleetingHour.ResetState();
        ChronaCrits.Reset();
    }
}
