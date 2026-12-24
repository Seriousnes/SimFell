using FellowshipSim.Core.Customization.Gems;
using FellowshipSim.Core.Customization.RelicPassives;

namespace FellowshipSim.Tests.Functional;

public class RelicCovetousGreed
{
    [Theory]
    [InlineData("Rime", 2, 1000.0)]
    [InlineData("Rime", 1, 350.0)]
    public void Covetous_Greed_Raises_Gem_Power_By_25_Percent_Rounded_Down(string hero, int slot, double power)
    {
        int[] relics = slot == 1 ? [CovetousGreed.RelicItemId] : [0, CovetousGreed.RelicItemId];
        var fight = StepFights.Of(hero, relics: relics, gemPower: new() { [GemColor.Ruby] = power });

        Assert.Equal(Math.Floor(power * 1.25), fight.GemPower(GemColor.Ruby));
    }
}
