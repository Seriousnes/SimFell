using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko.Talents;
using FellowshipSim.Core.Heroes.Sylvie.Talents;
using FellowshipSim.Core.Heroes.Xavian.Talents;

namespace FellowshipSim.Engine.Replay;

internal static class EnemyAttackSpeedDebuffs
{
    private static readonly Dictionary<int, AuraDef> ByLogId =
        new[] { DebilitatingVortex.Debuff, ImposingPresence.Debuff, RowdyRootsap.Debuff }.ToDictionary(debuff => debuff.LogId);

    public static AuraDef? Of(int logId) => ByLogId.GetValueOrDefault(logId);

    public static double SwingRateOf(IEnumerable<AuraDef> debuffs)
    {
        var fold = new ModifierFold();
        foreach (var debuff in debuffs)
        {
            foreach (var modifier in debuff.Modifiers)
            {
                if (modifier.Type == StatType.AttackSpeed) fold.Accept(modifier, 1);
            }
        }
        return Math.Clamp(fold.Apply(1.0), EnemyTarget.LeastAttackSpeed, EnemyTarget.MostAttackSpeed);
    }
}
