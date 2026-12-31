using System.Globalization;
using System.Net;
using System.Text.Json;
using FellowshipSim.Cli;
using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Jobs;
using FellowshipSim.Engine.Ranking;
using FellowshipSim.Logs;
using FellowshipSim.Reports;
using FellowshipSim.UI.Jobs;
using FellowshipSim.UI.Pages;
using FellowshipSim.UI.Services;
using FellowshipSim.UI.Shell;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace FellowshipSim.Tests;

public class RankingPagesTests
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private static BuildChange Changed(CharacterBuild build, int pieces) =>
        new(Gear: [.. build.Gear.Select((p, i) => i < pieces ? p with { Tempers = p.Tempers - 1 } : p)]);

    private static RankRow Row(int? id, double mean, RankPrecision precision = RankPrecision.High) => new(id, mean, 1, 1000, (int)precision, Precision: precision);

    private static SavedRanking Bag(CharacterBuild build, params RankRow[] rows)
    {
        int[] pieces = [2, 1, 1, 1];
        var stages = RankPrecisions.All.Select(p => new RankStageReport(rows.Length, 2, false, 5000, RankPrecisions.PercentOf(RankMeasure.Dps, p), p)).ToList();
        return SavedRanking.Of(RankingKind.BestInBag, new RankFocus(RankMeasure.Dps), new RankResult(Row(null, 1000), rows, stages, []),
            [.. rows.Select((r, i) => new SavedRankingRow(r.CandidateId!.Value, $"row {r.CandidateId}", "", Changed(build, pieces[i]), []))], new SimSettings(10, 60, 2), [],
            bag: new BagCounts(24, 8, rows.Length, null)) with { Details = new RunDetails(65, "1.2.3") };
    }

    private static SavedRanking BetterBag(CharacterBuild build) => Bag(build, Row(1, 1100), Row(2, 1099.5), Row(3, 1050, RankPrecision.Medium), Row(4, 990, RankPrecision.Low));

    private static SavedRanking Sides(CharacterBuild build, RankFocus focus, MeasuredMean dps, MeasuredMean survival) =>
        SavedRanking.Of(RankingKind.Droptimizer, focus,
            new RankResult(new RankRow(null, 100, 0.1, 1000, 1, Dps: new(1000, 1, null), Survival: new(2000, 2, null)),
                [new RankRow(1, 102.5, 0.1, 1000, 1, Dps: dps, Survival: survival)], [], []),
            [new SavedRankingRow(1, "row 1", "", Changed(build, 1), ["Wyrmheart"])], new SimSettings(10, 60), []);

    private static async Task<string> RenderAsync<TComponent>(SimJobQueue? queue = null, params KeyValuePair<string, object?>[] parameters) where TComponent : IComponent
    {
        var state = new SimPageState();
        await using var services = new ServiceCollection().AddSingleton(state).AddSingleton<IAppViews, NoViews>()
            .AddSingleton(new VisitorJobs(queue ?? new SimJobQueue(), new Visitor("visitor", false))).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        return WebUtility.HtmlDecode(await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<TComponent>(ParameterView.FromDictionary(parameters.ToDictionary()))).ToHtmlString()));
    }

    private static void InOrder(string html, params string[] texts)
    {
        var places = texts.Select(t => html.IndexOf(t, StringComparison.Ordinal)).ToList();
        Assert.All(places, p => Assert.True(p >= 0));
        Assert.Equal(places.Order(), places);
    }

    [Theory]
    [InlineData(RankingKind.Droptimizer, "Droptimizer")]
    [InlineData(RankingKind.BestInBag, "Best in bag")]
    [InlineData(RankingKind.Customizations, "Customization optimizer")]
    [InlineData(null, "Sim")]
    public async Task A_Jobs_Page_Has_The_Rankings_Name_Before_It_Is_Done(RankingKind? kind, string title)
    {
        var queue = new SimJobQueue();
        var release = new TaskCompletionSource();
        var job = queue.Enqueue("visitor", SimJobKind.Sim, "a run", async _ =>
        {
            await release.Task;
            return "";
        }, rankingKind: kind);
        var html = await RenderAsync<JobView>(queue, With("Job", job));
        release.SetResult();
        Assert.Contains($">{title}</span>", html);
    }

    private static KeyValuePair<string, object?> With(string name, object? value) => new(name, value);

    private sealed class NoViews : IAppViews
    {
        public void ShowPage(AppPage page) { }

        public void ShowDebugger() { }

        public void ShowDebuggerOpener() { }

        public void ShowJob(SimJob job) { }

        public void ShowSavedSim(SavedSim sim) { }

        public void ShowReview(string htmlFile, string title) { }
    }

    [Fact]
    public void The_Best_Gear_Is_The_Tie_With_The_Fewest_Changed_Pieces_Unless_The_Player_Wants_Row_1()
    {
        var build = RankingFixture.Profile("Rime").Build;
        var fewest = new RankingView(BetterBag(build), build, Culture);
        Assert.Equal(2, fewest.Best!.Place);
        Assert.Equal("This gear ties with row 1 and has 1 changed piece. Row 1 has 2 changed pieces.", fewest.PreferredText);
        Assert.Equal([2, 1], fewest.Groups(RankingGrouping.Dungeon)[0].Lines.Select(l => l.Place));
        Assert.StartsWith("Sidegrades:", fewest.Groups(RankingGrouping.Dungeon)[0].Explanation);

        var first = new RankingView(BetterBag(build), build, Culture, preferFewestChanges: false);
        Assert.Equal(1, first.Best!.Place);
        Assert.Null(first.PreferredText);
        Assert.Equal([1, 2], first.Groups(RankingGrouping.Dungeon)[0].Lines.Select(l => l.Place));
    }

    [Fact]
    public void The_Current_Build_Is_Between_The_Last_Gain_And_The_First_Loss()
    {
        var build = RankingFixture.Profile("Rime").Build;
        var groups = new RankingView(BetterBag(build), build, Culture).Groups(RankingGrouping.Dungeon);
        Assert.Equal([null, 1], groups.Select(g => g.CurrentBuildAt));

        var worn = new RankingView(Bag(build, Row(1, 1000.5), Row(2, 990)), build, Culture);
        Assert.Null(worn.Best);
        Assert.Equal([0, null], worn.Groups(RankingGrouping.Dungeon).Select(g => g.CurrentBuildAt));
        Assert.Null(worn.FromBest(worn.Base));

        var best = new RankingView(Bag(build, Row(1, 990), Row(2, 980)), build, Culture).Groups(RankingGrouping.Dungeon);
        Assert.Equal(["The best: the gear worn", "Other combinations"], best.Select(g => g.Title));
        Assert.Equal([0, null], best.Select(g => g.CurrentBuildAt));
        Assert.Empty(best[0].Lines);
        Assert.Equal([1, 2], best[1].Lines.Select(l => l.Place));
    }

    [Fact]
    public void A_Bag_Row_Has_Its_Difference_From_Row_1_And_Its_Last_Stage()
    {
        var build = RankingFixture.Profile("Rime").Build;
        var view = new RankingView(BetterBag(build), build, Culture);
        Assert.Null(view.FromBest(view.Lines[0].Result));
        Assert.Equal("−5.00%", view.GainText(view.FromBest(view.Lines[2].Result)!.Value));
        Assert.Equal("−10.00%", view.GainText(view.FromBest(view.Base)!.Value));
        Assert.Equal(["High precision", "High precision", "Medium precision", "Low precision"], view.Lines.Select(l => view.StageOf(l.Result)!.Value.Name));
        Assert.Equal("Stage 2, Medium precision: a margin within ±0.2%", view.StageOf(view.Lines[2].Result)!.Value.Tip);
    }

    [Fact]
    public void The_Details_Have_The_Fight_The_Margin_The_Counts_The_Time_And_The_Engine_Version()
    {
        var build = RankingFixture.Profile("Rime").Build;
        var details = new RankingView(BetterBag(build), build, Culture).Details.ToDictionary(d => d.Label, d => d.Value);
        Assert.Equal("60 s", details["Fight length"]);
        Assert.Equal("2 training dummies", details["Targets"]);
        Assert.Equal("± 0.14%", details["Margin of the best row"]);
        Assert.Equal("4", details["Candidates"]);
        Assert.Equal("15,000", details["Fights of the stages"]);
        Assert.Equal("1 min 5 s", details["Time taken"]);
        Assert.Equal("1.2.3", details["Engine version"]);
        var old = new RankingView(BetterBag(build) with { Details = null }, build, Culture).Details;
        Assert.DoesNotContain(old, d => d.Label is "Time taken" or "Engine version");
    }

    [Theory]
    [InlineData(0.4, "0.4 s")]
    [InlineData(59.97, "1 min")]
    [InlineData(3_725, "1 h 2 min")]
    [InlineData(93_600, "26 h 0 min")]
    public void A_Time_Taken_Has_Two_Units_At_Most(double seconds, string text)
    {
        var build = RankingFixture.Profile("Rime").Build;
        Assert.Equal(text, new RankingView(BetterBag(build), build, Culture).TimeText(seconds));
    }

    [Theory]
    [InlineData(10, "color: color-mix(in oklch, var(--better), var(--best) 100%)")]
    [InlineData(2.5, "color: color-mix(in oklch, var(--better), var(--best) 25%)")]
    [InlineData(0.5, null)]
    [InlineData(-1, "color: color-mix(in oklch, var(--worse), var(--worst) 25%)")]
    [InlineData(-4, "color: color-mix(in oklch, var(--worse), var(--worst) 100%)")]
    public void A_Gain_Goes_From_Green_To_Blue_And_A_Loss_From_Yellow_To_Red(double percent, string? style)
    {
        RankGain Of(double gain) => new(RankMeasure.Ehrps, gain, 0.5);
        Assert.Equal(style, GainScale.Of([Of(10), Of(2.5), Of(0.5), Of(-1), Of(-4)]).StyleOf(Of(percent)));
    }

    [Fact]
    public async Task A_Tanks_Fall_Of_Ehrps_Has_A_Minus_Sign_And_The_Color_Of_A_Better_Result()
    {
        const string best = "style=\"color: color-mix\\(in oklch, var\\(--better\\), var\\(--best\\) 100%\\)\"[^>]*>−15.00%<";
        var profile = RankingFixture.Profile("Helena");
        var ranking = Sides(profile.Build, new(RankMeasure.Balance, RankMeasure.Ehrps), new(1200, 1, 5), new(1700, 2, 5));
        var html = WebUtility.HtmlDecode(await RenderAsync<RankingResult>(null, With("Ranking", ranking), With("Profile", profile.Format()), With("Hero", "Helena")));
        Assert.Matches(best, html);
        Assert.Contains("EHRPS change", html);
        var report = WebUtility.HtmlDecode(RankingReportWriter.Render(new RankedBuild(profile, ranking), GamePatch.Current, DateTime.UnixEpoch));
        Assert.Matches(best, report);
        Assert.Contains("--best:", report);
        Assert.Contains("EHRPS change", RankingSummary.Format(new RankedBuild(profile, ranking)));
    }

    [Fact]
    public void A_Better_Row_Names_A_Loss_Of_Its_Other_Measure()
    {
        var healer = new RankingView(Sides(RankingFixture.Profile("Sylvie").Build, new(RankMeasure.Balance, RankMeasure.Hps), new(1200, 1, 5), new(1700, 2, 5)), RankingFixture.Profile("Sylvie").Build, Culture);
        Assert.Equal("−15.00% HPS", healer.LossText(healer.Lines[0].Result));
        var tank = new RankingView(Sides(RankingFixture.Profile("Helena").Build, new(RankMeasure.Balance, RankMeasure.Ehrps), new(1200, 1, 5), new(2300, 2, 5)), RankingFixture.Profile("Helena").Build, Culture);
        Assert.Equal("+15.00% EHRPS", tank.LossText(tank.Lines[0].Result));
        var within = new RankingView(Sides(RankingFixture.Profile("Sylvie").Build, new(RankMeasure.Balance, RankMeasure.Hps), new(1200, 1, 5), new(1999, 2, 5)), RankingFixture.Profile("Sylvie").Build, Culture);
        Assert.Null(within.LossText(within.Lines[0].Result));
    }

    [Fact]
    public void The_Parts_Of_A_Run_Have_Each_Stage_And_Its_State()
    {
        IReadOnlyList<RankingStep> steps = [RankingStep.ModifierValues, RankingStep.Candidates, RankingStep.WholeGain, RankingStep.FullResults];
        string[] StatesOf(RankingProgress progress) => [.. progress.Parts.Select(p => $"{p.Name}: {p.State}")];
        Assert.Equal(["Modifier values: Complete", "Low precision: Complete", "Medium precision: Current", "High precision: Waiting", "Whole gain: Waiting", "Full results: Waiting"],
            StatesOf(new RankingProgress(RankingStep.Candidates, RankPrecisions.All, 0.5, RankPrecision.Medium, Steps: steps)));
        Assert.Equal(["Modifier values: Current", "Low precision: Waiting", "Medium precision: Waiting", "High precision: Waiting", "Whole gain: Waiting", "Full results: Waiting"],
            StatesOf(new RankingProgress(RankingStep.ModifierValues, RankPrecisions.All, 0, Steps: steps)));
        Assert.Equal(["Modifier values: Complete", "Low precision: Complete", "Medium precision: Complete", "High precision: Complete", "Whole gain: Complete", "Full results: Current"],
            StatesOf(new RankingProgress(RankingStep.FullResults, RankPrecisions.All, 0.9, Steps: steps)));
    }

    [Fact]
    public async Task The_Progress_Marks_The_Current_Step_And_Has_The_Share_And_The_Counts()
    {
        var queue = new SimJobQueue();
        var reported = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var job = queue.Enqueue("visitor", SimJobKind.Sim, "ranking", async context =>
        {
            context.Report(new RankingProgress(RankingStep.Candidates, RankPrecisions.All, 0.5, RankPrecision.Medium, 0.73, CandidatesDone: 30, Candidates: 1042,
                Steps: [RankingStep.Candidates, RankingStep.FullResults]));
            reported.SetResult();
            await release.Task;
            return "";
        });
        await reported.Task;
        var html = await RenderAsync<JobProgress>(queue, With("Job", job), With("Steps", true));
        var line = await RenderAsync<JobProgress>(queue, With("Job", job));
        release.SetResult();
        Assert.Single(html.Split("aria-current=\"step\"").Skip(1));
        Assert.Contains("30 of 1,042 candidates", html);
        Assert.Contains("aria-valuenow=\"73\"", html);
        Assert.Contains("aria-valuetext=\"Stage 2, Medium precision: 30 of 1,042 candidates, 73%\"", html);
        Assert.DoesNotContain("<ol", line);
    }

    [Fact]
    public async Task The_Result_Of_A_Bag_Marks_The_Changed_Pieces_The_Ties_And_The_Current_Build()
    {
        var profile = RankingFixture.Profile("Rime");
        var html = await RenderAsync<RankingResult>(null, With("Ranking", BetterBag(profile.Build)), With("Profile", profile.Format()), With("Hero", "Rime"));
        Assert.Single(html.Split("</svg>Changed</span>").Skip(1));
        Assert.Contains("class=\"tied\"", html);
        Assert.Contains("Go to current build", html);
        Assert.Contains("checked", html);
        Assert.Contains("From best", html);
        Assert.Single(html.Split("class=\"base\"").Skip(1));
        Assert.True(html.IndexOf("row 3", StringComparison.Ordinal) < html.IndexOf("class=\"base\"", StringComparison.Ordinal));
        Assert.DoesNotContain(" title=\"", html);

        var worn = await RenderAsync<RankingResult>(null, With("Ranking", Bag(profile.Build, Row(1, 990))), With("Profile", profile.Format()), With("Hero", "Rime"));
        Assert.Contains("The gear worn is the best of the bag.", worn);
        Assert.DoesNotContain(RankingView.FewestChangesText, worn);
        InOrder(worn, "The best: the gear worn", "class=\"base\"", "Other combinations", ">1</td>");
        InOrder(WebUtility.HtmlDecode(RankingReportWriter.Render(new RankedBuild(profile, Bag(profile.Build, Row(1, 990))), GamePatch.Current, DateTime.UnixEpoch)),
            "The best: the gear worn", "<tr class=\"base\">", "Other combinations", "data-candidate=\"1\"");
    }

    [Fact]
    public async Task A_Balance_Result_Has_Both_Gains_And_The_Loss_Beside_The_Score()
    {
        var profile = RankingFixture.Profile("Sylvie");
        var html = await RenderAsync<RankingResult>(null, With("Ranking", Sides(RankingFixture.Profile("Sylvie").Build, new(RankMeasure.Balance, RankMeasure.Hps), new(1200, 1, 5), new(1700, 2, 5))),
            With("Profile", profile.Format()), With("Hero", "Sylvie"));
        Assert.Contains("Focus: Balance.", html);
        Assert.Contains($"+{2.5:0.00}%", html);
        Assert.Contains($"+{20.0:0.00}%", html);
        Assert.Contains($"−{15.0:0.00}%", html);
        Assert.Contains($"−{15.0:0.00}% HPS", html);
    }

    [Fact]
    public void The_Html_Page_Has_The_Best_Gear_The_Loss_The_Details_And_The_Current_Builds_Place()
    {
        var profile = RankingFixture.Profile("Rime");
        var html = WebUtility.HtmlDecode(RankingReportWriter.Render(new RankedBuild(profile, BetterBag(profile.Build)), GamePatch.Current, DateTime.UnixEpoch));
        Assert.Contains("From best", html);
        Assert.Contains("1 min 5 s", html);
        Assert.True(html.IndexOf("row 3", StringComparison.Ordinal) < html.IndexOf("<tr class=\"base\">", StringComparison.Ordinal));
        var healer = RankingFixture.Profile("Sylvie");
        var sides = WebUtility.HtmlDecode(RankingReportWriter.Render(new RankedBuild(healer, Sides(RankingFixture.Profile("Sylvie").Build, new(RankMeasure.Balance, RankMeasure.Hps), new(1200, 1, 5), new(1700, 2, 5))), GamePatch.Current, DateTime.UnixEpoch));
        Assert.Contains("Focus: Balance.", sides);
        Assert.Contains("−15.00% HPS", sides);
    }

    [Theory]
    [InlineData(300_001, null, true, true)]
    [InlineData(18_001, null, false, true)]
    [InlineData(18_000, null, false, false)]
    [InlineData(10_000_001, "The run cannot start", false, false)]
    public async Task A_Total_Has_Its_Warning_And_Note_As_Text(long combinations, string? problem, bool warning, bool note)
    {
        var html = await RenderAsync<RankingTotalText>(null, With("Total", new RankingTotal(RankingKind.BestInBag, combinations, 18_000)), With("Problem", problem));
        Assert.Contains($"{combinations.ToString("N0", CultureInfo.CurrentCulture)} combinations", html);
        Assert.Equal(warning, html.Contains("for a faster result", StringComparison.Ordinal));
        Assert.Equal(note, html.Contains("a sample of them is simmed", StringComparison.Ordinal));
        Assert.Equal(problem != null, html.Contains("The run cannot start", StringComparison.Ordinal));
        if (warning || note || problem != null) Assert.Contains("<svg", html);
    }

    [Fact]
    public async Task A_Tanks_Focus_Is_A_Choice_And_Falls_Back_To_Balance_When_It_Stops_Being_Valid()
    {
        var state = new SimPageState();
        state.UseBuild(RankingFixture.Profile("Helena").Build);
        state.IncomingDamage = true;
        Assert.Equal(new RankFocus(RankMeasure.Balance, RankMeasure.Ehrps), state.RankFocus);
        state.PickedFocus = RankMeasure.Ehrps;
        Assert.Equal(new RankFocus(RankMeasure.Ehrps, RankMeasure.Ehrps), state.RankFocus);
        var choice = await RenderAsync<FocusChoice>(null, With("State", state));
        Assert.Equal(3, choice.Split("type=\"radio\"").Length - 1);
        Assert.Contains("Self-sustain", choice);

        state.UseBuild(RankingFixture.Profile("Sylvie").Build);
        Assert.Equal(new RankFocus(RankMeasure.Balance, RankMeasure.Hps), state.RankFocus);
        state.PickedFocus = RankMeasure.Hps;
        state.IncomingDamage = false;
        Assert.Equal(new RankFocus(RankMeasure.Dps), state.RankFocus);
        Assert.DoesNotContain("type=\"radio\"", await RenderAsync<FocusChoice>(null, With("State", state)));
    }

    [Fact]
    public void A_Ranking_Without_Details_Opens()
    {
        var ranking = BetterBag(RankingFixture.Profile("Rime").Build);
        var node = JsonSerializer.SerializeToNode(ranking, JsonSerializerOptions.Web)!.AsObject();
        Assert.Equal(new RunDetails(65, "1.2.3"), node.Deserialize<SavedRanking>(JsonSerializerOptions.Web)!.Details);
        node.Remove("details");
        Assert.Null(node.Deserialize<SavedRanking>(JsonSerializerOptions.Web)!.Details);
    }

    [Theory]
    [InlineData("2.4.0", "1.0.0+0123456789abcdef", "2.4.0")]
    [InlineData(null, "1.0.0+0123456789abcdef", "development 01234567")]
    [InlineData(null, "1.0.0", "development")]
    public void The_Engine_Version_Is_The_Release_Or_The_Commit(string? released, string informational, string text) =>
        Assert.Equal(text, EngineVersion.TextOf(released, informational));
}
