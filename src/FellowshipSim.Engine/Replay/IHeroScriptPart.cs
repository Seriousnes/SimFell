using System.Text.Json;

namespace FellowshipSim.Engine.Replay;

internal interface IHeroScriptPart
{
    void Follow(in RawEvent rawEvent, ReadOnlySpan<byte> raw);

    void WriteHitTaken(Utf8JsonWriter writer);
}
