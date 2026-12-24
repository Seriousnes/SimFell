using System.Text.Json;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class FightPartyTests(ITestOutputHelper output)
{
    private const string NoCombatantInfoFile = "2FWA9pVC1MjLKTzv_fight3.raw.json";

    [Fact]
    public void Each_Whole_Fight_File_Has_A_Party_Of_Four_Players()
    {
        var files = WholeFightFiles.All();
        if (files.Count == 0) output.WriteLine("No whole-fight files in data/fights.");
        foreach (var path in files)
        {
            var raw = File.ReadAllBytes(path);
            var party = FightParty.Read(raw);

            Assert.True(party.Members.Count == 4, $"{Path.GetFileName(path)} has {party.Members.Count} players.");
            Assert.Equal(Path.GetFileName(path) == NoCombatantInfoFile ? 1 : 0, party.Members.Count(m => !m.HasCombatantInfo));
            Assert.Equal(party.Members.Select(m => m.ActorId).Order(), party.Members.Select(m => m.ActorId));
            var head = RawFightHead.Read(raw);
            var friendly = head["fight"]["friendlyPlayers"].Items.Select(p => (int)RawFightValue.Num(p)).ToHashSet();
            var actors = head["master_data"]["actors"].Items.ToDictionary(a => (int)RawFightValue.Num(a["id"]));
            foreach (var member in party.Members)
            {
                Assert.Contains(member.ActorId, friendly);
                Assert.Equal(RawFightValue.Str(actors[member.ActorId]["name"]), member.Name);
                Assert.Equal(RawFightValue.Str(actors[member.ActorId]["subType"]), member.Hero);
                Assert.NotEqual("Unknown", member.Hero);
                Assert.True(member.MaxHealth > 0, $"{Path.GetFileName(path)}: {member.Name} has no health.");
                if (member.HasCombatantInfo) Assert.True(member.Stamina > 0 && member.Armor > 0, $"{Path.GetFileName(path)}: {member.Name} has no Stamina or Armor.");
            }
        }
    }

    [Fact]
    public void A_Player_With_No_Combatantinfo_Is_A_Member_With_The_Health_Of_Its_Hits()
    {
        var path = Path.Combine(TestPaths.RepositoryRoot, "data", "fights", NoCombatantInfoFile);
        if (!File.Exists(path))
        {
            output.WriteLine($"No {path}.");
            return;
        }
        var raw = File.ReadAllBytes(path);
        var party = FightParty.Read(raw);

        Assert.Equal([1, 2, 4, 5], party.Members.Select(m => m.ActorId));
        var mara = party.Members[0];
        Assert.Equal("Faeyurae", mara.Name);
        Assert.Equal("Mara", mara.Hero);
        Assert.False(mara.HasCombatantInfo);
        Assert.Equal(0.0, mara.Armor);
        Assert.Equal(0.0, mara.Stamina);
        output.WriteLine($"Faeyurae's health {mara.MaxHealth}");
        Assert.True(mara.MaxHealth > GameHeroData.ByName("Mara")!.BaseHealth);

        var meiko = party.Members.Single(m => m.Hero == "Meiko").ActorId;
        var line = PartyReader.FromFight(raw, meiko).Single(l => l.Name == "Faeyurae");
        Assert.Null(line.Armor);
        Assert.Equal(PartyReader.StaminaOf(mara, GameHeroData.ByName("Mara")!), line.Stamina);
    }

    [Fact]
    public void A_Player_Of_The_Hero_Unknown_Without_Combatantinfo_Is_No_Member()
    {
        var path = Path.Combine(TestPaths.RepositoryRoot, "data", "fights", "b649dhNptyW132Tm_fight5.raw.json");
        if (!File.Exists(path))
        {
            output.WriteLine($"No {path}.");
            return;
        }
        var party = FightParty.Read(File.ReadAllBytes(path));

        Assert.Equal(["Ardeos", "Mara", "Xavian", "Sylvie"], party.Members.OrderByDescending(m => m.ActorId).Select(m => m.Hero));
        Assert.DoesNotContain(party.Members, m => m.ActorId == 1);
    }
}
