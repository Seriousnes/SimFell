using System.Text;
using FellowshipSim.Core.APL;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Sylvie;
using FellowshipSim.Core.Heroes.Sylvie.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class SylvieNaturalSelectionTests
{
    private const double GearStamina = 500;

    private const double LoggedMaxHealth = 60000;

    private static Sylvie Import(double maxHealth = 0) =>
        (Sylvie)HeroImporter.Import(new CharacterBuild { Hero = "Sylvie", PrimaryStat = 200, Stamina = GearStamina, MaxHealth = maxHealth });

    private static SimulationContext Begin(Sylvie hero)
    {
        var ctx = new SimulationContext(hero) { Deaths = true };
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        return ctx;
    }

    private static double MaxHealthAt(Sylvie hero, double stamina) => hero.Record.BaseMaxHealth(stamina);

    [Fact]
    public void Sylvies_Gear_Stamina_Is_1_25_Times_Itself_By_Effect_2731()
    {
        var hero = Import();
        var ctx = Begin(hero);
        Assert.Contains(hero.Auras.Active(SimTime.Zero), a => a.LogId == 1002731);
        Assert.Equal(MaxHealthAt(hero, 600 * 1.25), ctx.HeroMember.Health.Max, 6);
        Assert.Equal(ctx.HeroMember.Health.Max, ctx.HeroMember.Health.Current, 6);
    }

    [Fact]
    public void It_Is_There_Once_In_Each_Iteration()
    {
        var hero = Import();
        Begin(hero);
        Assert.Equal(MaxHealthAt(hero, 600 * 1.25), Begin(hero).HeroMember.Health.Max, 6);
    }

    [Fact]
    public void A_Logged_Max_Health_Already_Has_It()
    {
        var hero = Import(LoggedMaxHealth);
        Assert.Equal(LoggedMaxHealth, Begin(hero).HeroMember.Health.Max, 6);
        var second = Begin(hero);
        Assert.Equal(LoggedMaxHealth, second.HeroMember.Health.Max, 6);
        Assert.Equal(LoggedMaxHealth, second.HeroMember.Health.Current, 6);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(LoggedMaxHealth)]
    public void Sylvies_Death_Ends_It_Until_She_Is_Revived(double maxHealth)
    {
        var hero = Import(maxHealth);
        var ctx = Begin(hero);
        var alive = ctx.HeroMember.Health.Max;
        ctx.Kill(ctx.HeroMember);
        Assert.Equal(hero.Record.BaseHealth + (alive - hero.Record.BaseHealth) / 1.25, ctx.HeroMember.Health.Max, 6);
        ctx.Revive(ctx.HeroMember, 0.5);
        Assert.Equal(alive, ctx.HeroMember.Health.Max, 6);
    }

    [Fact]
    public void A_Hero_Of_A_Replay_Takes_It_From_The_Log()
    {
        var hero = Import(LoggedMaxHealth);
        hero.FollowsLog = true;
        var ctx = Begin(hero);
        Assert.DoesNotContain(hero.Auras.Active(SimTime.Zero), a => a.LogId == 1002731);
        Assert.Equal(LoggedMaxHealth, ctx.HeroMember.Health.Max, 6);
    }

    private static readonly PartyMemberSpec Tank = new("Tanky", Role.Tank, "Helena", 600, 700);

    private static readonly PartyMemberSpec Archer = new("Leafy", Role.Dps, "Rime", 1000, 300, StaminaGiven: true);

    private static double MaxHealthOf(PartyMember member, double stamina) => member.Record.BaseMaxHealth(stamina);

    private static void Simulate(Sylvie hero, Action<SimulationContext> fightBegun)
    {
        hero.FightBegun += fightBegun;
        new MonteCarloSimulator(() => hero, AplParser.ParseScript("actions=nettlebolt"))
            .RollFight(0, SimTime.FromSeconds(10), FightSeeds.Of(1), options: new FightOptions { Party = [Tank, Archer] });
    }

    private static void At(SimulationContext ctx, double seconds, Action<SimulationContext> action) => ctx.Schedule(SimTime.FromSeconds(seconds), action);

    [Fact]
    public void In_A_Sim_A_Member_Without_A_Stamina_Line_Has_1_25_Times_Its_Stamina_And_One_With_It_Has_The_Lines()
    {
        var checks = 0;
        Simulate(Import(), ctx => At(ctx, 1, c =>
        {
            Assert.Equal(MaxHealthOf(c.Party[1], 750), c.Party[1].Health.Max, 6);
            Assert.Equal(c.Party[1].Health.Max, c.Party[1].Health.Current, 6);
            Assert.Equal(MaxHealthOf(c.Party[2], 1000), c.Party[2].Health.Max, 6);
            Assert.All(c.Party, m => Assert.Single(m.Actor.Auras.Active(c.CurrentTime), a => a.LogId == 1002731));
            checks++;
        }));
        Assert.Equal(1, checks);
    }

    [Fact]
    public void In_A_Sim_A_Members_Death_Ends_It_On_That_Member()
    {
        var checks = 0;
        Simulate(Import(), ctx => At(ctx, 1, c =>
        {
            c.Kill(c.Party[2]);
            Assert.Equal(MaxHealthOf(c.Party[2], 800), c.Party[2].Health.Max, 6);
            Assert.Equal(MaxHealthOf(c.Party[1], 750), c.Party[1].Health.Max, 6);
            c.Revive(c.Party[2], 0.5);
            Assert.Equal(MaxHealthOf(c.Party[2], 1000), c.Party[2].Health.Max, 6);
            checks++;
        }));
        Assert.Equal(1, checks);
    }

    [Fact]
    public void In_A_Sim_Sylvies_Death_Ends_It_For_All_Until_She_Is_Revived()
    {
        var checks = 0;
        Simulate(Import(), ctx => At(ctx, 1, c =>
        {
            c.Kill(c.Party[2]);
            c.Kill(c.HeroMember);
            Assert.Equal(MaxHealthOf(c.Party[1], 600), c.Party[1].Health.Max, 6);
            Assert.Equal(c.Party[1].Health.Max, c.Party[1].Health.Current, 6);
            c.Revive(c.Party[2], 0.5);
            Assert.Equal(MaxHealthOf(c.Party[2], 800), c.Party[2].Health.Max, 6);
            c.Revive(c.HeroMember, 0.5);
            Assert.Equal(MaxHealthOf(c.HeroMember, 750), c.HeroMember.Health.Max, 6);
            Assert.Equal(MaxHealthOf(c.Party[1], 750), c.Party[1].Health.Max, 6);
            Assert.Equal(MaxHealthOf(c.Party[2], 1000), c.Party[2].Health.Max, 6);
            checks++;
        }));
        Assert.Equal(1, checks);
    }

    [Fact]
    public void In_A_Sim_A_Members_Death_Frees_Its_Flutterfly()
    {
        var hero = Import();
        var checks = 0;
        Simulate(hero, ctx => At(ctx, 1, c =>
        {
            hero.FluttercallHeal.Assign(c, c.Party[1]);
            Assert.True(hero.FluttercallHeal.HasFlutterfly(c.Party[1]));
            c.Kill(c.Party[1]);
            Assert.False(hero.FluttercallHeal.HasFlutterfly(c.Party[1]));
            checks++;
        }));
        Assert.Equal(1, checks);
    }

    [Fact]
    public void In_A_Sim_Natural_Protector_Shields_The_Other_Members_In_Safe_Haven()
    {
        var hero = (Sylvie)HeroImporter.Import(new CharacterBuild { Hero = "Sylvie", PrimaryStat = 200, Stamina = GearStamina, Talents = [NaturalProtector.TalentId] });
        var shielded = new List<string>();
        List<string> covered = [];
        hero.OnAbsorbApplied += (absorb, member, _) => { if (absorb.EffectId == 2240) shielded.Add(member.Spec.Name); };
        hero.SafeHaven.Covered += (_, member) => covered.Add(member.Spec.Name);
        Simulate(hero, ctx => At(ctx, 1, c => hero.SafeHaven.Execute(c, c.AllEnemies[0])));
        Assert.InRange(covered.Count, 2, 3);
        Assert.Equal(covered.Order(), shielded.Order());
    }

    [Fact]
    public void Another_Heros_Party_Has_The_Stamina_Of_Its_Lines()
    {
        var ctx = new SimulationContext(HeroImporter.Import(new CharacterBuild { Hero = "Vigour", Stamina = GearStamina }));
        ctx.MakeParty([Tank, Archer]);
        Assert.Equal(MaxHealthOf(ctx.Party[1], 600), ctx.Party[1].Health.Max, 6);
        Assert.Equal(MaxHealthOf(ctx.Party[2], 1000), ctx.Party[2].Health.Max, 6);
    }

    [Theory]
    [InlineData("Sylvie", 1002731, null, 800)]
    [InlineData("Sylvie", 1000001, null, 1000)]
    [InlineData("Vigour", 1000001, "Sylvie", 1000)]
    [InlineData("Vigour", 1000001, null, 800)]
    [InlineData("Sylvie", 1002731, "Vigour", 800)]
    public void An_Imported_Members_Stamina_Has_It_Once_In_A_Sylvie_Sim(string player, int memberAura, string? simulated, double expected)
    {
        var fight = Encoding.UTF8.GetBytes($$"""
            {"fight":{"id":7,"difficultyLevel":1,"gameZone":{"id":1,"name":"z"},"friendlyPlayers":[1,2]},"master_data":{"actors":[{"id":1,"name":"a","type":"Player","subType":"{{player}}"},
            {"id":2,"name":"b","type":"Player","subType":"Rime"}]},"events":[{"timestamp":0,"type":"combatantinfo","sourceID":1,"stamina":700,"auras":[]},
            {"timestamp":0,"type":"combatantinfo","sourceID":2,"stamina":800,"auras":[{"source":1,"ability":{{memberAura}},"stacks":1}]}]}
            """);
        Assert.Equal(expected, Assert.Single(PartyReader.FromFight(fight, 1, simulated)).Stamina);
    }

    [Theory]
    [InlineData("Vigour", 1000001, 1000)]
    [InlineData("Sylvie", 1002731, 800)]
    public void A_Sylvie_Profile_That_Imports_A_Fight_As_Another_Player_Gives_Its_Members_It_Once(string healer, int memberAura, double stamina)
    {
        static string Info(int id, int aura) =>
            $$"""{"timestamp":100000,"type":"combatantinfo","sourceID":{{id}},"stamina":800,"auras":[{"source":2,"ability":{{aura}},"stacks":1}]}""";
        var fight = Encoding.UTF8.GetBytes($$"""
            {"report_code":"abc","report_start_time":1000,"fight":{"id":7,"name":"Cithrel's Fall","startTime":100000,"endTime":400000,"difficultyLevel":50,
            "gameZone":{"id":1,"name":"z"},"friendlyPlayers":[1,2,3,4],"enemyNPCs":[{"id":9,"gameID":169}]},
            "master_data":{"actors":[{"id":1,"name":"a","type":"Player","subType":"Rime"},{"id":2,"name":"b","type":"Player","subType":"{{healer}}"},
            {"id":3,"name":"c","type":"Player","subType":"Helena"},{"id":4,"name":"d","type":"Player","subType":"Mara"}],"abilities":[]},
            "events":[{"timestamp":100000,"type":"dungeonstart","encounterID":1,"name":"z","level":50,"affixes":[],"gameMode":5},
            {{Info(1, memberAura)}},{{Info(2, memberAura)}},{{Info(3, memberAura)}},{{Info(4, memberAura)}},
            {"timestamp":110000,"type":"damage","sourceID":1,"targetID":9,"targetInstance":1,"targetResources":{"x":1,"y":1} } ]}
            """);
        var character = new SimcProfile(new CharacterBuild { Hero = "Sylvie", Name = "s", PrimaryStat = 200, Stamina = GearStamina }, "actions=nettlebolt\n");

        var imported = SimProfile.FromFight(character, new SimSettings(2, 300, Seed: 1), fight, playerId: 1);

        Assert.Equal([stamina, stamina, stamina], imported.Settings.Party!.Select(m => m.Stamina!.Value));
        var party = imported.Settings.FightFor(character).Party;
        var checks = 0;
        var hero = Import();
        hero.FightBegun += ctx => At(ctx, 1, c =>
        {
            Assert.All(c.Party.Skip(1), m => Assert.Equal(MaxHealthOf(m, stamina), m.Health.Max, 6));
            checks++;
        });
        new MonteCarloSimulator(() => hero, AplParser.ParseScript("actions=nettlebolt"))
            .RollFight(0, SimTime.FromSeconds(10), FightSeeds.Of(1), options: new FightOptions { Party = party });
        Assert.Equal(1, checks);
    }
}
