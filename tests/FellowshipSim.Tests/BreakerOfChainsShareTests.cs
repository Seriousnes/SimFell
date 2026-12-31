using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Simc;
using FellowshipSim.Tests.Functional;
using FellowshipSim.UI.Pages;

namespace FellowshipSim.Tests;

public class BreakerOfChainsShareTests
{
    private const string Rime = "rime=\"x\"\nprimary_stat=200\nstamina=500\n";

    private const string Totems = "dungeon=Test\ndifficulty=10\ntime_limit=600\npull.1=/duration=20\npull.1+=/count=1,name=\"Slavebind Totem\",hit_points=100,dies=5\n"
        + "pull.2=/duration=20,downtime=20\npull.2+=/count=1,name=\"Slavebind Totem\",hit_points=100,dies=5\n";

    private static MonteCarloResult Sim(string line, int fights = 400)
    {
        var profile = SimProfile.Parse($"{Rime}seed=1\n{line}\n{Totems}\nactions=/frost_bolt\n");
        return new MonteCarloSimulator(profile.Profile.Build, Core.APL.AplParser.ParseScript(profile.Profile.ActionList))
            .Run(SimTime.FromSeconds(600), fights, keepFightDamage: true, degreeOfParallelism: 2, seeds: FightSeeds.Of(1), fight: profile.Settings.FightFor(profile.Profile));
    }

    private static double Gains(MonteCarloResult result) => result.Buffs.SingleOrDefault(buff => buff.Name == BreakerOfChains.Buff.Name)?.Applications ?? 0;

    [Fact]
    public void The_Setting_Round_Trips_And_Is_Written_When_It_Differs_From_1()
    {
        var sim = SimProfile.Parse(Rime + "breaker_of_chains_share=0.6\n");
        Assert.Equal(0.6, sim.Settings.BreakerOfChainsShare);
        Assert.Equal(0.6, sim.Settings.Fight.BreakerOfChainsShare);
        Assert.Contains("breaker_of_chains_share=0.6", sim.Format());
        Assert.Equal(sim.Settings, SimProfile.Parse(sim.Format()).Settings);
        Assert.Contains(SimProfile.BreakerOfChainsShare, new SimProfile(sim.Profile, sim.Settings).SettingKeys);

        var plain = SimProfile.Parse(Rime);
        Assert.Equal(1.0, plain.Settings.BreakerOfChainsShare);
        Assert.DoesNotContain("breaker_of_chains_share", plain.Format());
    }

    [Theory]
    [InlineData("-0.1")]
    [InlineData("1.1")]
    [InlineData("most")]
    public void A_Number_Outside_0_To_1_Is_A_Problem_Of_Its_Line(string value)
    {
        var problem = Assert.Single(SimProfile.Problems($"{Rime}breaker_of_chains_share={value}\n"));
        Assert.Equal(4, problem.Line);
    }

    [Fact]
    public void The_Sim_Page_Keeps_The_Setting_In_Its_Profile()
    {
        var state = new SimPageState();
        Assert.True(state.LoadSim(SimProfile.Parse(Rime + "breaker_of_chains_share=0\n").Format()));
        Assert.Equal(0.0, SimProfile.Parse(state.SimProfileText(state.Build, "")).Settings.BreakerOfChainsShare);
        state.LoadSim(SimProfile.Parse(Rime).Format());
        Assert.Equal(1.0, SimProfile.Parse(state.SimProfileText(state.Build, "")).Settings.BreakerOfChainsShare);
    }

    [Fact]
    public void The_Key_Completes_In_A_Profile()
    {
        const string text = Rime + "breaker_o";
        Assert.Contains(new SimcLanguage().Complete(null, text, text.Length, always: true)!.Items, item => item.Text == "breaker_of_chains_share");
    }

    [Theory]
    [InlineData(1.0, true)]
    [InlineData(0.0, false)]
    public void A_Share_Of_1_Or_0_Makes_No_Roll(double share, bool gains)
    {
        var fight = StepFights.Of("Rime");
        var procs = fight.ForceProcs(_ => null);
        fight.Context.BreakerOfChainsShare = share;
        var totem = fight.Context.AddEnemy(900, 1, "Slavebind Totem", 1e6);
        procs.Rolls.Clear();
        fight.Context.RemoveEnemy(totem, defeated: true);
        Assert.Equal(gains, fight.Has(BreakerOfChains.Buff));
        Assert.Empty(procs.Rolls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Share_Below_1_Is_The_Chance_Of_One_Roll_At_Each_Totem_Death(bool inRange)
    {
        var fight = StepFights.Of("Rime");
        var procs = fight.ForceProcs(key => key == BreakerOfChains.InRangeKey ? inRange : null);
        fight.Context.BreakerOfChainsShare = 0.4;
        var other = fight.AddEnemy();
        var totem = fight.Context.AddEnemy(900, 1, "Slavebind Totem", 1e6);
        fight.Context.RemoveEnemy(other, defeated: true);
        Assert.Empty(procs.ChancesOf(BreakerOfChains.InRangeKey));
        fight.Context.RemoveEnemy(totem, defeated: true);
        Assert.Equal([0.4], procs.ChancesOf(BreakerOfChains.InRangeKey));
        Assert.Equal(inRange, fight.Has(BreakerOfChains.Buff));
    }

    [Fact]
    public void The_Buff_Table_Has_The_Share_Of_The_Two_Totem_Deaths()
    {
        Assert.Equal(2.0, Gains(Sim("")));
        Assert.InRange(Gains(Sim("breaker_of_chains_share=0.5")), 0.9, 1.1);
        Assert.Equal(0.0, Gains(Sim("breaker_of_chains_share=0")));
    }

    [Fact]
    public void A_Share_Of_1_Gives_The_Result_Without_The_Line()
    {
        var plain = Sim("", fights: 20);
        Assert.Equal(20, plain.IterationDamage.Count);
        Assert.Equal(plain.IterationDamage, Sim("breaker_of_chains_share=1", fights: 20).IterationDamage);
    }
}
