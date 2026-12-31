using System.Text.Json.Serialization;

namespace FellowshipSim.Core.Domain;

[JsonConverter(typeof(JsonStringEnumConverter<HeroPosition>))]
public enum HeroPosition
{
    Front,
    Back,
}
