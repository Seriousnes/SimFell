using System.Text.Json;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Overrides;
using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.Engine;

internal static class OverriddenSim
{
    private const string Error = "The fight stops on an error";

    public static T Run<T>(IReadOnlyList<EngineOverride>? overrides, Func<T> work)
    {
        if (overrides is not { Count: > 0 }) return work();
        try
        {
            return work();
        }
        catch (Exception exception) when (exception is not (OperationCanceledException or SimEngineException))
        {
            throw Problem(overrides, exception);
        }
    }

    public static SimResult Checked(SimResult result, IReadOnlyList<EngineOverride>? overrides)
    {
        if (overrides is not { Count: > 0 }) return result;
        if (!double.IsFinite(result.MeanDps)) throw Problem(overrides, new BrokenFightException(BrokenFightException.NoDps));
        try
        {
            JsonSerializer.Serialize(Stream.Null, result, JsonSerializerOptions.Web);
            return result;
        }
        catch (ArgumentException)
        {
            throw Problem(overrides, new BrokenFightException(BrokenFightException.NoResult));
        }
    }

    public static RankChunk Checked(RankChunk chunk, IReadOnlyList<EngineOverride>? overrides)
    {
        if (overrides is not { Count: > 0 }) return chunk;
        if (!chunk.Dps.All(double.IsFinite)) throw Problem(overrides, new BrokenFightException(BrokenFightException.NoDps));
        return chunk.Survival?.All(float.IsFinite) != false ? chunk : throw Problem(overrides, new BrokenFightException(BrokenFightException.NoResult));
    }

    private static SimEngineException Problem(IReadOnlyList<EngineOverride> overrides, Exception exception)
    {
        IReadOnlyList<Exception> causes = exception is AggregateException { InnerExceptions.Count: > 0 } several ? several.Flatten().InnerExceptions : [exception];
        var broken = causes.OfType<BrokenFightException>().FirstOrDefault();
        var lines = string.Join(", ", EngineOverrides.Of(overrides).Entries.Select(entry => EngineOverrideLine.Format(entry)[EngineOverrideLine.Prefix.Length..]));
        return new SimEngineException($"{broken?.Message ?? Error} with these overrides: {lines}", exception);
    }
}
