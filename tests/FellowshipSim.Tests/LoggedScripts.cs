using FellowshipSim.Engine.Replay;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

internal static class LoggedScripts
{
    public static ReplayScript? Of(byte[] raw, int playerId, string fight, ITestOutputHelper output)
    {
        try
        {
            return ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, playerId));
        }
        catch (ArgumentException problem)
        {
            output.WriteLine($"{fight} has no script: {problem.Message}");
            return null;
        }
    }
}
