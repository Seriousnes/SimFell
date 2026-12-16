namespace FellowshipSim.Core.Heroes.Gunde.Abilities;

public partial class RecklessAbandon : GundeAbility
{
    public const int BuffEffectId = 3247;

    public static readonly AuraDef Buff = AuraDef.Effect(AbilityName, BuffEffectId, AbilityDuration);

    public double BonusDurationSeconds { get; set; }

    public RecklessAbandon(Gunde owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        SetCooldown(AbilityCooldown);
        IgnoresGcd = true;
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        Gunde.Auras.Apply(BonusDurationSeconds > 0 ? Buff.WithDuration(AbilityDuration + BonusDurationSeconds) : Buff, ctx.CurrentTime);
    }
}
