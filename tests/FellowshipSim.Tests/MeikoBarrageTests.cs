using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoBarrageTests
{
    private static List<StepEvent> Barrage(double haste, int earthfall, double hasteInTheChannel)
    {
        var fight = new StepDriver(HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200 })).WithoutDamageSpread();
        void SetHaste(double value) => fight.Hero.Auras.Apply(AuraDef.Internal("Test Haste", 0, 1, StatModifier.Add(StatType.Haste, value)), fight.Now);
        fight.Cast<EarthFist>();
        fight.Cast<WindKick>();
        SetHaste(haste);
        if (earthfall > 0) fight.Apply(RisingEarth.Earthfall, stacks: earthfall);
        var start = fight.Now;
        fight.StartCast<EarthfistBarrage>();
        fight.Wait(0.4);
        SetHaste(hasteInTheChannel);
        fight.Wait(3.0);
        return [.. fight.Events.Where(e => e.Kind == StepEventKind.Damage && e.AbilityId == 1112).Select(e => e with { Time = e.Time - start })];
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.6, 0.6)]
    [InlineData(0.0, 1.0)]
    public void A_Barrage_Has_5_Hits_In_1_Second_At_Any_Haste_By_GA_Meiko_ChanneledHeavyDamage(double haste, double hasteInTheChannel)
    {
        var hits = Barrage(haste, 0, hasteInTheChannel);
        Assert.Equal([0.0, 0.25, 0.5, 0.75, 1.0], hits.Select(hit => hit.Time.TotalSeconds), (expected, actual) => Math.Abs(expected - actual) < 0.04);
    }

    [Fact]
    public void One_Earthfall_Charge_Doubles_Each_Of_The_5_Hits_By_The_Multiplier_Read_At_The_Cast()
    {
        var plain = Barrage(0.0, 0, 0.0);
        var doubled = Barrage(0.0, 1, 0.0);
        Assert.Equal(5, doubled.Count);
        for (var i = 0; i < 5; i++) Assert.Equal(2.0, doubled[i].Value / plain[i].Value, 6);
    }
}
