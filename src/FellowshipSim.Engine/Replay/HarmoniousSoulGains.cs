using FellowshipSim.Core.Customization.Gems;

namespace FellowshipSim.Engine.Replay;

internal sealed class HarmoniousSoulGains
{
    public const double DeathWindowMs = 20;

    private static readonly HashSet<double> SoulLogIds = [LogIds.Effect(Diamond.HarmoniousSoulSmallEffectId), LogIds.Effect(Diamond.HarmoniousSoulMediumEffectId)];

    private readonly List<double> _deaths = new();
    private readonly List<double> _gains = new();

    public void Read(in RawEvent rawEvent, int playerId, bool onEnemy)
    {
        if (rawEvent.Type == RawEventType.Death && onEnemy) _deaths.Add(rawEvent.Timestamp);
        else if (rawEvent.Type is RawEventType.ApplyBuff or RawEventType.ApplyBuffStack or RawEventType.RefreshBuff
                 && rawEvent.SourceId == playerId && rawEvent.TargetId == playerId && SoulLogIds.Contains(rawEvent.AbilityGameId))
        {
            _gains.Add(rawEvent.Timestamp);
        }
    }

    public IEnumerable<double> WithoutLoggedDeath() => _gains.Where(gain => !_deaths.Any(death => Math.Abs(death - gain) <= DeathWindowMs));
}
