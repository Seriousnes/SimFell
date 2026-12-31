namespace FellowshipSim.Core.Heroes.Sylvie;

public static class NaturalSelection
{
    public const string EffectName = "Natural Selection";

    public const int BuffEffectId = 2731;

    public const double StaminaMultiplier = 1.25;

    public static readonly AuraDef Buff = AuraDef.Effect(EffectName, BuffEffectId, modifiers: StatModifier.Increased(StatType.Stamina, StaminaMultiplier));
}
