using System.Text.Json;
using System.Text.Json.Serialization;
using FellowshipSim.Logs;

namespace FellowshipSim.Engine;

public sealed record SimProfileResults(GamePatch Patch, string EngineVersion, DateTime CreatedAt, IReadOnlyList<SimProfileResult> Profiles)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerOptions.Web) { RespectRequiredConstructorParameters = true };

    [JsonIgnore]
    public SimProfileReport Report => new(Patch, EngineVersion, CreatedAt, [.. Profiles.Select(p => p.Row)]);

    [JsonIgnore]
    public IReadOnlyList<SimResult> Results => [.. Profiles.Select(p => p.Result)];

    public static SimProfileResults Merge(IReadOnlyList<SimProfileResults> parts)
    {
        var patches = parts.Select(p => p.Patch).Distinct().ToList();
        if (patches.Count != 1) throw new SimEngineException($"The results of one report are of one patch, not {patches.Count} ({string.Join(", ", patches.Select(p => p.Name))}).");
        var versions = parts.Select(p => p.EngineVersion).Distinct().ToList();
        if (versions.Count != 1) throw new SimEngineException($"The results of one report are of one engine version, not {versions.Count} ({string.Join(", ", versions)}).");
        return new SimProfileResults(patches[0], versions[0], parts.Max(p => p.CreatedAt), [.. parts.SelectMany(p => p.Profiles)]);
    }
}
