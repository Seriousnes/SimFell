using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;

namespace FellowshipSim.Tests;

public class RisingSpiritTests
{
    private static Aura ApplyAt(params double[] seconds)
    {
        var auras = new AuraContainer();
        Aura? aura = null;
        foreach (var second in seconds) aura = auras.Apply(Hero.RisingSpirit, SimTime.FromSeconds(second));
        return aura!;
    }

    [Fact]
    public void The_duration_stops_at_twenty_seconds_and_a_stack_still_comes()
    {
        var aura = ApplyAt(95.261, 96.297, 102.277, 105.383, 108.488, 113.029, 114.065);

        Assert.Equal(7, aura.Stacks);
        Assert.Equal(SimTime.FromSeconds(95.261 + 20 + AuraContainer.ExpiryLagSeconds), aura.ExpiresAt);
    }
}
