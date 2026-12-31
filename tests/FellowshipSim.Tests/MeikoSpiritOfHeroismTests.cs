using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoSpiritOfHeroismTests
{
    [Fact]
    public void Twin_Souls_Army_Of_One_Gives_30_Percent_Haste_For_20_Seconds_By_Effect_1350()
    {
        var fight = new StepDriver(HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200 }));
        fight.Hero.Resources.Get(Hero.SpiritPoints).Current = 100;
        fight.Ability<TwinSoulsArmyOfOne>().Execute(fight.Context, fight.Enemy);
        Assert.Equal(1_001_350, fight.Hero.SpiritOfHeroismAura.LogId);
        Assert.Equal(0.3, fight.Haste(), 9);
        fight.Wait(19.9);
        Assert.Equal(0.3, fight.Haste(), 9);
        fight.Wait(0.2);
        Assert.Equal(0.0, fight.Haste(), 9);
    }
}
