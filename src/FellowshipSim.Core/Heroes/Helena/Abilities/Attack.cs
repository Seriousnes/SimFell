namespace FellowshipSim.Core.Heroes.Helena.Abilities;

public partial class Attack : HelenaAbility
{
    public const double SwingSeconds = 2.5;

    public const double MissChance = DamageTakenFormula.MissChance;
    public const double DodgeChance = 0.05;
    public static readonly ProcKey MissedProcKey = ProcKey.Of("helena_attack_missed");
    public static readonly ProcKey DodgedProcKey = ProcKey.Of("helena_attack_dodged");

    public event Action<SimulationContext, EnemyTarget>? Avoided;

    public Attack(Helena owner) : base(owner, AbilityId, AbilityName)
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
            || ctx.Outcomes.RollProc(DodgedProcKey, target.IsCasting ? 0.0 : Tuned.DodgeChance, ctx, target);
        DealDamage(ctx, target, avoided ? 0.0 : 1.0, canCrit: !avoided, onLanded: avoided ? AvoidedBy(target) : null);
    }

    private Action<SimulationContext, double> AvoidedBy(EnemyTarget target) => (ctx, _) => Avoided?.Invoke(ctx, target);
}
