using FellowshipSim.Core.Heroes.Helena;
using FellowshipSim.Engine.Replay.Heroes.Helena;

namespace FellowshipSim.Engine.Replay;

internal static class HeroReplayParts
{
    public static readonly HeroReplayPart[] All =
    [
        new(Helena.HeroName, (owner, player) => new ToughnessScriptPart(owner, player), (_, ctx) => new ToughnessHitPart(ctx)),
    ];
}
