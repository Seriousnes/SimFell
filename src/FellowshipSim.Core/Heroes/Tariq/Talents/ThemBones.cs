using FellowshipSim.Core.Heroes.Tariq.Abilities;

namespace FellowshipSim.Core.Heroes.Tariq.Talents;

public partial class ThemBones : Talent
{
    public static readonly ProcKey ProcKey = ProcKey.Of("them_bones");

    private readonly ControlledRandomBool _stream = new();

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        hero.FightBegun += _ => _stream.Reset();
        hero.OnCastResolving += cast =>
        {
            if (cast.Ability is not SkullCrusher || hero.SimContext is not { } ctx) return;
            if (_stream.Roll(ctx, ProcKey, Tuned.ProcAddedCritChanceChance, cast.Target)) cast.CritChance += Tuned.ProcAddedCritChanceAddedCritChance;
        };
    }
}
