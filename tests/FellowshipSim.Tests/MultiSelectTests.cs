using System.Net;
using FellowshipSim.UI.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace FellowshipSim.Tests;

public class MultiSelectTests
{
    private static async Task<string> RenderAsync(params IReadOnlyList<SelectOption> options)
    {
        await using var services = new ServiceCollection().AddSingleton<IJSRuntime, NoScript>().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["Label"] = "Dungeons", ["Options"] = options });
        return WebUtility.HtmlDecode(await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<MultiSelect>(parameters)).ToHtmlString()));
    }

    [Fact]
    public async Task Each_Selected_Option_Is_A_Badge_With_A_Remove_Button()
    {
        var html = await RenderAsync(new("a", "Stormwatch", true), new("b", "Wyrmheart", true, Note: "not at 7"), new("c", "Silken Hollow", false));

        Assert.Equal(2, html.Split("class=\"badge\"").Length - 1);
        Assert.Contains("aria-label=\"Remove Stormwatch\"", html);
        Assert.Contains("aria-label=\"Remove Wyrmheart\"", html);
        Assert.Contains("not at 7", html);
        Assert.DoesNotContain("Silken Hollow", html);
    }

    [Fact]
    public async Task No_Selection_Has_The_List_Button_Alone()
    {
        var html = await RenderAsync(new SelectOption("a", "Stormwatch", false));

        Assert.DoesNotContain("class=\"badge\"", html);
        Assert.Contains("Choose dungeons", html);
    }
}
