using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Customization.Gems;

public class Amethyst : Gem
{
    public const int SealedFateSlot = 1;
    public const int BerserkersZealSlot = 2;
    public const int ReapersReprieveSlot = 3;
    public const int KillerInstinctSlot = 4;
    public const int BlessingOfTheDeathdealerSlot = 5;

    public const double ReapersReprieveSeconds = 1.5;

    public const int ReapersReprieveEffectId = 1930;

    public const int ReapersReprieveIIEffectId = 1931;

    public static readonly GemNode[] AllNodes =
    [
        new(531, SealedFateSlot, "Sealed Fate", 80, NodeValues(new(GemValue.HealthThreshold, 0.5), new(GemValue.CritChanceBonus, 0.05))),
        new(284, BerserkersZealSlot, "Berserker's Zeal", 150, NodeValues(new(GemValue.StaminaBonus, 4), new(GemValue.CritBonus, 8))),
        new(306, ReapersReprieveSlot, "Reaper's Reprieve", 220, NodeValues(new(GemValue.HealPercent, 0.12), new(GemValue.Duration, 18), new(GemValue.Seconds, ReapersReprieveSeconds))),
        new(332, KillerInstinctSlot, "Killer Instinct", 300, NodeValues(new GemNodeValue(GemValue.CritChanceBonus, 0.02))),
        new(334, BlessingOfTheDeathdealerSlot, "Blessing of the Deathdealer", 450, NodeValues(new GemNodeValue(GemValue.CritPowerBonus, 0.02))),
        new(532, SealedFateSlot + SlotsPerRank, "Sealed Fate - II", 600, NodeValues(new(GemValue.HealthThreshold, 0.5), new(GemValue.CritChanceBonus, 0.15))),
        new(285, BerserkersZealSlot + SlotsPerRank, "Berserker's Zeal - II", 800, NodeValues(new(GemValue.StaminaBonus, 12), new(GemValue.CritBonus, 24))),
        new(307, ReapersReprieveSlot + SlotsPerRank, "Reaper's Reprieve - II", 1000, NodeValues(new(GemValue.HealPercent, 0.36), new(GemValue.Duration, 18), new(GemValue.Seconds, ReapersReprieveSeconds))),
        new(333, KillerInstinctSlot + SlotsPerRank, "Killer Instinct - II", 1250, NodeValues(new GemNodeValue(GemValue.CritChanceBonus, 0.06))),
        new(335, BlessingOfTheDeathdealerSlot + SlotsPerRank, "Blessing of the Deathdealer - II", 1500, NodeValues(new GemNodeValue(GemValue.CritPowerBonus, 0.06))),
    ];

    public override GemColor Color => GemColor.Amethyst;
    protected override IReadOnlyList<GemNode> CompiledNodes => AllNodes;

    protected override bool BindNode(Hero hero, GemNode node)
    {
        switch (node.Slot)
        {
            case SealedFateSlot:
                BindSealedFate(hero, node);
                return true;
            case BerserkersZealSlot:
                hero.Stats.CritRating += node.Value(GemValue.CritBonus);
                hero.Stats.Stamina += node.Value(GemValue.StaminaBonus);
                return true;
            case KillerInstinctSlot:
                hero.Stats.BonusCritChance += node.Value(GemValue.CritChanceBonus);
                return true;
            case BlessingOfTheDeathdealerSlot:
                hero.PassiveAuras.Add(AuraDef.Internal(node.Name, 0, 1,
                    StatModifier.More(StatType.CritMultiplier, 1.0 + node.Value(GemValue.CritPowerBonus))));
                return true;
            case ReapersReprieveSlot:
                BindReapersReprieve(hero);
                return true;
            default:
                return true;
        }
    }

    private bool _reprieveBound, _healthInPlay;
    private GemNode? _reprieveNode;
    private SimTime _reprieveEnd;
    private PeriodicEffect? _reprieve;
    private readonly HashSet<EnemyTarget> _damaged = [];

    private void BindReapersReprieve(Hero hero)
    {
        if (_reprieveBound) return;
        _reprieveBound = true;
        hero.FightBegun += _ =>
        {
            _reprieveNode = null;
            _reprieve = null;
            _healthInPlay = false;
            _damaged.Clear();
        };
        hero.OnDamageDealt += (in dmg) =>
        {
            if (dmg.Target is { } target) _damaged.Add(target);
        };
        hero.OnEnemyDefeated += (ctx, enemy) =>
        {
            if (!_damaged.Remove(enemy) || NodeInSlot(ReapersReprieveSlot) is not { } node) return;
            var seconds = node.Value(GemValue.Duration);
            _reprieveEnd = ctx.CurrentTime + SimTime.FromSeconds(seconds);
            var refreshes = node == _reprieveNode && _reprieve?.Refresh(ctx, seconds) == true;
            _reprieveNode = node;
            if (!refreshes && _healthInPlay) BeginReprieve(hero, node, seconds, ctx);
        };
        hero.OnHealthChanged += (_, ctx) =>
        {
            if (_healthInPlay || hero.FollowsLog) return;
            _healthInPlay = true;
            if (_reprieveNode is { } node && _reprieveEnd > ctx.CurrentTime)
                BeginReprieve(hero, node, (_reprieveEnd - ctx.CurrentTime).TotalSeconds, ctx);
        };
    }

    private void BeginReprieve(Hero hero, GemNode node, double seconds, SimulationContext ctx)
    {
        _reprieve?.Stop(ctx);
        var period = node.Value(GemValue.Seconds);
        var share = node.Value(GemValue.HealPercent) * period / node.Value(GemValue.Duration);
        _reprieve = PeriodicEffect.BeginHasted(ctx, hero, node.Name, seconds, period, tickOnStart: false, partialFinalTick: true,
            onTick: (c, fraction) => MaxHealthHeal.WithExpertise(c, hero, share * fraction, periodic: true),
            tickHaste: GamePeriodicEffects.HasteByEffect[node.IsRankTwo ? ReapersReprieveIIEffectId : ReapersReprieveEffectId]);
    }

    private double _sealedFateThreshold, _sealedFateBonus;

    private void BindSealedFate(Hero hero, GemNode node)
    {
        SetSealedFate(node);
        hero.TargetCritChanceBonuses.Add((target, _) => target.HealthFraction > _sealedFateThreshold ? _sealedFateBonus : 0.0);
    }

    private void SetSealedFate(GemNode? node)
    {
        _sealedFateThreshold = node?.Value(GemValue.HealthThreshold) ?? 1.0;
        _sealedFateBonus = node?.Value(GemValue.CritChanceBonus) ?? 0.0;
    }

    protected override void BindLater(Hero hero, GemNode node, SimTime now)
    {
        if (node.Slot == SealedFateSlot) BindSealedFate(hero, node);
        if (node.Slot == ReapersReprieveSlot) BindReapersReprieve(hero);
    }

    protected override void NodesChanged(Hero hero, IReadOnlyList<GemNode> before, SimTime? now) => SetSealedFate(NodeInSlot(SealedFateSlot));

    protected override IEnumerable<StatModifier> StatEffects(GemNode node) => node.Slot switch
    {
        BerserkersZealSlot => [StatModifier.Add(StatType.CritRating, node.Value(GemValue.CritBonus))],
        KillerInstinctSlot => [StatModifier.Add(StatType.CritChance, node.Value(GemValue.CritChanceBonus))],
        BlessingOfTheDeathdealerSlot => [StatModifier.More(StatType.CritMultiplier, 1.0 + node.Value(GemValue.CritPowerBonus))],
        _ => [],
    };
}
