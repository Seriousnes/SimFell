namespace FellowshipSim.Core.Domain;

public static class CrowdControlImmunity
{
    public const int CrowdControlImmuneEffectId = 142;

    public const int AllCrowdControlImmunityEffectId = 120;

    public static bool Of(CodexCreature? creature, bool boss) =>
        creature?.Passives.Any(p => p is CrowdControlImmuneEffectId or AllCrowdControlImmunityEffectId) ?? boss;
}
