using FellowshipSim.Core.Heroes.Xavian.Abilities;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class XavianSkyCrashTests
{
    [Theory]
    [InlineData(0.0)]
    [InlineData(1.5)]
    public void Sky_Crash_Hits_On_The_Fifth_Server_Frame_After_The_0_15_Seconds_Of_LeapDuration_At_Any_Haste(double haste)
    {
        var fight = StepFights.Of("Xavian", haste: haste, mainStat: 200);
        var cast = fight.Seconds();

        fight.Ability<SkyCrash>().Execute(fight.Context, fight.Enemy);
        fight.Wait(1.0);

        Assert.Equal(cast + 5.0 / 30.0, Assert.Single(fight.Damage<SkyCrash>()).Time.TotalSeconds, 0.0005);
    }
}
