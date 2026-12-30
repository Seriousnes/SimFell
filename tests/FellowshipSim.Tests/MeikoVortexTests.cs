using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Meiko.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoVortexTests
{
    private static StepDriver Fight(params int[] talents) =>
        new StepDriver(HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200, Talents = [.. talents] })).WithoutDamageSpread();

    private static void SetHaste(StepDriver fight, double haste) =>
        fight.Hero.Auras.Apply(AuraDef.Internal("Test Haste", 0, 1, StatModifier.Add(StatType.Haste, haste)), fight.Now);

    private static List<StepEvent> Hits(StepDriver fight) => [.. fight.Events.Where(e => e.Kind == StepEventKind.Damage && e.AbilityId == 1120)];

    private static void AssertTimes(IEnumerable<double> expected, StepDriver fight) =>
        Assert.Equal(expected, Hits(fight).Select(hit => hit.Time.TotalSeconds), (time, actual) => Math.Abs(time - actual) < 0.003);

    private static void CastVortex(StepDriver fight)
    {
        fight.Cast<SpiritPalm>();
        fight.Cast<EarthFist>();
        fight.Cast<SpiritedVortex>();
    }

    [Theory]
    [InlineData(0.0, 16)]
    [InlineData(0.3, 20)]
    [InlineData(1.0, 31)]
    public void A_Vortex_Hits_In_Its_Casts_Frame_And_Each_2_Seconds_Over_Haste_To_30_1_Seconds_By_BP_Meiko_DurationalAoeDamageBuff(double haste, int hits)
    {
        var fight = Fight();
        SetHaste(fight, haste);
        fight.Ability<SpiritedVortex>().Activate(fight.Context, fight.Enemy);
        Assert.Empty(Hits(fight));
        fight.Wait(40.0);
        Assert.Equal(hits, Hits(fight).Count);
        AssertTimes(Enumerable.Range(0, hits).Select(i => i * 2.0 / (1 + haste)), fight);
    }

    [Fact]
    public void A_Vortex_Keeps_The_Haste_Of_Its_Cast()
    {
        var fight = Fight();
        fight.Ability<SpiritedVortex>().Activate(fight.Context, fight.Enemy);
        fight.Wait(1.0);
        SetHaste(fight, 1.0);
        fight.Wait(40.0);
        AssertTimes(Enumerable.Range(0, 16).Select(i => i * 2.0), fight);
    }

    [Fact]
    public void A_New_Vortex_Ends_The_Old_One()
    {
        var fight = Fight();
        fight.Ability<SpiritedVortex>().Activate(fight.Context, fight.Enemy);
        fight.Wait(5.0);
        fight.Ability<SpiritedVortex>().Activate(fight.Context, fight.Enemy);
        fight.Wait(50.0);
        AssertTimes([0, 2, 4, .. Enumerable.Range(0, 16).Select(i => 5 + i * 2.0)], fight);
    }

    [Fact]
    public void Warden_Of_The_Temple_Raises_Each_Hit_Of_The_Vortex_1_5_Times_Once()
    {
        var plain = Fight(WardenOfTheTemple.TalentId);
        CastVortex(plain);
        plain.Wait(40.0);
        var enhanced = Fight(WardenOfTheTemple.TalentId);
        enhanced.Apply(WardenOfTheTemple.Buff, stacks: 3);
        CastVortex(enhanced);
        enhanced.Wait(40.0);
        Assert.Equal(16, Hits(plain).Count);
        Assert.Equal(16, Hits(enhanced).Count);
        for (var i = 0; i < 16; i++) Assert.Equal(1.5, Hits(enhanced)[i].Value / Hits(plain)[i].Value, 6);
    }

    [Theory]
    [InlineData(5.95, 4)]
    [InlineData(5.85, 3)]
    public void A_Vortex_Hits_Until_0_1_Seconds_After_Its_Buff_Is_Gone(double removedAt, int hits)
    {
        var fight = Fight();
        fight.Ability<SpiritedVortex>().Activate(fight.Context, fight.Enemy);
        fight.Wait(removedAt);
        fight.Hero.Auras.Remove(SpiritedVortex.Buff, fight.Now);
        fight.Wait(40.0);
        AssertTimes(Enumerable.Range(0, hits).Select(i => i * 2.0), fight);
    }
}
