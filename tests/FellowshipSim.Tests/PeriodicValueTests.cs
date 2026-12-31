using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class PeriodicValueTests
{
    [Theory]
    [InlineData(0.0, 192.0)]
    [InlineData(0.25, 189.84375)]
    public void An_Added_Amount_Joins_The_Ticks_Left_From_The_Next_Tick_By_CrAddToAndRecalculatePeriodicEffect(double haste, double tick)
    {
        var fight = StepFights.Of("Vigour", haste: haste);
        var ctx = fight.Context;
        var value = new PeriodicValue(periodSeconds: 1.5, durationSeconds: 12.0);
        value.Start(800.0, ctx.CurrentTime);
        value.Effect = PeriodicEffect.BeginHasted(ctx, fight.Hero, "Test Hot", 12.0, 1.5, tickOnStart: false, partialFinalTick: true,
            onTick: (_, _) => { }, tickHaste: TickHaste.Rate | TickHaste.Delay);
        Assert.Equal(100.0, value.PerTick, 9);
        fight.Wait(0.5);

        Assert.True(value.AddTo(ctx, 800.0));

        Assert.Equal(tick, value.PerTick, 6);
    }
}
