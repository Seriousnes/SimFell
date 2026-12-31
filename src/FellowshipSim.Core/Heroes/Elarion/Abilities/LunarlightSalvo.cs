namespace FellowshipSim.Core.Heroes.Elarion.Abilities;

public sealed partial class LunarlightSalvo : Ability
{
    public const int DamageEffectId = 1877;
    public static readonly ProcKey ProcKey = ProcKey.Of("lunarlight_salvo");
    public static readonly ProcKey KeptMarkProcKey = ProcKey.Of("lunarlight_salvo_kept_mark");

    public const int EruptEffectId = 2832;
    public const string EruptName = "Lunarlight Salvo: Erupt";
    public static readonly ProcKey EruptProcKey = ProcKey.Of("lunarlight_salvo_erupt");
    public static readonly ProcKey UntaggedEruptProcKey = ProcKey.Of("lunarlight_salvo_erupt_untagged");

    public List<Func<int, double>> ChanceMultipliers { get; } = new();

    public HashSet<int> KeepsMarkFor { get; } = new();

    private readonly ControlledRandomBool _salvoRoll = new();

    private readonly ControlledRandomBool _eruptRoll = new();

    private readonly HashSet<int> _noSalvo;

    private readonly Erupt _erupt;

    public LunarlightSalvo(Elarion owner) : base(owner, AbilityId, AbilityName)
    {
        BaseCoefficient = Tunings.Of<Tuning>().AgilityCoefficient;
        DamageLogId = LogIds.Effect(DamageEffectId);
        _erupt = new Erupt(owner);
        _noSalvo = [Shoot.AbilityId, DamageLogId, _erupt.DamageLogId];
        owner.OnDamageDealt += OnHit;
        owner.FightBegun += _ =>
        {
            _salvoRoll.Reset();
            _eruptRoll.Reset();
        };
    }

    public Ability Eruption => _erupt;

    public override void Execute(SimulationContext ctx, EnemyTarget target) { }

    private void OnHit(in DamageContext hit)
    {
        if (hit.Target is not { } enemy || hit.SimContext is not { } ctx || hit.Amount <= 0 || _noSalvo.Contains(hit.AbilityId)) return;
        var now = hit.Timestamp;
        if (!enemy.Auras.HasAura(LunarlightMark.Debuff, now)) return;
        var chance = hit.IsCrit ? Tuned.ChanceToProcIfCrit : Tuned.ChanceToProc;
        foreach (var chanceMultiplier in ChanceMultipliers) chance *= chanceMultiplier(hit.AbilityId);
        var keepsMark = KeepsMarkFor.Contains(hit.AbilityId);
        if (!_salvoRoll.Roll(ctx, keepsMark ? KeptMarkProcKey : ProcKey, chance, enemy)) return;
        if (!keepsMark) enemy.Auras.ConsumeStack(LunarlightMark.Debuff, now);
        DealDamage(ctx, enemy);
        var isBarrage = hit.AbilityId == HeartseekerBarrage.AbilityId;
        var erupts = _eruptRoll.Roll(ctx, isBarrage ? EruptProcKey : UntaggedEruptProcKey, Tuned.ChanneledMultiProjectileDebuffTriggerAoeHitChanceToProc);
        if (isBarrage && erupts) _erupt.Strike(ctx, enemy);
    }

    private sealed class Erupt : Ability
    {
        public Erupt(Elarion owner) : base(owner, AbilityId, EruptName)
        {
            var tuned = Tunings.Of<Tuning>();
            BaseCoefficient = tuned.AgilityCoefficient;
            DamageLogId = LogIds.Effect(EruptEffectId);
            AoeTargetThreshold = tuned.AoeTargetCountThreshold;
        }

        public override void Execute(SimulationContext ctx, EnemyTarget target) { }

        public void Strike(SimulationContext ctx, EnemyTarget target) => DealAoeDamage(ctx, ctx.ActiveEnemiesExcept(target));
    }
}
