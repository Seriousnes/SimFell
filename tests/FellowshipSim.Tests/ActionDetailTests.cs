using FellowshipSim.Core.APL;
using FellowshipSim.Engine;
using FellowshipSim.UI.Apl;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace FellowshipSim.Tests;

public class ActionDetailTests
{
    private static readonly AplVocabulary Vigour = AplVocabulary.For("Vigour");

    private sealed class NoScripts : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => throw new NotSupportedException();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => throw new NotSupportedException();
    }

    private static async Task<string> RenderAsync<T>(EditorAction action) where T : IComponent
    {
        var list = new ActionList(Vigour.DefaultList, [action]);
        IReadOnlyList<ActionList> lists = [list];
        RenderFragment content = builder =>
        {
            builder.OpenComponent<T>(0);
            builder.AddComponentParameter(1, "Vocabulary", Vigour);
            builder.AddComponentParameter(2, "Lists", lists);
            builder.AddComponentParameter(3, "Action", action);
            if (typeof(T) == typeof(ActionDetail)) builder.AddComponentParameter(4, "List", list);
            builder.CloseComponent();
        };
        await using var services = new ServiceCollection().AddSingleton<IJSRuntime>(new NoScripts()).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<CascadingValue<ActionListEditor>>(ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                ["Value"] = new ActionListEditor(new LocalSimEngine()), ["ChildContent"] = content,
            }))).ToHtmlString());
    }

    [Theory]
    [InlineData("luminous_barrier", true)]
    [InlineData("rune_of_renewal", true)]
    [InlineData("soulbrand", true)]
    [InlineData("radiant_blast", false)]
    [InlineData(AplSwitchTarget.ActionName, false)]
    [InlineData(AplVariable.ActionName, false)]
    public async Task The_Hold_Checkbox_Is_On_An_Ability_With_A_Held_Version(string ability, bool shown) =>
        Assert.Equal(shown, (await RenderAsync<ActionDetail>(EditorAction.New() with { Ability = ability })).Contains(">Hold<"));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_Summary_Names_The_Held_Version_Of_A_Hold_Action(bool hold) =>
        Assert.Equal(hold, (await RenderAsync<ActionSummary>(EditorAction.New() with { Ability = "soulbrand", Hold = hold })).Contains("the held version"));

    [Theory]
    [InlineData("luminous_barrier", true)]
    [InlineData("radiant_blast", false)]
    public void A_New_Ability_Keeps_Hold_When_It_Has_A_Held_Version(string ability, bool hold)
    {
        var action = ActionListModel.WithAbility(Vigour, EditorAction.New() with { Ability = "soulbrand", Hold = true }, ability);

        Assert.Equal(ability, action.Ability);
        Assert.Equal(hold, action.Hold);
    }

    [Fact]
    public void Document_Actions_Keep_Hold()
    {
        var action = new AplDocumentAction("soulbrand", "active_enemies >= 2", Hold: true);
        var lists = ActionListModel.ListsOf(Vigour, [action]);

        Assert.True(lists[0].Actions[0].Hold);
        Assert.Equal(action, Assert.Single(ActionListModel.DocumentActions(lists)));
    }
}
