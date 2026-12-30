namespace FellowshipSim.Core.Heroes.Mara.Abilities;

public partial class Backstab : MaraAbility
{
    public static readonly ProcKey FromBehindProcKey = ProcKey.Of("backstab_from_behind");

    private static readonly TallyName AlwaysBehindTallyName = TallyName.Of(GodfallTitanGameCreature.NAME);

    public event Action<SimulationContext, EnemyTarget>? Struck;

    protected virtual ProcKey BehindProcKey => FromBehindProcKey;

    public Backstab(Mara owner) : this(owner, AbilityId, AbilityName)
    {
        UnusableInStealth = true;
    }

    protected Backstab(Mara owner, int id, string name) : base(owner, id, name, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        TargetedOffensive = true;
        BaseCoefficient = tuned.AgilityCoefficient;
        EnergyCost = tuned.AbilityCost;
        BreaksStealth = true;
        Hit += (in hit) =>
        {
            if (hit.SimContext is { } ctx) GenerateComboPoints(ctx, hit.IsCrit ? Tuned.ComboPointGainAtCrit : Tuned.ComboPointGain, hit.Target);
        };
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        Pay(ctx);
        var behind = target.TallyName == AlwaysBehindTallyName || ctx.Outcomes.RollProc(BehindProcKey, Mara.Tuned.BehindShare, ctx, target);
        DealDamage(ctx, target, damageMultiplier: behind ? Tuned.DamageMultiplierBehind : 1.0);
        Struck?.Invoke(ctx, target);
    }
}
