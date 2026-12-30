using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Elarion;
using FellowshipSim.Core.Heroes.Elarion.Abilities;
using FellowshipSim.Core.Heroes.Elarion.Talents;

namespace FellowshipSim.Tests.Functional;

public class ElarionLegendaries
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Spirit_Refund_Has_A_50_Percent_Chance_To_Reset_The_Barrage_And_Give_Impending_Heartseeker(bool proc)
    {
        var fight = StepFights.Elarion(legendaries: [StarstrikersAscent.ChestItemId]);
        var procs = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? true
            : key == StarstrikersAscent.ProcKey ? proc
            : null);

        fight.Cast<HeartseekerBarrage>();

        using var check = new Checks(fight);
        check.Equal(1 - 0.64523506, procs.ChancesOf(StarstrikersAscent.ProcKey).Single(), 1e-6);
        check.True(fight.IsReady<HeartseekerBarrage>() == proc, proc ? "the barrage is ready" : "the barrage is on cooldown");
        check.True(fight.Has(ImpendingHeartseeker.Buff) == proc, proc ? "Impending Heartseeker is up" : "no Impending Heartseeker");
    }

    [Fact]
    public void Starstrikers_Ascent_50_Percent_Roll_Rises_With_Each_Miss_And_Starts_Again_At_A_Proc_And_With_Each_Fight()
    {
        var fight = StepFights.Elarion(legendaries: [StarstrikersAscent.ChestItemId]);
        var refunds = 0;
        var procs = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? true
            : key == StarstrikersAscent.ProcKey ? ++refunds == 3
            : null);

        for (var i = 0; i < 5; i++) Barrage();
        fight.Hero.BeginFight(fight.Hero.SimContext!);
        Barrage();

        double[] expected = [1 - 0.64523506, 1 - Math.Pow(0.64523506, 2), 1 - Math.Pow(0.64523506, 3), 1 - 0.64523506, 1 - Math.Pow(0.64523506, 2), 1 - 0.64523506];
        Assert.Equal(expected, procs.ChancesOf(StarstrikersAscent.ProcKey), (one, other) => Math.Abs(one - other) < 1e-6);

        void Barrage()
        {
            fight.Wait(60.0);
            fight.Cast<HeartseekerBarrage>();
        }
    }

    [Fact]
    public void Chained_Refunds_Keep_Impending_Heartseeker_Going_On_Barrages()
    {
        var fight = StepFights.Elarion(spirit: 0.25, legendaries: [StarstrikersAscent.ChestItemId]).WithoutDamageSpread();
        fight.ForceProcs(key => key == Hero.SpiritRefundProc || key == StarstrikersAscent.ProcKey);

        for (var i = 0; i < 3; i++) fight.Cast<HeartseekerBarrage>();
        fight.Wait(0.5);

        var arrows = fight.Damage<HeartseekerBarrage>();

        using var check = new Checks(fight);
        check.Equal(30, arrows.Count);
        for (var k = 1; k < 10; k++) check.Ratio(1.0, arrows[k].Value / arrows[0].Value, what: $"first barrage, arrow {k + 1}");
        for (var barrage = 1; barrage < 3; barrage++)
        for (var k = 1; k < 10; k++)
            check.Ratio(1 + 0.1 * k, arrows[barrage * 10 + k].Value / arrows[barrage * 10].Value,
                what: $"barrage {barrage + 1}, arrow {k + 1}");
    }

    [Fact]
    public void Highwind_Arrow_Afflicts_Its_Target_With_Shimmer_For_9_Seconds()
    {
        var fight = StepFights.Elarion(legendaries: [Shimmer.HeadItemId]);

        fight.Cast<HighwindArrow>();
        var end = fight.Damage<HighwindArrow>().Single().Time.TotalSeconds + 9.0;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.Has(Shimmer.Debuff, on: fight.Enemy));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.Has(Shimmer.Debuff, on: fight.Enemy));
    }

    [Fact]
    public void Highwind_Arrow_Ricochets_Afflict_Their_Enemies_With_Shimmer()
    {
        var fight = StepFights.Elarion(enemies: 4, legendaries: [Shimmer.HeadItemId]);

        fight.Cast<HighwindArrow>();
        fight.Wait(0.5);

        var shimmered = fight.Enemies().Where(enemy => fight.Has(Shimmer.Debuff, on: enemy)).ToList();

        using var check = new Checks(fight);
        check.Equal(3, fight.Damage<HighwindArrow>().Count, what: "hits");
        check.Equal(3, shimmered.Count, what: "enemies with Shimmer");
        check.True(shimmered.Contains(fight.Enemy), "the target has Shimmer");
    }

    [Fact]
    public void A_New_Shimmer_Adds_A_Stack_And_Restarts_The_9_Seconds()
    {
        var fight = StepFights.Elarion(legendaries: [Shimmer.HeadItemId]);

        fight.Cast<HighwindArrow>();
        fight.WaitUntil(5.0);
        fight.Cast<HighwindArrow>();
        var end = fight.Damage<HighwindArrow>().Last().Time.TotalSeconds + 9.0;

        fight.WaitUntil(end - 0.1);
        Assert.Equal(2, fight.Stacks(Shimmer.Debuff, on: fight.Enemy));
        fight.WaitUntil(end + 0.1);
        Assert.Equal(0, fight.Stacks(Shimmer.Debuff, on: fight.Enemy));
    }

    [Fact]
    public void Each_Shimmer_Stack_Raises_Damage_By_8_Percent_Up_To_3_Stacks()
    {
        var fight = StepFights.Elarion(legendaries: [Shimmer.HeadItemId]).WithoutDamageSpread();

        for (var i = 0; i < 5; i++)
        {
            fight.ResetCooldown<HighwindArrow>();
            fight.Set(Elarion.Focus, 100);
            fight.Cast<HighwindArrow>();
        }

        var arrows = fight.Damage<HighwindArrow>();
        double[] expected = [1.0, 1.08, 1.16, 1.24, 1.24];

        using var check = new Checks(fight);
        check.Equal(5, arrows.Count);
        for (var k = 1; k < arrows.Count; k++) check.Ratio(expected[k], arrows[k].Value / arrows[0].Value, what: $"arrow {k + 1}");
        check.Equal(3, fight.Stacks(Shimmer.Debuff, on: fight.Enemy));
    }

    private static bool VolleyFalling(StepDriver fight) => fight.Ability<StarfallVolley>().ActiveCount > 0;

    [Theory]
    [InlineData(true, 11.0)]
    public void Astronomers_Hail_Makes_Starfall_Volley_Last_3_Seconds_Longer(bool legendary, double duration)
    {
        var fight = StepFights.Elarion(legendaries: legendary ? [AstronomersHail.LegsItemId] : []);

        fight.Cast<StarfallVolley>();
        var end = fight.CompletedAt("Starfall Volley") + duration;

        fight.WaitUntil(end - 0.1);
        Assert.True(VolleyFalling(fight));
        fight.WaitUntil(end + 0.1);
        Assert.False(VolleyFalling(fight));
    }

    [Fact]
    public void Astronomers_Hail_Doubles_Starfall_Volley_Damage_On_Its_Main_Target()
    {
        var fight = StepFights.Elarion(enemies: 2, legendaries: [AstronomersHail.LegsItemId]).WithoutDamageSpread();

        fight.Cast<StarfallVolley>();
        fight.Wait(0.5);

        var strikes = fight.Damage<StarfallVolley>();
        var targetDamage = strikes.First(hit => hit.Target == fight.Enemy.Name).Value;
        var otherDamage = strikes.First(hit => hit.Target != fight.Enemy.Name).Value;

        AssertRatio(2.0, targetDamage / otherDamage);
    }

    [Theory]
    [InlineData(3)]
    public void Each_Multishot_Extends_Starfall_Volley_By_A_Quarter_Of_A_Second(int multishots)
    {
        var fight = StepFights.Elarion(legendaries: [AstronomersHail.LegsItemId]).WithMultishotCharges();

        fight.Cast<StarfallVolley>();
        var end = fight.CompletedAt("Starfall Volley") + 11.0 + 0.25 * multishots;
        for (var i = 0; i < multishots; i++)
        {
            fight.Set(Elarion.Focus, 100);
            fight.Cast<Multishot>();
        }

        fight.WaitUntil(end - 0.1);
        Assert.True(VolleyFalling(fight));
        fight.WaitUntil(end + 0.1);
        Assert.False(VolleyFalling(fight));
    }
}
