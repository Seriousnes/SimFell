using FellowshipSim.Core.Heroes.Tariq.Abilities;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Customization.Legendaries;

public partial class ExecutionersGrin : Legendary
{
    public const int BuffEffectId = 2267;
    public const int MaxStacks = 2;
    public const double FurySpent = 30.0;
    public static readonly ProcKey ProcKey = ProcKey.Of("executioners_grin");

    public static readonly AuraDef Buff = AuraDef.Tuned(t => AuraDef.Effect("Executioner's Grin", BuffEffectId,
        t.Of<Tuning>().BuffDuration, t.Of<Tuning>().MaxStacks) with { IsProc = true });

    public override void Bind(Hero hero)
    {
        if (hero.GetAbility<CullingStrike>() is not { } cullingStrike) return;
        cullingStrike.FreeStrike = Buff;
        cullingStrike.FreeStrikeFury = Tuned.FurySpent;
        var roll = new ControlledRandomBool();
        SimulationContext? fight = null;
        hero.OnCastCompleted += (ability, _, now) =>
        {
            if (!GameAbilityTags.PrimarySkills.Contains(ability.Id) || hero.SimContext is not { } ctx) return;
            if (fight != ctx)
            {
                fight = ctx;
                roll.Reset();
            }
            if (roll.Roll(ctx, ProcKey, Tuned.Chance) && Tuned.MaxStacks > 0) hero.Auras.Apply(Buff, now);
        };
    }
}
