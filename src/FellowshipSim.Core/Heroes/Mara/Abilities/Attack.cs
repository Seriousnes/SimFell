namespace FellowshipSim.Core.Heroes.Mara.Abilities;

public partial class Attack : MaraAbility
{
    public const double MissChance = DamageTakenFormula.MissChance;
    public const double DodgeChance = 0.05;
    public static readonly ProcKey MissedProcKey = ProcKey.Of("mara_attack_missed");
    public static readonly ProcKey DodgedProcKey = ProcKey.Of("mara_attack_dodged");

    public event Action<SimulationContext, EnemyTarget>? Swung;

    public Attack(Mara owner) : base(owner, AbilityId, AbilityName)
    {
        var tuned = Tunings.Of<Tuning>();
        BaseCoefficient = tuned.AgilityCoefficient;
        SetCooldown(tuned.SwingTimer, scalesWithHaste: true);
        IgnoresCooldownRecovery = true;
        IgnoresCooldownReduction = true;
        IsAutoAttack = true;
        IgnoresGcd = true;
        UnusableInStealth = true;
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        if (target is not { IsSleeping: false }) return;
        var avoided = ctx.Outcomes.RollProc(MissedProcKey, Tuned.MissChance, ctx, target)
            || ctx.Outcomes.RollProc(DodgedProcKey, target.IsCasting || ctx.Outcomes.StrikesFromBehind(DamageLogId, target, ctx) ? 0.0 : Tuned.DodgeChance, ctx, target);
        DealDamage(ctx, target, avoided ? 0.0 : 1.0, canCrit: !avoided);
        Swung?.Invoke(ctx, target);
    }
}
