using System.Collections.Concurrent;
using System.Net;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Jobs;
using FellowshipSim.UI;
using FellowshipSim.UI.Jobs;
using FellowshipSim.UI.Services;
using FellowshipSim.UI.Shared;
using FellowshipSim.UI.Shell;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.HtmlRendering.Infrastructure;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FellowshipSim.Tests.Services;

public sealed class ResultsSidebarTests : IDisposable
{
    private const string FileProblem = "a file could not be read or changed.";

    private static readonly Visitor Tester = new("a1b2", OwnsDataFolder: false);

    private readonly string _data = Path.Combine(Path.GetTempPath(), $"simfell-sidebar-{Guid.NewGuid():N}");

    private readonly RecordedLog _log = new();

    private readonly LockedStore _store;

    public ResultsSidebarTests()
    {
        Directory.CreateDirectory(_data);
        _store = new LockedStore(new DiskBlobStore(_data));
    }

    public void Dispose() => Directory.Delete(_data, recursive: true);

    [Theory]
    [InlineData("Favorite", "class=\"icon-button favorite", StoreCall.Write, "Favorite of Rime sim")]
    [InlineData("Delete", "aria-label=\"Delete\"", StoreCall.Delete, "Delete of Rime sim")]
    [InlineData("pick", "class=\"pick\"", StoreCall.Read, "Open of Rime sim")]
    [InlineData("toggle", "class=\"toggle\"", StoreCall.List, "Read of the saved sims")]
    public async Task A_File_Errors_Toast_Names_The_Action_Without_The_Path_And_The_Log_Has_The_Exception(string button, string markup, StoreCall locked, string action)
    {
        foreach (var error in new Exception[] { new IOException($"The file '{_data}' is in use."), new UnauthorizedAccessException($"Access to the path '{_data}' is denied.") })
        {
            _log.Entries.Clear();
            _store.Locked = null;
            await using var services = Services();
            await services.GetRequiredService<SimResultLibrary>().SaveAsync(Tester, Sim());
            await using var page = new SidebarPage(services, services.GetRequiredService<ILoggerFactory>());
            var html = await page.OpenAsync();
            Assert.Contains(markup, html);
            Assert.DoesNotContain("failed", html);

            _store.Error = error;
            _store.Locked = locked;
            html = await page.ClickAsync(button);

            Assert.Contains($"{action} failed: {FileProblem}", html);
            Assert.DoesNotContain(_data, WebUtility.HtmlDecode(html));
            Assert.Contains("Rime sim", html);
            var entry = Assert.Single(_log.Entries, e => e.Level == LogLevel.Error);
            Assert.Equal($"{action} failed", entry.Text);
            Assert.Same(error, entry.Exception);
        }
    }

    private ServiceProvider Services()
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(_log));
        services.AddSingleton<IBlobStore>(_store);
        services.AddSingleton(Tester);
        services.AddSingleton<IAppViews, NoViews>();
        services.AddSimFellUI(_data);
        return services.BuildServiceProvider();
    }

    private static SavedSim Sim() => new("0123456789abcdef0123456789abcdef", "Rime sim", "Rime", "Main", "rime=\"Main\"", 1,
        new SimResult(100, 100, 100, 0, new Dictionary<string, double> { ["Bite"] = 100 }, 100, 60), new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc));

    public enum StoreCall
    {
        Read,
        Write,
        Delete,
        List,
    }

    private sealed class LockedStore(IBlobStore store) : IBlobStore
    {
        public StoreCall? Locked { get; set; }

        public Exception Error { get; set; } = new IOException();

        private IBlobStore Store(StoreCall call) => call == Locked ? throw Error : store;

        public async Task<string?> ReadAsync(string key, CancellationToken ct = default) => await Store(StoreCall.Read).ReadAsync(key, ct);

        public async Task WriteAsync(string key, string text, CancellationToken ct = default) => await Store(StoreCall.Write).WriteAsync(key, text, ct);

        public async Task DeleteAsync(string key, CancellationToken ct = default) => await Store(StoreCall.Delete).DeleteAsync(key, ct);

        public async Task<IReadOnlyList<string>> ListAsync(string prefix, CancellationToken ct = default) => await Store(StoreCall.List).ListAsync(prefix, ct);
    }

    private sealed record LogEntry(LogLevel Level, string Text, Exception? Exception);

    private sealed class RecordedLog : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<LogEntry> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Enqueue(new LogEntry(logLevel, formatter(state, exception), exception));

        public void Dispose()
        {
        }
    }

    private sealed class NoViews : IAppViews
    {
        public void ShowPage(AppPage page) => throw new NotSupportedException();

        public void ShowDebugger() => throw new NotSupportedException();

        public void ShowDebuggerOpener() => throw new NotSupportedException();

        public void ShowJob(SimJob job) => throw new NotSupportedException();

        public void ShowSavedSim(SavedSim sim) => throw new NotSupportedException();

        public void ShowReview(string htmlFile, string title) => throw new NotSupportedException();
    }

#pragma warning disable BL0006
    private sealed class SidebarPage(IServiceProvider services, ILoggerFactory logs) : StaticHtmlRenderer(services, logs)
    {
        private const string ClickEvent = "onclick";

        private HtmlRootComponent _root;

        public Task<string> OpenAsync() => Dispatcher.InvokeAsync(async () =>
        {
            RenderFragment sidebar = builder =>
            {
                builder.OpenComponent<ResultsSidebar>(0);
                builder.CloseComponent();
            };
            _root = BeginRenderingComponent(typeof(ToastProvider), ParameterView.FromDictionary(new Dictionary<string, object?> { ["ChildContent"] = sidebar }));
            await _root.QuiescenceTask;
            await DispatchClickAsync("toggle");
            return _root.ToHtmlString();
        });

        public Task<string> ClickAsync(string button) => Dispatcher.InvokeAsync(async () =>
        {
            await DispatchClickAsync(button);
            return _root.ToHtmlString();
        });

        private Task DispatchClickAsync(string button) => DispatchEventAsync(ClickOf(0, button)!.Value, null, new MouseEventArgs(), waitForQuiescence: false);

        private ulong? ClickOf(int component, string button)
        {
            var frames = GetCurrentRenderTreeFrames(component);
            var named = false;
            ulong? click = null;
            for (var i = 0; i < frames.Count; i++)
            {
                var frame = frames.Array[i];
                if (frame.FrameType == RenderTreeFrameType.Attribute)
                {
                    if (frame.AttributeName == ClickEvent) click = frame.AttributeEventHandlerId;
                    else if (frame.AttributeName is "class" or "aria-label") named |= frame.AttributeValue as string == button;
                    if (named && click != null) return click;
                    continue;
                }
                (named, click) = (false, null);
                if (frame.FrameType == RenderTreeFrameType.Component && ClickOf(frame.ComponentId, button) is { } inner) return inner;
            }
            return null;
        }
    }
}
