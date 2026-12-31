using FellowshipSim.Core.Heroes.Elarion.Abilities;

namespace FellowshipSim.Core.Heroes.Elarion.Talents;

public partial class LethalShots : Talent
{
    public static readonly ProcKey ProcKey = ProcKey.Of("lethal_shots");

    public override string Name => TalentName;
    public override int Id => TalentId;

    private readonly ControlledRandomBool _roll = new();

    public override void Bind(Hero hero)
    {
        hero.FightBegun += _ => _roll.Reset();
        hero.OnCastResolving += cast =>
        {
            if (cast.Ability is not HighwindArrow || hero.SimContext is not { } ctx) return;
            if (_roll.Roll(ctx, ProcKey, Tuned.ChanceToHaveIncreasedCritChanceProcChance)) cast.CritChance += Tuned.ChanceToHaveIncreasedCritChanceAddedCritChance;
        };
    }
}
