using System.Text.Json;
using FellowshipSim.Core.APL;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Simc;
using FellowshipSim.UI.Build;
using FellowshipSim.UI.Pages;

namespace FellowshipSim.Tests;

public class PositionSettingTests
{
    private const string Character = "tariq=\"t\"\nprimary_stat=200\nstamina=500\n";

    [Theory]
    [InlineData("front", HeroPosition.Front)]
    [InlineData("back", HeroPosition.Back)]
    public void The_Setting_Round_Trips_Through_Its_Text_And_Through_Json(string value, HeroPosition position)
    {
        var profile = SimProfile.Parse($"{Character}position={value}\n");
        Assert.Equal(position, profile.Settings.Position);
        Assert.Equal(position, profile.Settings.Fight.Position);
        Assert.Contains(SimProfile.Position, profile.SettingKeys);

        var text = profile.Format();
        Assert.Contains($"\nposition={value}\n", text.Replace("\r", ""));
        Assert.Equal(text, SimProfile.Parse(text).Format());
        Assert.Empty(SimProfile.Problems(text));
        Assert.Contains(SimProfile.Position, new SimProfile(profile.Profile, profile.Settings).SettingKeys);

        var json = JsonSerializer.Serialize(profile.Settings, SimChunks.Json);
        Assert.Equal(position, JsonSerializer.Deserialize<SimSettings>(json, SimChunks.Json)!.Position);
    }

    [Fact]
    public void A_Profile_Without_The_Line_Has_No_Position_And_Writes_No_Line()
    {
        var profile = SimProfile.Parse(Character + "iterations=10\n");
        Assert.Null(profile.Settings.Position);
        Assert.DoesNotContain(SimProfile.Position, profile.SettingKeys);
        Assert.DoesNotContain("position", profile.Format());
    }

    [Theory]
    [InlineData("behind")]
    [InlineData("Front")]
    [InlineData("0")]
    [InlineData("")]
    public void Another_Value_Is_A_Problem_Of_Its_Line(string value)
    {
        var problem = Assert.Single(SimProfile.Problems($"{Character}position={value}\n"));
        Assert.Equal(4, problem.Line);
        Assert.Equal($"'{value}' is not front or back", problem.Problem);
    }

    [Fact]
    public void The_Editor_Completes_The_Key_And_Its_Two_Values()
    {
        IEnumerable<string> Items(string text) => new SimcLanguage().Complete(null, text, text.Length, always: true)!.Items.Select(i => i.Text);

        Assert.Contains("position", Items(Character + "pos"));
        Assert.Equal(["front", "back"], Items(Character + "position="));
    }

    [Fact]
    public void A_Tank_Attacks_From_The_Front_And_Every_Other_Hero_From_The_Back()
    {
        Assert.All(BuildHeroes.Names, name =>
        {
            var hero = HeroImporter.Import(new CharacterBuild { Hero = name });
            Assert.Equal(hero.Record.Role == Role.Tank ? HeroPosition.Front : HeroPosition.Back, hero.Position);
        });
    }

    [Theory]
    [InlineData("Tariq", null, HeroPosition.Back)]
    [InlineData("Tariq", HeroPosition.Front, HeroPosition.Front)]
    [InlineData("Helena", null, HeroPosition.Front)]
    [InlineData("Helena", HeroPosition.Back, HeroPosition.Back)]
    public void A_Sims_Hero_Has_The_Position_Of_The_Settings_Or_Its_Roles(string name, HeroPosition? given, HeroPosition expected)
    {
        var heroes = new List<Hero>();
        var simulator = new MonteCarloSimulator(() =>
        {
            var hero = HeroImporter.Import(new CharacterBuild { Hero = name });
            lock (heroes) heroes.Add(hero);
            return hero;
        }, AplParser.ParseScript(DefaultActionLists.Read(name, DefaultActionLists.DefaultName)!));
        var fight = new SimSettings(Iterations: 2, DurationSeconds: 5, Position: given).Fight;

        simulator.Run(SimTime.FromSeconds(5), iterations: 2, seeds: FightSeeds.Of(1), degreeOfParallelism: 1, fight: fight);

        Assert.All(heroes, hero => Assert.Equal(expected, hero.Position));
    }

    [Fact]
    public void The_Sim_Page_Keeps_The_Line_Of_A_Loaded_Profile_Until_Another_Profile_Or_Hero()
    {
        var state = new SimPageState();
        Assert.True(state.LoadSim(Character + "position=front\n"));
        Assert.Equal(HeroPosition.Front, SimProfile.Parse(state.SimProfileText(state.Build, "")).Settings.Position);

        state.Editor = new BuildEditor(BuildEditor.NewBuild("Mara"));
        Assert.Null(SimProfile.Parse(state.SimProfileText(state.Build, "")).Settings.Position);

        Assert.True(state.LoadSim(Character + "position=front\n"));
        Assert.True(state.LoadSim(Character));
        Assert.Null(SimProfile.Parse(state.SimProfileText(state.Build, "")).Settings.Position);
    }
}
