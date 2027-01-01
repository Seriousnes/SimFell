using FellowshipSim.Core.Engine;

namespace FellowshipSim.Tests;

public class AeonaStaggerClockTests
{
    private static List<StaggerTick> Ticks(AeonaTalentFight fight, int member)
    {
        var ticks = new List<StaggerTick>();
        fight.Hero.DeferredFate.Ticked += (ctx, ticked, amount) =>
        {
            if (ticked == fight.Ctx.Party[member]) ticks.Add(new StaggerTick(Math.Round(ctx.CurrentTime.TotalSeconds, 3), Math.Round(amount, 4)));
        };
        return ticks;
    }

    private readonly record struct StaggerTick(double Time, double Amount);

    [Fact]
    public void The_First_Add_Starts_A_Full_Period_Of_3_Seconds_For_Its_Own_Player()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();
        var first = Ticks(fight, 1);
        var second = Ticks(fight, 2);
        fight.RunTo(1.0);
        fight.Stagger(fight.Ctx.Party[1], 300);
        fight.RunTo(2.0);
        fight.Stagger(fight.Ctx.Party[2], 300);
        fight.RunTo(30);

        Assert.Equal([new(4, 60), new(7, 60), new(10, 60), new(13, 60), new(16, 60)], first);
        Assert.Equal([new(5, 60), new(8, 60), new(11, 60), new(14, 60), new(17, 60)], second);
    }

    [Fact]
    public void An_Add_Half_A_Period_Before_A_Tick_Is_A_Ninth_In_The_First_Bucket_And_Two_Ninths_In_The_Other_4()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();
        var ticks = Ticks(fight, 1);
        fight.Stagger(fight.Ctx.Party[1], 300);
        fight.RunTo(1.5);
        fight.Stagger(fight.Ctx.Party[1], 900);
        fight.RunTo(30);

        Assert.Equal([new(3, 160), new(6, 260), new(9, 260), new(12, 260), new(15, 260)], ticks);
    }

    [Fact]
    public void The_Clock_Pauses_At_An_Empty_Pool_And_Resumes_With_Its_Remainder()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();
        var ticks = Ticks(fight, 1);
        var member = fight.Ctx.Party[1];
        fight.Stagger(member, 300);
        fight.RunTo(1.0);
        Assert.Equal(300, fight.Hero.DeferredFate.Cleanse(member, 1000), 6);
        fight.RunTo(5.0);
        fight.Stagger(member, 700);
        fight.RunTo(30);

        Assert.Equal([new(7, 100), new(10, 150), new(13, 150), new(16, 150), new(19, 150)], ticks);
    }

    [Fact]
    public void A_Death_Empties_The_Pool_And_The_Clock_Resumes_With_Its_Remainder_After_The_Revive()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();
        var ticks = Ticks(fight, 1);
        var member = fight.Ctx.Party[1];
        fight.Stagger(member, 300);
        fight.RunTo(1.0);
        fight.Ctx.Kill(member);
        Assert.Equal(0, fight.Hero.DeferredFate.StaggerOf(member));
        fight.RunTo(4.0);
        fight.Ctx.Revive(member, 1.0);
        fight.RunTo(5.0);
        fight.Stagger(member, 700);
        fight.RunTo(30);

        Assert.Equal([new(7, 100), new(10, 150), new(13, 150), new(16, 150), new(19, 150)], ticks);
    }

    [Fact]
    public void An_Add_After_A_Pause_At_A_Countdown_Of_0_Starts_A_Full_Period()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();
        var ticks = Ticks(fight, 1);
        var member = fight.Ctx.Party[1];
        fight.Ctx.Schedule(SimTime.FromSeconds(3.0), _ => fight.Hero.DeferredFate.Cleanse(member, 1000), "Test");
        fight.Stagger(member, 300);
        fight.RunTo(4.0);
        Assert.Empty(ticks);
        fight.Stagger(member, 300);
        fight.RunTo(30);

        Assert.Equal([new(7, 60), new(10, 60), new(13, 60), new(16, 60), new(19, 60)], ticks);
    }

    [Fact]
    public void A_Cleanse_Scales_Every_Bucket_By_The_Share_Left()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();
        var ticks = Ticks(fight, 1);
        var member = fight.Ctx.Party[1];
        fight.Stagger(member, 300);
        fight.RunTo(1.5);
        fight.Stagger(member, 900);
        Assert.Equal(300, fight.Hero.DeferredFate.Cleanse(member, 300), 6);
        fight.RunTo(30);

        Assert.Equal([new(3, 120), new(6, 195), new(9, 195), new(12, 195), new(15, 195)], ticks);
    }
}
