using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Sylvie.Abilities;

namespace FellowshipSim.Engine.Replay;

internal static class EnemyDamageDebuffs
{
    private static readonly Dictionary<int, double> ScaleByLogId =
        new[] { SpiritedVortex.Enfeebled, EnfeeblingRootsap.Debuff }.ToDictionary(debuff => debuff.LogId, ScaleOf);

    public static double? Of(int logId) => ScaleByLogId.TryGetValue(logId, out var scale) ? scale : null;

    private static double ScaleOf(AuraDef debuff) =>
        debuff.Modifiers.Where(m => m.Type == StatType.DamageScale).Aggregate(1.0, (scale, modifier) => scale * modifier.Value);
}
