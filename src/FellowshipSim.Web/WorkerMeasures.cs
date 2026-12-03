using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json;
using FellowshipSim.Core.Dungeons;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;

namespace FellowshipSim.Web;

/// <summary>
/// A sim worker's measures for benchmarks/wasm/worker-memory.mjs, which runs a worker's runtime in Node: its managed heap,
/// its collections, a sim's chunk count, the default dungeon, a replay script built alone, and a first replay of a fight with FellowshipLogs' answers
/// from the script. <see cref="StaticConstructors"/> is tests/wasm/static-constructors.mjs's, which runs a Debug build's
/// runtime in headless Chrome.
/// </summary>
public static partial class WorkerMeasures
{
    /// <summary>The managed heap's bytes after a full collection, and the collections so far, as JSON.</summary>
    [JSExport]
    public static string Memory()
    {
        long heap = GC.GetTotalMemory(forceFullCollection: true);
        return JsonSerializer.Serialize(new { heap, collections = GC.CollectionCount(0) });
    }

    /// <summary>The chunks of a sim with these settings (<see cref="SimChunks.Count"/>).</summary>
    [JSExport]
    public static int ChunkCount(string settingsJson) => SimChunks.Count(JsonSerializer.Deserialize<SimSettings>(settingsJson, SimChunks.Json)!);

    /// <summary>The default dungeon as JSON.</summary>
    [JSExport]
    public static string DefaultDungeon() => JsonSerializer.Serialize(DefaultDungeons.Default, SimChunks.Json);

    /// <summary>
    /// <see cref="SimWorker.ReviewFight(string, int, int, string, string, string, int)"/> with each FellowshipLogs answer
    /// from the script's <c>answer</c> (<see cref="Answer"/>).
    /// </summary>
    [JSExport]
    public static Task<JSObject> ReviewFight(string reportCode, int fightId, int playerId) =>
        SimWorker.ReviewFight(FellowshipLogsClient.ForUser(new HttpClient(new FromScript()), "token"), reportCode, fightId, playerId,
            new Progress<string>());

    /// <summary>The replay script of player <paramref name="playerId"/> in a raw fight's UTF-8 JSON, built alone: its length.</summary>
    [JSExport]
    public static int BuildScript(byte[] rawFight, int playerId) => ReplayScriptBuilder.Build(new RawFightHolder(rawFight), playerId).Length;

    /// <summary>
    /// Runs the static constructor of every type in the app's own assemblies and gives each failure as JSON: the type and
    /// the error's text. A Debug build's interpreter in a browser refuses a method with 64 KB of locals ("locals size too
    /// big"), so a generated initializer of that size stops the dev server's app.
    /// </summary>
    [JSExport]
    public static string StaticConstructors()
    {
        // The app's own assemblies: this one, and each one it reaches with the same first name (FellowshipSim).
        var own = typeof(WorkerMeasures).Assembly;
        string prefix = own.GetName().Name!.Split('.')[0] + ".";
        var assemblies = new Dictionary<string, Assembly>();
        var pending = new Queue<Assembly>([own]);
        while (pending.TryDequeue(out var assembly))
        {
            if (!assemblies.TryAdd(assembly.GetName().Name!, assembly)) continue;
            foreach (var reference in assembly.GetReferencedAssemblies().Where(r => r.Name!.StartsWith(prefix, StringComparison.Ordinal)))
            {
                pending.Enqueue(Assembly.Load(reference));
            }
        }

        int types = 0;
        var failures = new List<object>();
        foreach (var type in assemblies.Values.SelectMany(a => a.GetTypes()).Where(t => !t.ContainsGenericParameters))
        {
            types++;
            try
            {
                RuntimeHelpers.RunClassConstructor(type.TypeHandle);
            }
            catch (Exception e)
            {
                failures.Add(new { type = type.FullName, error = (e.InnerException ?? e).Message });
            }
        }
        return JsonSerializer.Serialize(new { assemblies = assemblies.Keys.Order(), types, failures });
    }

    /// <summary>The script's answer to a FellowshipLogs query (the request's JSON body).</summary>
    [JSImport("answer", "workerMeasures")]
    private static partial string Answer(string query);

    private sealed class FromScript : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            new(HttpStatusCode.OK)
            {
                Content = new StringContent(Answer(await request.Content!.ReadAsStringAsync(ct)), Encoding.UTF8, "application/json"),
            };
    }
}
