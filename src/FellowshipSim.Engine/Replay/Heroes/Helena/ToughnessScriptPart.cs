using System.Text.Json;
using HelenaHero = FellowshipSim.Core.Heroes.Helena.Helena;

namespace FellowshipSim.Engine.Replay.Heroes.Helena;

internal sealed class ToughnessScriptPart(int owner, int player) : IHeroScriptPart
{
    private static readonly int LogType = LogResources.All.First(l => l.Resource == HelenaHero.Toughness).LogResourceType;
    private static readonly JsonEncodedText TierShareName = JsonEncodedText.Encode(ToughnessScriptFields.TierShare);
    private static readonly JsonEncodedText AllyShareName = JsonEncodedText.Encode(ToughnessScriptFields.AllyShare);

    private readonly ToughnessTierModel _model = new();
    private readonly List<RawResource> _resources = new();
    private double? _tierShare;
    private double? _allyShare;

    public void Follow(in RawEvent rawEvent, ReadOnlySpan<byte> raw)
    {
        _tierShare = null;
        _allyShare = null;
        var onOwner = rawEvent.TargetId == owner;
        if (onOwner || rawEvent.SourceId == owner)
        {
            var share = FollowOwner(in rawEvent, onOwner, raw);
            if (owner == player) _tierShare = share;
        }
        else if (owner != player && rawEvent.Type == RawEventType.Damage && rawEvent.TargetId == player)
        {
            _allyShare = _model.ShareAt(rawEvent.Timestamp);
        }
    }

    public void WriteHitTaken(Utf8JsonWriter writer)
    {
        if (_tierShare is { } tierShare) writer.WriteNumber(TierShareName, tierShare);
        if (_allyShare is { } allyShare) writer.WriteNumber(AllyShareName, allyShare);
    }

    private double? FollowOwner(in RawEvent rawEvent, bool onOwner, ReadOnlySpan<byte> raw)
    {
        ref readonly var resources = ref onOwner ? ref rawEvent.TargetResources : ref rawEvent.SourceResources;
        var reading = Reading(in resources, raw);
        var avoided = rawEvent.HitType is (int)RawHitType.Miss or (int)RawHitType.Dodge or (int)RawHitType.Parry or (int)RawHitType.Immune;
        if (rawEvent.Type == RawEventType.Damage && onOwner && !avoided)
        {
            var absorbed = rawEvent.Absorbed.Number(raw);
            var health = resources.HasAbsorb && resources.Absorb > 0 ? 0.0 : Math.Max(rawEvent.Amount.Number(raw) - absorbed, 0.0);
            var damage = health + absorbed;
            var writes = rawEvent.HitType != (int)RawHitType.Block && damage > 0;
            return _model.Hit(rawEvent.Timestamp, rawEvent.SourceId, writes, damage, reading);
        }
        var ownerSide = onOwner && (rawEvent.Type == RawEventType.Absorbed || (rawEvent.IsAura && rawEvent.SourceId == owner));
        _model.Observe(rawEvent.Timestamp, rawEvent.SourceId, ownerSide, reading);
        return null;
    }

    private ToughnessTierModel.Reading? Reading(in RawUnitResources resources, ReadOnlySpan<byte> raw)
    {
        _resources.Clear();
        resources.ReadInto(raw, _resources);
        ToughnessTierModel.Reading? reading = null;
        foreach (var (type, amount, max) in _resources)
        {
            if (type == LogType && max > 0) reading = new ToughnessTierModel.Reading(amount, max);
        }
        return reading;
    }
}
