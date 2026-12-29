using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Xavian;
using FellowshipSim.Core.Heroes.Xavian.Abilities;
using FellowshipSim.Core.Heroes.Xavian.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class XavianRollTests
{
    private const double Tolerance = 1e-6;

    private const double MissAt6 = 0.99435335;
    private const double MissAt15 = 0.9649663;
    private const double MissAt17 = 0.9551357;
    private const double MissAt20 = 0.9381754;
    private const double MissAt30 = 0.86363286;
    private const double MissAt50 = 0.64523506;

    private static StepDriver Fight(int[]? talents = null, int[]? legendaries = null) =>
        StepFights.Of("Xavian", talents: talents, legendaries: legendaries, mainStat: 200);

    private static void Same(IEnumerable<double> expected, IEnumerable<double> rolled) =>
        Assert.Equal(expected, rolled, (left, right) => Math.Abs(left - right) < Tolerance);

    private static bool GivesSwiftReprieval(ProcKey key) => key == SunStrike.ProcKey || key == BlindingSlash.ProcKey || key == Omnistrike.ProcKey;

    [Fact]
    public void Swift_Reprieval_Has_One_Stream_For_Sun_Strike_Blinding_Slash_And_Omnistrike_By_Sune_CheckResourceProc()
    {
        var fight = Fight();
        var forced = fight.ForceProcs(key => GivesSwiftReprieval(key) ? key == Omnistrike.ProcKey : null);

        fight.CastWhenReady("Sun Strike");
        fight.CastWhenReady("Blinding Slash");
        fight.CastWhenReady("Omnistrike");
        fight.CastWhenReady("Sun Strike");

        Same([1 - MissAt15, 1 - MissAt15], forced.ChancesOf(SunStrike.ProcKey));
        Same([1 - MissAt15 * MissAt15], forced.ChancesOf(BlindingSlash.ProcKey));
        Same([1 - MissAt15 * MissAt15 * MissAt30], forced.ChancesOf(Omnistrike.ProcKey));
        Assert.Equal(1, fight.Stacks(Xavian.SwiftReprieval));
    }

    [Fact]
    public void Solar_Blades_Swift_Reprieval_At_A_Chance_Of_1_Has_No_Roll_By_Sune_CheckResourceProc()
    {
        var fight = Fight();
        var forced = fight.ForceProcs(key => GivesSwiftReprieval(key) ? false : null);

        fight.CastWhenReady("Sun Strike");
        fight.CastWhenReady("Solar Blades");
        fight.CastWhenReady("Sun Strike");

        Same([1 - MissAt15, 1 - MissAt15 * MissAt15], forced.ChancesOf(SunStrike.ProcKey));
        Assert.Equal(1, fight.Stacks(Xavian.SwiftReprieval));
    }

    [Fact]
    public void Brilliant_Flashs_Spirit_Refund_Has_A_Stream_Of_Its_Own_By_The_Spirit_Proc_Handler()
    {
        var fight = StepFights.Of("Xavian", mainStat: 200, spirit: 0.2);
        var forced = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? false : null);

        fight.Apply(Xavian.SwiftReprieval, stacks: 2);
        fight.CastWhenReady("Brilliant Flash");
        fight.CastWhenReady("Solar Blades");
        fight.CastWhenReady("Brilliant Flash");

        Same([1 - MissAt20, 1 - MissAt17, 1 - MissAt20 * MissAt20], forced.ChancesOf(Hero.SpiritRefundProc));
    }

    [Fact]
    public void Rising_Suns_Second_Omnistrike_Rolls_At_The_Row_Of_50_Percent_Squared_By_The_Omnistrike_Graph()
    {
        var fight = Fight([RisingSun.TalentId]);
        var forced = fight.ForceProcs(key => key == RisingSun.ProcKey ? false : null);

        fight.CastWhenReady("Omnistrike");
        fight.CastWhenReady("Omnistrike");

        Same([1 - MissAt50, 1 - MissAt50 * MissAt50], forced.ChancesOf(RisingSun.ProcKey));
    }

    [Fact]
    public void Golden_Hour_Has_One_Stream_For_Every_Offensive_Ability_By_Its_Passive_Graph()
    {
        var fight = Fight([GoldenHour.TalentId]);
        var forced = fight.ForceProcs(key => key == GoldenHour.ProcKey ? false : null);

        fight.CastWhenReady("Sun Strike");
        fight.CastWhenReady("Blinding Slash");

        Same([1 - MissAt6, 1 - MissAt6 * MissAt6], forced.ChancesOf(GoldenHour.ProcKey));
    }

    [Fact]
    public void Golden_Hour_Rolls_On_Decree_Of_The_Sun_By_Its_Tag_AbilityType_Skill_Offensive()
    {
        var fight = Fight([GoldenHour.TalentId]);
        var forced = fight.ForceProcs(key => key == GoldenHour.ProcKey ? false : null);

        fight.Set(Hero.SpiritPoints, 100);
        fight.CastWhenReady("Decree of the Sun");

        Same([1 - MissAt6], forced.ChancesOf(GoldenHour.ProcKey));
    }

    [Fact]
    public void Suns_Verdicts_Second_Roll_Is_The_Row_Of_20_Percent_Squared_By_Its_Passive_Graph()
    {
        var fight = Fight([SunsVerdict.TalentId]);
        var forced = fight.ForceProcs(key => key == SunsVerdict.ProcKey ? false : null);

        fight.Apply(Xavian.SwiftReprieval, stacks: 2);
        fight.CastWhenReady("Brilliant Flash");
        fight.CastWhenReady("Brilliant Flash");

        Same([1 - MissAt20, 1 - MissAt20 * MissAt20], forced.ChancesOf(SunsVerdict.ProcKey));
    }

    [Fact]
    public void Solar_Glares_Second_Roll_Is_The_Row_Of_30_Percent_Squared_By_The_Solar_Blades_Graph()
    {
        var fight = Fight(legendaries: [SolarGlare.ChestItemId]);
        var forced = fight.ForceProcs(key => key == SolarGlare.ProcKey ? false : null);

        fight.CastWhenReady("Solar Blades");
        fight.CastWhenReady("Solar Blades");

        Same([1 - MissAt30, 1 - MissAt30 * MissAt30], forced.ChancesOf(SolarGlare.ProcKey));
    }

    [Fact]
    public void Attack_Misses_5_Percent_And_Is_Dodged_5_Percent_By_An_Enemy_With_No_Cast_By_13706_Logged_Swings()
    {
        var fight = Fight();
        var forced = fight.ForceProcs(key => key == Attack.MissedProcKey || key == Attack.DodgedProcKey ? false : null);

        fight.CastWhenReady("Attack");

        Same([0.05], forced.ChancesOf(Attack.MissedProcKey));
        Same([0.05], forced.ChancesOf(Attack.DodgedProcKey));
    }

    [Fact]
    public void An_Enemy_With_A_Cast_Dodges_No_Attack_By_1755_Logged_Swings()
    {
        var fight = Fight();
        var forced = fight.ForceProcs(key => key == Attack.MissedProcKey || key == Attack.DodgedProcKey ? false : null);

        fight.Enemy.BeginCast(fight.Context, "Test Cast", 5);
        fight.CastWhenReady("Attack");

        Same([0.0], forced.ChancesOf(Attack.DodgedProcKey));
    }

    [Fact]
    public void A_Dodged_Attack_Deals_0_Damage()
    {
        var fight = Fight();
        fight.ForceProcs(key => key == Attack.MissedProcKey ? false : key == Attack.DodgedProcKey ? true : null);

        fight.CastWhenReady("Attack");

        Assert.All(fight.Damage<Attack>(), hit => Assert.Equal(0.0, hit.Value));
    }

    [Fact]
    public void Gleaming_Strikes_Gives_Each_Sun_Strike_2_Sunstruck_By_The_Sun_Strike_Graph_And_20_Logged_Casts()
    {
        var fight = Fight([GleamingStrikes.TalentId]);

        fight.CastWhenReady("Sun Strike");
        Assert.Equal(2, fight.Stacks(SunStrike.Sunstruck, fight.Enemy));
        fight.CastWhenReady("Sun Strike");

        Assert.Equal(4, fight.Stacks(SunStrike.Sunstruck, fight.Enemy));
    }

    [Fact]
    public void Aura_Of_Solace_Costs_10_Mana_And_Rolls_Spirit_Refund_At_Each_Cast_On_And_Off_By_Its_Commit()
    {
        var fight = StepFights.Of("Xavian", mainStat: 200, spirit: 0.2);
        var forced = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? false : null);
        var xavian = (Xavian)fight.Hero;

        for (var cast = 0; cast < 2; cast++)
        {
            var held = xavian.ManaHeld;
            xavian.AuraOfSolace.Execute(fight.Context, fight.Enemy);
            Assert.Equal(held - 10, xavian.ManaHeld, 6);
        }

        Assert.False(xavian.AuraOfSolace.IsActive(fight.Context.CurrentTime));
        Same([1 - MissAt17, 1 - MissAt17 * MissAt17], forced.ChancesOf(Hero.SpiritRefundProc));
    }

    [Fact]
    public void Aura_Of_Solaces_Upkeep_Has_No_Spirit_Refund_Roll_By_The_Tag_SkipSpiritRefund()
    {
        var fight = StepFights.Of("Xavian", mainStat: 200, spirit: 0.2);
        var forced = fight.ForceProcs(key => key == Hero.SpiritRefundProc ? false : null);

        ((Xavian)fight.Hero).AuraOfSolace.Execute(fight.Context, fight.Enemy);
        fight.Wait(5.0);

        Assert.Single(forced.ChancesOf(Hero.SpiritRefundProc));
    }
}
