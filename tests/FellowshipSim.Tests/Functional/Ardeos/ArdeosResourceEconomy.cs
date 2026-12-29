using FellowshipSim.Core.Heroes.Ardeos;
using FellowshipSim.Core.Heroes.Ardeos.Abilities;
using FellowshipSim.Core.Heroes.Ardeos.Talents;

namespace FellowshipSim.Tests.Functional;

public class ArdeosResourceEconomy
{
    private const double ExactCinderTolerance = 0.01;

    private const double CinderTolerance = 0.25;

    [Theory]
    [InlineData(0.25)]
    public void A_Full_Searing_Blaze_Generates_1_Cinder_Over_Haste_For_Each_Of_19_Ticks(double haste)
    {
        var fight = StepFights.Ardeos(haste: haste);
        fight.Set(Ardeos.Cinders, 0);

        fight.Cast<SearingBlaze>();
        fight.Wait(40);

        Assert.Equal(19 * 1.0 / (1 + haste), fight.Amount(Ardeos.Cinders), ExactCinderTolerance);
    }

    [Theory]
    [InlineData(0.25)]
    public void A_Full_Engulfing_Flames_Generates_5_Cinders_Over_Haste_For_Each_Of_8_Ticks(double haste)
    {
        var fight = StepFights.Ardeos(haste: haste);
        fight.Set(Ardeos.Cinders, 0);

        fight.Cast<EngulfingFlames>();
        fight.Wait(20);

        Assert.Equal(8 * 5.0 / (1 + haste), fight.Amount(Ardeos.Cinders), ExactCinderTolerance);
    }

    [Theory]
    [InlineData(0.25)]
    public void A_Searing_Blaze_With_Wildfire_Generates_More_Than_15_Cinders(double haste)
    {
        var fight = StepFights.Ardeos(haste: haste);
        fight.Set(Ardeos.Cinders, 0);

        fight.Cast<SearingBlaze>();
        fight.Cast<Wildfire>();
        fight.Wait(40);

        using var check = new Checks(fight);
        check.True(fight.Amount(Ardeos.Cinders) > 15.0 + ExactCinderTolerance);
        check.Equal(16.8, fight.Amount(Ardeos.Cinders), CinderTolerance);
    }

    [Theory]
    [InlineData(0.25)]
    public void An_Engulfing_Flames_With_Wildfire_Generates_More_Than_30_Cinders(double haste)
    {
        var fight = StepFights.Ardeos(haste: haste);
        fight.Set(Ardeos.Cinders, 0);

        fight.Cast<EngulfingFlames>();
        fight.Cast<Wildfire>();
        fight.Wait(20);

        using var check = new Checks(fight);
        check.True(fight.Amount(Ardeos.Cinders) > 30.0 + ExactCinderTolerance);
        check.Equal(40.0, fight.Amount(Ardeos.Cinders), CinderTolerance);
    }

    [Theory]
    [InlineData(false, 90.0, 0)]
    public void Wildfire_Turns_Pyromanias_Three_Engulfing_Flames_Into_An_Ember(bool wildfire, double cinders, int embers)
    {
        var fight = StepFights.Ardeos(enemies: 3);
        fight.Set(Ardeos.Cinders, 0);

        fight.Cast<Pyromania>();
        if (wildfire) fight.Cast<Wildfire>();
        fight.Wait(20);

        using var check = new Checks(fight);
        check.Equal(cinders, fight.Amount(Ardeos.Cinders), CinderTolerance);
        check.Equal(embers, fight.ArdeosOf().BurningEmbers);
    }

    [Fact]
    public void Every_100_Cinders_Are_A_Burning_Ember()
    {
        var fight = StepFights.Ardeos();

        using var check = new Checks(fight);
        fight.Set(Ardeos.Cinders, 99);
        check.Equal(0, fight.ArdeosOf().BurningEmbers);
        fight.Set(Ardeos.Cinders, 250);
        check.Equal(2, fight.ArdeosOf().BurningEmbers);
    }

    [Fact]
    public void Detonate_Costs_A_Burning_Ember()
    {
        var fight = StepFights.Ardeos();

        fight.Cast<SearingBlaze>();

        using var check = new Checks(fight);
        fight.Set(Ardeos.Cinders, 99);
        check.False(fight.TryCast<Detonate>().Succeeded);

        fight.Set(Ardeos.Cinders, 250);
        fight.Cast<Detonate>();
        check.Equal(100, fight.Spends("Cinders").Single().Value, ExactCinderTolerance);
        check.Equal(1, fight.ArdeosOf().BurningEmbers);
    }

    [Theory]
    [InlineData(false, 6)]
    [InlineData(true, 12)]
    public void Each_Fire_Ball_Burn_Tick_Has_A_Controlled_Roll_Of_50_Percent_For_2_Cinders_And_Slow_Burn_Adds_A_Second(bool slowBurn, int rolls)
    {
        var fight = StepFights.Ardeos(haste: 0.25, talents: slowBurn ? [SlowBurn.TalentId] : null);
        fight.Set(Ardeos.Cinders, 0);
        var procs = fight.ForceProcs(key => key == Ardeos.TickCindersProcKey ? true : null);

        fight.Cast<FireBall>();
        fight.Wait(20);
        var chances = procs.ChancesOf(Ardeos.TickCindersProcKey);

        using var check = new Checks(fight);
        check.Equal(rolls, chances.Count);
        foreach (var chance in chances) check.Equal(1.0 - 0.64523506, chance, 1e-6);
        check.Equal(rolls * 2.0 / 1.25, fight.Amount(Ardeos.Cinders), ExactCinderTolerance);
    }

    [Fact]
    public void Fire_Ball_Burn_Cinders_Have_No_Falloff_Past_5_Enemies()
    {
        var fight = StepFights.Ardeos(enemies: 8);
        fight.Set(Ardeos.Cinders, 0);
        fight.ForceProcs(key => key == Ardeos.TickCindersProcKey ? true : null);

        fight.Cast<FireBall>();
        fight.Wait(2.0);

        Assert.Equal(8 * 2.0, fight.Amount(Ardeos.Cinders), ExactCinderTolerance);
    }
}
