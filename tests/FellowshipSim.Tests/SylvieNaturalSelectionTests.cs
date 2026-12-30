using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Sylvie;
using FellowshipSim.Core.Import;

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
}
