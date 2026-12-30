using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Meiko.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoWillOfStoneTests
{
    private static StepDriver Fight(params int[] talents) =>
        new StepDriver(HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200, Talents = [.. talents] })).WithoutDamageSpread();

    private static void SetHaste(StepDriver fight, double haste) =>
        fight.Hero.Auras.Apply(AuraDef.Internal("Test Haste", 0, 1, StatModifier.Add(StatType.Haste, haste)), fight.Now);

    private static List<StepEvent> Hits(StepDriver fight) => [.. fight.Events.Where(e => e.Kind == StepEventKind.Damage && e.AbilityId == 1120)];

    private static void AssertTimes(IEnumerable<double> expected, StepDriver fight) =>
        Assert.Equal(expected, Hits(fight).Select(hit => hit.Time.TotalSeconds), (time, actual) => Math.Abs(time - actual) < 0.003);

    [Fact]
    public void Will_Of_Stone_Starts_A_Vortex_And_Spirited_Strikes_By_Its_Effects_To_Apply()
    {
        var fight = Fight(WillOfStone.TalentId);
        fight.Ability<ShatterEarth>().Execute(fight.Context, fight.Enemy);
        Assert.True(fight.Has(SpiritedVortex.Buff));
        Assert.True(fight.Has(DoublePalmStrike.Buff));
        Assert.Equal(1_001_534, DoublePalmStrike.Buff.LogId);
        fight.Wait(50.0);
        AssertTimes(Enumerable.Range(0, 16).Select(i => i * 2.0), fight);
    }

    [Theory]
    [InlineData(5.0, 18)]
    [InlineData(4.0, 18)]
    [InlineData(29.0, 30)]
    public void Will_Of_Stone_Under_A_Vortex_Refreshes_Its_Duration_And_Keeps_Its_Ticks_By_Its_Vortex_Buff(double after, int hits)
    {
        var fight = Fight(WillOfStone.TalentId);
        fight.Ability<SpiritedVortex>().Activate(fight.Context, fight.Enemy, 1.5);
        fight.Wait(after);
        SetHaste(fight, 1.0);
        fight.Ability<ShatterEarth>().Execute(fight.Context, fight.Enemy);
        Assert.Equal(30.0, (fight.Hero.Auras.Get(SpiritedVortex.Buff, fight.Now)!.ExpiresAt - fight.Now).TotalSeconds, 1);
        fight.Wait(70.0);
        AssertTimes(Enumerable.Range(0, hits).Select(i => i * 2.0), fight);
        var amounts = Hits(fight).Select(hit => hit.IsCrit ? hit.Value / 2 : hit.Value).ToList();
        Assert.All(amounts, amount => Assert.Equal(amounts[0], amount, 6));
    }

    [Fact]
    public void Will_Of_Stone_Keeps_The_Twice_Raised_Dodge_Of_A_Vortex_For_Its_New_Duration()
    {
        var fight = Fight(WillOfStone.TalentId);
        var vortex = fight.Ability<SpiritedVortex>();
        vortex.NextDodgeScale = 2.0;
        vortex.Activate(fight.Context, fight.Enemy);
        fight.Wait(20.0);
        fight.Ability<ShatterEarth>().Execute(fight.Context, fight.Enemy);
        fight.Wait(25.0);
        Assert.True(fight.Has(SpiritedVortex.EnhancedDodge));
        fight.Wait(6.0);
        Assert.False(fight.Has(SpiritedVortex.EnhancedDodge));
        Assert.False(fight.Has(SpiritedVortex.Buff));
    }

    [Fact]
    public void Will_Of_Stone_After_A_Vortexs_Last_Hit_And_Under_Its_Buff_Keeps_Its_Ticks()
    {
        var fight = Fight(WillOfStone.TalentId);
        SetHaste(fight, 0.25);
        fight.Ability<SpiritedVortex>().Activate(fight.Context, fight.Enemy);
        fight.Wait(29.5);
        fight.Ability<ShatterEarth>().Execute(fight.Context, fight.Enemy);
        fight.Wait(70.0);
        AssertTimes(Enumerable.Range(0, 38).Select(i => i * 1.6), fight);
    }
}
