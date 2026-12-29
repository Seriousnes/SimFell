using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Xavian.Abilities;
using FellowshipSim.Core.Heroes.Xavian.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class XavianSunsTouchTests
{
    private const int DotId = 2725;

    private static StepDriver Fight() => StepFights.Of("Xavian", talents: [SunsTouch.TalentId], mainStat: 200, haste: 0.25);

    private static void Flash(StepDriver fight) => fight.Ability<BrilliantFlash>().Execute(fight.Context, fight.Enemy);

    [Fact]
    public void A_Tick_Is_An_Eighth_Of_0_3_Of_The_Hit_At_Any_Haste_By_CrAddToAndRecalculatePeriodicEffect()
    {
        var fight = Fight();

        Flash(fight);
        fight.Wait(6.1);

        var ticks = fight.Ticks(DotId);
        var dealt = Assert.Single(fight.Damage<BrilliantFlash>()).Value;
        Assert.Equal(5, ticks.Count);
        Assert.All(ticks, tick => Assert.Equal(dealt * 0.3 / 8, tick.Value, 6));
    }

    [Fact]
    public void A_Second_Hit_Joins_The_7_4_Ticks_Left_Over_8_7333_Ticks_By_CrAddToAndRecalculatePeriodicEffect()
    {
        var fight = Fight();

        Flash(fight);
        fight.Wait(2.0);
        Flash(fight);
        fight.Wait(1.0);

        var hits = fight.Damage<BrilliantFlash>();
        var ticks = fight.Ticks(DotId);
        Assert.Equal((7.4 * hits[0].Value * 0.3 / 8 + hits[1].Value * 0.3) / (8 + 11.0 / 15), ticks[^1].Value, 2);
    }

    [Fact]
    public void The_Heal_Has_The_Same_Tick_From_The_Whole_Heal_With_Its_Overheal_By_TotalHealthChange()
    {
        var fight = Fight();
        var heals = new List<HealingDone>();
        fight.Hero.OnHealingDone += (done, _, _, _) => heals.Add(done);

        Flash(fight);
        fight.Wait(6.1);

        var direct = heals.First(heal => !heal.IsPeriodic);
        var ticks = heals.Where(heal => heal.IsPeriodic).ToList();
        Assert.True(direct.Overheal > 0);
        Assert.Equal(5, ticks.Count);
        Assert.All(ticks, tick => Assert.Equal(direct.Raw * 0.3 / 8, tick.Raw, 6));
    }
}
