using FellowshipSim.Core.Domain;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

internal readonly record struct HitDisagreement(string Fight, double Time, string Ability, double Log, double Engine, string Kind)
{
    public const double LoggedTermsTolerance = 2.0;

    public static HitDisagreement? Of(string fight, HitTakenPair pair, string kind)
    {
        var log = pair.Log;
        if (pair.Engine.Outcome != IncomingOutcomes.FromHitType(log.HitType))
            return new HitDisagreement(fight, log.Time, log.AbilityName, pair.LogAfterMitigation, pair.EngineAfterMitigation, $"{kind}, outcome {pair.Engine.Outcome} for the log's {IncomingOutcomes.FromHitType(log.HitType)}");
        return Math.Abs(pair.EngineAfterMitigation - pair.LogAfterMitigation) > LoggedTermsTolerance
            ? new HitDisagreement(fight, log.Time, log.AbilityName, pair.LogAfterMitigation, pair.EngineAfterMitigation, kind)
            : null;
    }

    public override string ToString() => $"{Fight} @ {Time:F3} {Ability} ({Kind}): log after mitigation {Log:F0}, engine {Engine:F1}";
}
