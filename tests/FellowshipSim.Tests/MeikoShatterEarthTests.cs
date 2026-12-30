using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoShatterEarthTests
{
    private static List<double> QuakeTicks(double hasteAtTheSlam, double hasteAfterIt)
    {
        var fight = new StepDriver(HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200 })).WithoutDamageSpread();
        void SetHaste(double haste) => fight.Hero.Auras.Apply(AuraDef.Internal("Test Haste", 0, 1, StatModifier.Add(StatType.Haste, haste)), fight.Now);
        SetHaste(hasteAtTheSlam);
        fight.Ability<ShatterEarth>().Quake.Begin(fight.Context, [fight.Enemy]);
        fight.Wait(0.1);
        SetHaste(hasteAfterIt);
        fight.Wait(20.0);
        return [.. fight.Ticks(1556).Select(tick => Math.Round(tick.Time.TotalSeconds, 2))];
    }

    [Fact]
    public void Each_Quakes_Period_Of_1_Second_Has_The_Haste_Of_Its_Application_By_Effect_1556()
    {
        Assert.Equal([1.0, 2.0, 3.0, 4.0, 5.0], QuakeTicks(0.0, 1.0));
        Assert.Equal([0.8, 1.6, 2.4, 3.2, 4.0, 4.8], QuakeTicks(0.25, 0.0));
    }
}
