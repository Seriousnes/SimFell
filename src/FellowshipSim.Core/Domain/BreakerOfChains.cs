namespace FellowshipSim.Core.Domain;

public static class BreakerOfChains
{
    public const int EffectId = 2122;

    public static readonly AuraDef Buff = CreatureEffectAuras.AuraOf(
        SlavebindTotemGameCreature.Abilities.SelectMany(slot => slot.Applies).Single(effect => effect.Id == EffectId))!;
}
