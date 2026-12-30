using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Meiko.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoPerfectStormTests
{
    private static StepDriver Fight() =>
        new StepDriver(HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200, Talents = [PerfectStorm.TalentId] })).WithoutDamageSpread();

    private static void SetHaste(StepDriver fight, double haste) =>
        fight.Hero.Auras.Apply(AuraDef.Internal("Test Haste", 0, 1, StatModifier.Add(StatType.Haste, haste)), fight.Now);

    private static void Kick(StepDriver fight) => fight.Ability<LashingStormkick>().Execute(fight.Context, fight.Enemy);

    [Fact]
    public void Each_Cast_Without_A_Repeat_Raises_The_Next_Chance_By_GA_Meiko_Passive_Talent_HighDamageCleave_DoubleStrike()
    {
        var fight = Fight();
        var procs = fight.ForceProcs(key => key == PerfectStorm.ProcKey ? false : null);
        for (var i = 0; i < 3; i++) Kick(fight);
        Assert.Equal([1 - 0.9042456, 1 - 0.9042456 * 0.9042456, 1 - 0.9042456 * 0.9042456 * 0.9042456], procs.ChancesOf(PerfectStorm.ProcKey),
            (expected, actual) => Math.Abs(expected - actual) < 1e-6);
    }

    [Fact]
    public void A_Haste_Change_Keeps_The_Missed_Casts_And_The_Haste_Multiplier_Is_2_At_Most()
    {
        var fight = Fight();
        var procs = fight.ForceProcs(key => key == PerfectStorm.ProcKey ? false : null);
        Kick(fight);
        SetHaste(fight, 0.2);
        Kick(fight);
        SetHaste(fight, 1.5);
        Kick(fight);
        Assert.Equal([1 - 0.9042456, 1 - 0.9042456 * 0.86363286, 1 - 0.9042456 * 0.86363286 * 0.64523506], procs.ChancesOf(PerfectStorm.ProcKey),
            (expected, actual) => Math.Abs(expected - actual) < 1e-6);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void A_Cast_Rolls_Once_And_Its_Repeat_0_4_Seconds_Later_Rolls_Nothing(int enemies)
    {
        var fight = Fight();
        for (var i = 1; i < enemies; i++) fight.AddEnemy();
        SetHaste(fight, 0.5);
        var procs = fight.ForceProcs(key => key == PerfectStorm.ProcKey ? true : null);
        var start = fight.Now;
        Kick(fight);
        fight.Wait(3.0);
        Assert.Single(procs.ChancesOf(PerfectStorm.ProcKey));
        var repeat = fight.Events.Where(e => e.Kind == StepEventKind.Damage && e.AbilityId == 2310).ToList();
        Assert.Equal(enemies, repeat.Count);
        Assert.All(repeat, hit => Assert.Equal(0.4, (hit.Time - start).TotalSeconds, 3));
    }

    [Fact]
    public void The_Next_Fight_Starts_With_No_Missed_Cast()
    {
        var fight = Fight();
        var procs = fight.ForceProcs(key => key == PerfectStorm.ProcKey ? false : null);
        Kick(fight);
        fight.Hero.ResetForIteration();
        Kick(fight);
        Assert.All(procs.ChancesOf(PerfectStorm.ProcKey), chance => Assert.Equal(1 - 0.9042456, chance, 6));
    }
}
