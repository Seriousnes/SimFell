using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;
using FellowshipSim.UI;
using FellowshipSim.UI.Services;
using FellowshipSim.Web;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton<BrowserDataFolder>();
builder.Services.AddSingleton<SimWorkerPool>();
builder.Services.AddSingleton<ISimEngine, WorkerSimEngine>();
builder.Services.AddSingleton(CandidateLimits.Browser);
builder.Services.AddSingleton<IReviewPages, BrowserReviewPages>();
builder.Services.AddSingleton<IFightReviewer, WorkerFightReviewer>();
builder.Services.AddSingleton<IFightImporter, WorkerFightImporter>();
builder.Services.AddSingleton<ISignInLauncher, BrowserSignInLauncher>();
builder.Services.AddSingleton(Visitor.DataFolderOwner);
builder.Services.AddSingleton(BuildMetadata.SavedReports);
builder.Services.AddSimFellUI(BrowserDataFolder.Root).AddSimFellWebShell();

var host = builder.Build();
try
{
    await PrepareAsync(host.Services);
}
catch (Exception exception)
{
    await host.Services.GetRequiredService<IJSRuntime>().InvokeVoidAsync("simfellStartFailed", exception.ToString());
    throw;
}
await host.RunAsync();

static async Task PrepareAsync(IServiceProvider services)
{
    var pool = services.GetRequiredService<SimWorkerPool>();
    SimThreads.Available = await pool.SizeAsync();
    SimThreads.Default = Math.Min(SimThreads.Available, SimThreads.HalfOf(await pool.CoresAsync()));
    var data = services.GetRequiredService<BrowserDataFolder>();
    await data.RestoreAsync();
    data.KeepSaving();
    WorkerMeasures.PageEngine = services.GetRequiredService<ISimEngine>();
}
