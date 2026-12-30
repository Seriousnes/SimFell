using FellowshipSim.Core.Customization.Aspects;
using FellowshipSim.Core.Customization.Sigils;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Elarion;
using FellowshipSim.Core.Heroes.Elarion.Abilities;

namespace FellowshipSim.Tests.Functional;

public class ElarionLunarlightMark
{
    [Theory]
    [InlineData("Lunarlight Mark", 0)]
    [InlineData("Celestial Shot", 1)]
    public void Lunarlight_Mark_Without_The_Targeted_Offensive_Tag_Gives_No_Hunters_Focus(string ability, int stacks)
    {
        var fight = StepFights.Of("Elarion", augmentations: [new(HuntersFocus.SigilId, 1)]);

        fight.Cast(ability);

        Assert.Equal(stacks, fight.Stacks(HuntersFocus.Buff));
    }

    [Theory]
    [InlineData(false, 1 - 0.9042456)]
    [InlineData(true, 1 - 0.64523506)]
    public void A_Hit_On_A_Marked_Enemy_Calls_Down_A_Salvo_25_Percent_Of_The_Time_And_A_Crit_50(bool crit, double chance)
    {
        var fight = StepFights.Elarion();
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? false : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 1, on: fight.Enemy);

        fight.Cast<FocusedShot>(crit: crit);

        Assert.Equal(chance, Assert.Single(procs.ChancesOf(LunarlightSalvo.ProcKey)), 1e-6);
    }

    [Theory]
    [InlineData("Multishot")]
    [InlineData("Highwind Arrow")]
    public void Every_Hit_Of_An_Ability_On_A_Marked_Enemy_Can_Call_Down_A_Salvo(string ability)
    {
        var fight = StepFights.Elarion().WithMultishotCharges();
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? false : null);
        fight.Set(Elarion.Focus, 100);
        fight.Apply(LunarlightMark.Debuff, stacks: LunarlightMark.Constants.MaxStacks, on: fight.Enemy);

        fight.Cast(ability);
        fight.Wait(10.0);

        var chances = procs.ChancesOf(LunarlightSalvo.ProcKey);

        using var check = new Checks(fight);
        check.True(fight.Damage(ability).Count > 0);
        check.Equal(fight.Damage(ability).Count, chances.Count);
        for (var i = 0; i < chances.Count; i++) check.Equal(1 - Math.Pow(0.9042456, i + 1), chances[i], 1e-5, what: $"25% roll {i + 1}");
    }

    [Theory]
    [InlineData(Kindling.SigilId, "Kindling")]
    [InlineData(AmethystSplinters.AspectId, "Amethyst Splinter")]
    public void Every_Tick_Of_Kindling_Or_Amethyst_Splinters_On_A_Marked_Enemy_Can_Call_Down_A_Salvo(int augmentation, string ticks)
    {
        var fight = StepFights.Elarion(augmentations: [new(augmentation, 1)]);
        var procs = fight.ForceProcs(key => key == Kindling.ProcKey ? true
            : key == LunarlightSalvo.ProcKey ? false
            : null);

        fight.Cast<FocusedShot>(crit: true);
        fight.Apply(LunarlightMark.Debuff, stacks: 1, on: fight.Enemy);
        fight.Wait(10.0);

        var chances = procs.ChancesOf(LunarlightSalvo.ProcKey);
        var tickCount = fight.Damage(ticks).Count;

        using var check = new Checks(fight);
        check.True(tickCount > 0, "it ticks");
        check.Equal(tickCount, chances.Count, what: "salvo rolls: each tick's");
        for (var i = 0; i < chances.Count; i++) check.Equal(1 - Math.Pow(0.9042456, i + 1), chances[i], 1e-5, what: $"25% roll {i + 1}");
    }

    [Fact]
    public void Salvo_Rolls_Of_25_Percent_And_50_Percent_Have_One_Miss_Count_And_Start_Again_At_A_Salvo()
    {
        var fight = StepFights.Elarion();
        var rolls = 0;
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? ++rolls == 3 : null);
        fight.Apply(LunarlightMark.Debuff, stacks: LunarlightMark.Constants.MaxStacks, on: fight.Enemy);

        fight.Cast<FocusedShot>(crit: false);
        fight.Cast<FocusedShot>(crit: true);
        fight.Cast<FocusedShot>(crit: false);
        fight.Cast<FocusedShot>(crit: false);

        double[] expected = [1 - 0.9042456, 1 - 0.9042456 * 0.64523506, 1 - 0.9042456 * 0.64523506 * 0.9042456, 1 - 0.9042456];
        Assert.Equal(expected, procs.ChancesOf(LunarlightSalvo.ProcKey), (one, other) => Math.Abs(one - other) < 1e-6);
    }

    [Fact]
    public void Salvo_Roll_Starts_Again_With_Each_Fight()
    {
        var fight = StepFights.Elarion();
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? false : null);
        fight.Apply(LunarlightMark.Debuff, on: fight.Enemy);
        fight.Cast<FocusedShot>(crit: false);

        fight.Hero.BeginFight(fight.Hero.SimContext!);
        fight.Apply(LunarlightMark.Debuff, on: fight.Enemy);
        fight.Cast<FocusedShot>(crit: false);

        Assert.Equal(1 - 0.9042456, procs.ChancesOf(LunarlightSalvo.ProcKey).Last(), 1e-6);
    }

    [Fact]
    public void Erupts_25_Percent_Roll_Rises_With_Every_Salvo_And_Only_A_Barrage_Salvo_Erupts()
    {
        var fight = StepFights.Elarion(enemies: 3);
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? true
            : key == LunarlightSalvo.UntaggedEruptProcKey || key == LunarlightSalvo.EruptProcKey ? false
            : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 3, on: fight.Enemy);

        fight.Cast<FocusedShot>();
        fight.Cast<FocusedShot>();
        fight.Cast<HeartseekerBarrage>();

        double[] untagged = [1 - 0.9042456, 1 - Math.Pow(0.9042456, 2)];
        Assert.Equal(untagged, procs.ChancesOf(LunarlightSalvo.UntaggedEruptProcKey), (one, other) => Math.Abs(one - other) < 1e-6);
        Assert.Equal(1 - Math.Pow(0.9042456, 3), procs.ChancesOf(LunarlightSalvo.EruptProcKey).First(), 1e-6);
        Assert.Empty(fight.Damage(LunarlightSalvo.EruptName));
    }

    [Fact]
    public void A_Successful_Roll_Of_Another_Salvo_Starts_The_Miss_Count_Again_With_No_Erupt()
    {
        var fight = StepFights.Elarion(enemies: 3);
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey || key == LunarlightSalvo.UntaggedEruptProcKey ? true
            : key == LunarlightSalvo.EruptProcKey ? false
            : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 2, on: fight.Enemy);

        fight.Cast<FocusedShot>();
        Assert.Empty(fight.Damage(LunarlightSalvo.EruptName));
        fight.Cast<HeartseekerBarrage>();

        Assert.Equal(1 - 0.9042456, procs.ChancesOf(LunarlightSalvo.EruptProcKey).First(), 1e-6);
        Assert.Empty(fight.Damage(LunarlightSalvo.EruptName));
    }

    [Fact]
    public void Erupts_Miss_Count_Starts_Again_With_Each_Fight()
    {
        var fight = StepFights.Elarion(enemies: 3);
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? true : key == LunarlightSalvo.UntaggedEruptProcKey ? false : null);
        fight.Apply(LunarlightMark.Debuff, on: fight.Enemy);
        fight.Cast<FocusedShot>();

        fight.Hero.BeginFight(fight.Hero.SimContext!);
        fight.Apply(LunarlightMark.Debuff, on: fight.Enemy);
        fight.Cast<FocusedShot>();

        Assert.Equal(1 - 0.9042456, procs.ChancesOf(LunarlightSalvo.UntaggedEruptProcKey).Last(), 1e-6);
    }

    [Fact]
    public void Shoot_Never_Calls_Down_A_Salvo()
    {
        var fight = StepFights.Elarion();
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? true : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 1, on: fight.Enemy);

        fight.Cast<Shoot>();

        using var check = new Checks(fight);
        check.Equal(1, fight.Damage<Shoot>().Count);
        check.Equal(0, procs.ChancesOf(LunarlightSalvo.ProcKey).Count);
        check.Equal(0, fight.Damage("Lunarlight Salvo").Count);
    }

    [Fact]
    public void A_Hit_On_An_Unmarked_Enemy_Never_Calls_Down_A_Salvo()
    {
        var fight = StepFights.Elarion();
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? true : null);

        fight.Cast<FocusedShot>();

        using var check = new Checks(fight);
        check.Equal(0, procs.ChancesOf(LunarlightSalvo.ProcKey).Count);
        check.Equal(0, fight.Damage("Lunarlight Salvo").Count);

        fight.Apply(LunarlightMark.Debuff, stacks: 1, on: fight.Enemy);
        fight.Cast<FocusedShot>();
        check.Equal(1, fight.Damage("Lunarlight Salvo").Count);
    }

    [Fact]
    public void Each_Salvo_Takes_One_Stack_Of_The_Mark()
    {
        var fight = StepFights.Elarion();
        fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? true : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 3, on: fight.Enemy);

        fight.Cast<FocusedShot>();

        using var check = new Checks(fight);
        check.Equal(1, fight.Damage("Lunarlight Salvo").Count);
        check.Equal(2, fight.Stacks(LunarlightMark.Debuff, on: fight.Enemy));
    }

    [Fact]
    public void A_Salvo_Does_Not_Call_Down_Another_Salvo()
    {
        var fight = StepFights.Elarion();
        var procs = fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? true : null);
        fight.Apply(LunarlightMark.Debuff, stacks: 3, on: fight.Enemy);

        fight.Cast<FocusedShot>();

        using var check = new Checks(fight);
        check.Equal(1, procs.ChancesOf(LunarlightSalvo.ProcKey).Count);
        check.Equal(1, fight.Damage("Lunarlight Salvo").Count);
    }

    [Fact]
    public void A_Celestial_Shot_Using_Celestial_Impetus_Marks_After_Its_Damage_And_Calls_No_Salvo_On_Those_Marks()
    {
        var fight = StepFights.Elarion();
        fight.ForceProcs(key => key == LunarlightSalvo.ProcKey ? true : null);
        fight.Apply(CelestialShot.Impetus);

        fight.Cast<CelestialShot>();

        using var check = new Checks(fight);
        check.Equal(0, fight.Damage("Lunarlight Salvo").Count);
        check.Equal(3, fight.Stacks(LunarlightMark.Debuff, on: fight.Enemy));
    }

    [Fact]
    public void A_Celestial_Shot_Can_Call_Down_A_Salvo_On_The_Marks_Its_Spirit_Refund_Applies()
    {
        var fight = StepFights.Elarion(spirit: 0.2);
        fight.ForceProcs(key => key == Hero.SpiritRefundProc || key == LunarlightSalvo.ProcKey ? true : null);

        fight.Cast<CelestialShot>();

        using var check = new Checks(fight);
        check.Equal(1, fight.Damage("Lunarlight Salvo").Count);
        check.Equal(4, fight.Stacks(LunarlightMark.Debuff, on: fight.Enemy));
    }
}
