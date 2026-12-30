namespace FellowshipSim.Core.Heroes.Gunde.Abilities;

public partial class Attack : GundeAbility
{
    public const double SwingSeconds = 1.0;
    public const double MissChance = DamageTakenFormula.MissChance;
    public const double DodgeChance = 0.05;
    public const double SwingShareFromTheFront = 0.34;
    public static readonly ProcKey MissedProcKey = ProcKey.Of("gunde_attack_missed");
    public static readonly ProcKey DodgedProcKey = ProcKey.Of("gunde_attack_dodged");

    public Attack(Gunde owner) : base(owner, AbilityId, AbilityName)
    {
        var tuned = Tunings.Of<Tuning>();
        BaseCoefficient = tuned.StrengthCoefficient;
        SetCooldown(tuned.SwingSeconds, scalesWithHaste: true);
        IgnoresCooldownRecovery = true;
        IgnoresCooldownReduction = true;
        IsAutoAttack = true;
        IgnoresGcd = true;
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        if (target is not { IsSleeping: false }) return;
        var avoided = ctx.Outcomes.RollProc(MissedProcKey, Tuned.MissChance, ctx, target)
            || ctx.Outcomes.RollProc(DodgedProcKey, target.IsCasting ? 0.0 : Tuned.DodgeChance * Tuned.SwingShareFromTheFront, ctx, target);
        DealDamage(ctx, target, avoided ? 0.0 : 1.0, canCrit: !avoided);
    }
}
