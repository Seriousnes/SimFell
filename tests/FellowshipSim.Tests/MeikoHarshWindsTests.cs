using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Meiko.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoHarshWindsTests
{
    private static StepDriver Fight(params int[] talents) => new(HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200, Talents = [.. talents] }));

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void Harsh_Winds_Counts_A_Vortexs_Own_Cast_Under_An_Earlier_Vortex_Alone_By_NewFinisherActivation(bool hasEarlierVortex, int stacks)
    {
        var fight = Fight(HarshWinds.TalentId);
        if (hasEarlierVortex) fight.Ability<SpiritedVortex>().Activate(fight.Context, fight.Enemy);
        fight.Ability<SpiritedVortex>().Execute(fight.Context, fight.Enemy);
        Assert.Equal(stacks, fight.Stacks(HarshWinds.Buff));
    }
}
