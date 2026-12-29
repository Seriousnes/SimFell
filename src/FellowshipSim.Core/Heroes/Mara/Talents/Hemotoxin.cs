using FellowshipSim.Core.Heroes.Mara.Abilities;

namespace FellowshipSim.Core.Heroes.Mara.Talents;

public partial class Hemotoxin : Talent
{
    public const int PoisonEffectId = 2337;
    public const int BurstEffectId = 2338;
    public const int MaxStacks = 3;
    public static readonly ProcKey ProcKey = ProcKey.Of("hemotoxin");

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var mara = (Mara)hero;
        var roll = new ControlledRandomBool();
        hero.FightBegun += _ => roll.Reset();
        var poison = new Poison(mara);
        var burst = new Burst(mara);
        mara.PoisonDamageIds.UnionWith([poison.DamageLogId, burst.DamageLogId]);
        mara.Register(poison.Debuff);

        void Roll(SimulationContext ctx, EnemyTarget target)
        {
            if (roll.Roll(ctx, ProcKey, Tuned.ExplosivePoisonChance, target)) poison.AddStack(ctx, target);
        }
        foreach (var backstab in mara.Abilities.OfType<Backstab>()) backstab.Struck += Roll;
        if (mara.GetAbility<WidowsBite>() is { } widowsBite) widowsBite.Struck += Roll;
        if (mara.GetAbility<Attack>() is { } attack) attack.Swung += Roll;

        if (mara.GetAbility<HemorrhagingStrike>() is not { } strike) return;
        strike.Struck += (ctx, target, points) =>
        {
            if (!poison.ConsumeStack(ctx, target)) return;
            var hemorrhage = mara.Hemorrhage;
            var bleedSeconds = hemorrhage.AppliedSeconds(ctx, target, strike.BleedSeconds(points));
            var damage = hemorrhage.TickDamage(ctx, target) * hemorrhage.TicksAtApplication(bleedSeconds, ctx.CurrentTime) * Tuned.BleedToPoisonDamageMultiplier;
            burst.Strike(ctx, target, damage);
            var nearby = ctx.ActiveEnemiesExcept(target);
            if (nearby.Count == 0) return;
            var falloff = nearby.Count > Tuned.TargetScalingThreshold ? Math.Sqrt((double)Tuned.TargetScalingThreshold / nearby.Count) : 1.0;
            foreach (var enemy in nearby) burst.Strike(ctx, enemy, damage * Tuned.AreaDamageMultiplier * falloff);
        };
    }

    private sealed class Poison : MaraDot
    {
        public Poison(Mara owner) : base(owner, PoisonEffectId, TalentName, owner.Tunings.Of<Tuning>().ExplosivePoisonPoisonAgilityCoefficient,
            owner.Tunings.Of<Tuning>().ExplosivePoisonPoisonTickInterval, owner.Tunings.Of<Tuning>().ExplosivePoisonPoisonDuration)
        {
            DamageOverTime = true;
            _maxStacks = Tunings.Of<Tuning>().MaxStacks;
        }

        private readonly int _maxStacks;

        public void AddStack(SimulationContext ctx, EnemyTarget target)
        {
            if (_maxStacks > 0) ApplyStack(ctx, target, _maxStacks);
        }
    }

    private sealed class Burst : MaraAbility
    {
        public Burst(Mara owner) : base(owner, LogIds.Effect(BurstEffectId), TalentName) { }

        public void Strike(SimulationContext ctx, EnemyTarget target, double damage) =>
            ctx.ApplyDamage(Owner, target, damage, DamageLogId, TallyName, canCrit: true, Owner.CritChanceAgainst(target, ctx.CurrentTime),
                CritMultiplierAt(ctx.CurrentTime));

        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
