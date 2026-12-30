using System.Text.Json;

namespace FellowshipSim.Engine.Replay;

internal struct RawUnitResources
{
    public bool HasHitPoints;
    public double HitPoints;
    public bool HasMaxHitPoints;
    public double MaxHitPoints;
    public RawSlice MaxHitPointsText;
    public bool HasAbsorb;
    public double Absorb;
    public bool HasPosition;
    public double PositionX, PositionY;
    public bool HasFacing;
    public double Facing;
    public RawSlice Resources;

    public const double FacingUnitsPerRadian = 100.0;

    public static bool? IsBehind(in RawUnitResources unit, in RawUnitResources target)
    {
        if (!unit.HasPosition || !target.HasPosition || !target.HasFacing) return null;
        var towardsUnit = Math.Atan2(unit.PositionY - target.PositionY, unit.PositionX - target.PositionX);
        return Math.Cos(towardsUnit + target.Facing / FacingUnitsPerRadian) <= 0.0;
    }

    public static RawUnitResources Read(ref Utf8JsonReader reader, int offset)
    {
        var resources = default(RawUnitResources);
        var hasX = false;
        var hasY = false;
        if (reader.TokenType != JsonTokenType.StartObject) return resources;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            if (reader.ValueTextEquals(RawEventNames.UnitHitPoints.EncodedUtf8Bytes))
            {
                reader.Read();
                resources.HasHitPoints = reader.TokenType != JsonTokenType.Null;
                resources.HitPoints = RawEvent.Num(ref reader);
            }
            else if (reader.ValueTextEquals(RawEventNames.UnitMaxHitPoints.EncodedUtf8Bytes))
            {
                reader.Read();
                resources.HasMaxHitPoints = reader.TokenType != JsonTokenType.Null;
                resources.MaxHitPoints = RawEvent.Num(ref reader);
                resources.MaxHitPointsText = RawSlice.Read(ref reader, offset);
            }
            else if (reader.ValueTextEquals(RawEventNames.UnitAbsorb.EncodedUtf8Bytes))
            {
                reader.Read();
                resources.HasAbsorb = reader.TokenType == JsonTokenType.Number;
                resources.Absorb = RawEvent.Num(ref reader);
            }
            else if (reader.ValueTextEquals(RawEventNames.UnitPositionX.EncodedUtf8Bytes))
            {
                reader.Read();
                hasX = reader.TokenType == JsonTokenType.Number;
                resources.PositionX = RawEvent.Num(ref reader);
            }
            else if (reader.ValueTextEquals(RawEventNames.UnitPositionY.EncodedUtf8Bytes))
            {
                reader.Read();
                hasY = reader.TokenType == JsonTokenType.Number;
                resources.PositionY = RawEvent.Num(ref reader);
            }
            else if (reader.ValueTextEquals(RawEventNames.UnitFacing.EncodedUtf8Bytes))
            {
                reader.Read();
                resources.HasFacing = reader.TokenType == JsonTokenType.Number;
                resources.Facing = RawEvent.Num(ref reader);
            }
            else if (reader.ValueTextEquals(RawEventNames.UnitResources.EncodedUtf8Bytes))
            {
                reader.Read();
                resources.Resources = reader.TokenType == JsonTokenType.StartArray ? RawSlice.Read(ref reader, offset) : default;
            }
            else
            {
                reader.Read();
            }
            if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray) reader.Skip();
        }
        resources.HasPosition = hasX && hasY;
        return resources;
    }
}
