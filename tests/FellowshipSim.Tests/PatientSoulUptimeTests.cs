using FellowshipSim.Core.APL;
using FellowshipSim.Core.Customization.Sigils;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Core.Overrides;
using FellowshipSim.Engine;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class PatientSoulUptimeTests
{
    private const double RankFourRating = 42;

    private static CharacterBuild Build(bool worn = true) => new()
    {
        Name = "x", Hero = "Rime", PrimaryStat = 200, Stamina = 500, Augmentations = worn ? [new(PatientSoul.SigilId, 4)] : [],
    };

    private static EngineOverride[] Lines(double? uptime) =>
        uptime is { } value ? [new EngineOverride(OverrideKind.Sigil, "patient_soul", "uptime", value)] : [];

    private static StepDriver Fight(double? uptime, int seed = 1, bool worn = true) =>
        new(HeroImporter.Import(Build(worn), EngineOverrides.Of(Lines(uptime))), seed);

    private static MonteCarloResult Sim(double? uptime, int seed = 1, int fights = 400) =>
        new MonteCarloSimulator(() => HeroImporter.Import(Build(), EngineOverrides.Of(Lines(uptime))), AplParser.ParseScript("actions=/frost_bolt"))
            .Run(SimTime.FromSeconds(170), fights, keepFightDamage: true, degreeOfParallelism: 2, seeds: FightSeeds.Of(seed));

    [Fact]
    public void The_Uptime_Is_An_Override_With_Default_1()
    {
        var profile = SimProfile.Parse("rime=\"x\"\nprimary_stat=200\nstamina=500\nsigils=patient_soul:4\noverride.sigil.patient_soul.uptime=0.8\n");
        var applied = Assert.Single(OverrideCheck.Applied(profile.Profile.Build, profile.Settings.Overrides)!);
        Assert.Equal(1.0, applied.Default);
        Assert.Equal(0.8, applied.Amount);
        Assert.DoesNotContain(OverrideNames.Of(Build()).Values(OverrideKind.Sigil, "patient_soul"), value => value.Name.Contains("cycle"));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public void An_Uptime_Of_1_Or_More_Gives_The_Result_Without_The_Line(double uptime)
    {
        var plain = Sim(null, fights: 20);
        var full = Sim(uptime, fights: 20);
        Assert.Equal(20, plain.IterationDamage.Count);
        Assert.Equal(plain.IterationDamage, full.IterationDamage);
        Assert.DoesNotContain(full.Buffs, buff => buff.Name == PatientSoul.Buff.Name);
    }

    [Theory]
    [InlineData(0.2)]
    [InlineData(0.5)]
    [InlineData(0.8)]
    public void The_Buff_Table_Has_The_Uptime(double uptime)
    {
        var buff = Assert.Single(Sim(uptime).Buffs, buff => buff.Name == PatientSoul.Buff.Name);
        Assert.Equal(1002149, buff.LogId);
        Assert.InRange(buff.Uptime, uptime - 0.02, uptime + 0.02);
    }

    [Fact]
    public void A_Seed_Repeats_The_Fights()
    {
        var first = Sim(0.5, seed: 7, fights: 20);
        Assert.Equal(first.IterationDamage, Sim(0.5, seed: 7, fights: 20).IterationDamage);
        Assert.NotEqual(first.IterationDamage, Sim(0.5, seed: 8, fights: 20).IterationDamage);
    }

    [Fact]
    public void The_Buff_Has_The_Whole_Expertise_Rating_While_It_Is_Up_And_None_While_It_Is_Down()
    {
        var fight = Fight(0.5);
        var plain = Fight(null, worn: false).Expertise();
        var upSeconds = 0;
        for (var second = 0; second < 600; second++)
        {
            fight.Wait(1.0);
            var up = fight.Has(PatientSoul.Buff);
            if (up) upSeconds++;
            Assert.Equal(up ? RankFourRating * 0.0016 : 0.0, fight.Expertise() - plain, 9);
        }
        Assert.InRange(upSeconds, 298, 302);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(0.5, 1.025)]
    [InlineData(0.8, 1.04)]
    [InlineData(1.0, 1.05)]
    public void Max_Health_Has_The_Mean_Of_The_5_Percent_And_Stays_Full_All_Fight(double uptime, double factor)
    {
        var plain = Fight(null, worn: false).Context.HeroMember.Health.Max;
        for (var seed = 1; seed <= 5; seed++)
        {
            var fight = Fight(uptime, seed);
            fight.Context.MakeParty([]);
            var health = fight.Context.HeroMember.Health;
            for (var second = 0; second < 130; second++)
            {
                Assert.Equal(plain * factor, health.Max, 6);
                Assert.Equal(1.0, health.Share, 12);
                fight.Wait(1.0);
            }
        }
    }

    [Fact]
    public void An_Uptime_Of_0_Gives_No_Buff()
    {
        var fight = Fight(0.0);
        fight.Wait(130.0);
        Assert.DoesNotContain(fight.Events, happened => happened.Name == PatientSoul.Buff.Name);
        Assert.False(fight.Has(PatientSoul.Buff));
        Assert.Equal(Fight(null, worn: false).Expertise(), fight.Expertise());
        Assert.DoesNotContain(Sim(0.0, fights: 20).Buffs, buff => buff.Name == PatientSoul.Buff.Name);
    }

    [Fact]
    public void The_Buff_Stays_At_The_Heros_Death()
    {
        var fight = Fight(0.99);
        Assert.True(fight.Has(PatientSoul.Buff));
        fight.Context.Kill(fight.Context.HeroMember);
        Assert.True(fight.Has(PatientSoul.Buff));
    }
}
