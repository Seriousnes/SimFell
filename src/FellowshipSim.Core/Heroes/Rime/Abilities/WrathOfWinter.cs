using FellowshipSim.Core.Heroes.Rime.Talents;

namespace FellowshipSim.Core.Heroes.Rime.Abilities;

public partial class WrathOfWinter : RimeAbility
{
    public const int BuffEffectId = 1387;
    public const double BuffSeconds = 20.0;
    public const double BuffDamage = 1.2;
    public const double OrbIntervalSeconds = 4.0;

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect("Wrath of Winter", BuffEffectId, t.Of<Tuning>().BuffSeconds,
        modifiers: StatModifier.More(StatType.DamageScale, t.Of<Tuning>().BuffDamage)));

    private PeriodicEffect? _orbs;

    public WrathOfWinter(Rime owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        CastTime = SimTime.FromSeconds(AbilityCastTime);
        IgnoresGcd = true;
        owner.FightBegun += _ => _orbs = null;
        owner.OnDied += ctx => _orbs?.Stop(ctx);
    }

    protected override bool CanCast(SimulationContext ctx, bool explain, out CastRefusal refusal)
    {
        var points = Owner.ResourceAmount(Hero.SpiritPoints);
        if (points < Owner.SpiritAbilityCost)
        {
            refusal = new(CastRefusalKind.Requirement, explain ? $"{Name} needs {Owner.SpiritAbilityCost:0} Spirit Points (have {points:0.#})" : null);
            return false;
        }
        return base.CanCast(ctx, explain, out refusal);
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        var hero = Rime;
        hero.Resources.Consume(Hero.SpiritPoints, Math.Min(hero.SpiritAbilityCost, hero.ResourceAmount(Hero.SpiritPoints)));
        hero.ActivateSpiritOfHeroism(ctx);
        hero.Auras.Apply(Buff, ctx.CurrentTime);

        var duration = Tunings.Aura(Buff).Duration.TotalSeconds;
        var period = Tuned.OrbIntervalSeconds / (1.0 + hero.GetHaste(ctx.CurrentTime));
        _orbs = PeriodicEffect.Begin(ctx, Name, duration, period, tickOnStart: true, partialFinalTick: false,
            onTick: (c, _) => hero.GenerateWinterOrbs(1, c));
        TriggerCooldown(ctx);
    }
}
