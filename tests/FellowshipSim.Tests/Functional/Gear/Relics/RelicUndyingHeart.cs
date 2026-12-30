using FellowshipSim.Core.Customization.RelicPassives;

namespace FellowshipSim.Tests.Functional;

public class RelicUndyingHeart
{
    [Theory]
    [InlineData("Rime", "Frost Bolt")]
    public void Undying_Heart_Gives_25_Percent_Haste_For_20_Seconds(string hero, string ability)
    {
        var fight = StepFights.Of(hero, relics: [UndyingHeart.RelicItemId]);
        fight.ForceProcs(key => key == UndyingHeart.ProcKey ? true : null);
        fight.FillResources();

        fight.Cast(ability);
        var start = fight.CompletedAt(ability);

        using var check = new Checks(fight);
        check.Equal(0.25, fight.Haste());
        fight.WaitUntil(start + 20 - 0.1);
        check.True(fight.Has(UndyingHeart.Buff));
        fight.WaitUntil(start + 20 + 0.1);
        check.False(fight.Has(UndyingHeart.Buff));
    }

    [Theory]
    [InlineData("Frost Bolt", true)]
    [InlineData("Ice Blitz", true)]
    [InlineData("Frost Ward", false)]
    [InlineData("Ice Dash", false)]
    [InlineData("Brain Freeze", false)]
    [InlineData("Revive", false)]
    public void Undying_Heart_Rolls_On_The_Skills_Of_Its_Graphs_Tag_Query(string ability, bool rolls)
    {
        var fight = StepFights.Of("Rime", relics: [UndyingHeart.RelicItemId]);
        var procs = fight.ForceProcs(key => key == UndyingHeart.ProcKey ? false : null);
        fight.FillResources();

        fight.Cast(ability);

        Assert.Equal(rolls ? 1 : 0, procs.ChancesOf(UndyingHeart.ProcKey).Count);
    }

    [Fact]
    public void Undying_Heart_Rolls_Again_5_Seconds_After_A_Proc()
    {
        var fight = StepFights.Of("Rime", relics: [UndyingHeart.RelicItemId]);
        var procs = fight.ForceProcs(key => key == UndyingHeart.ProcKey ? true : null);

        fight.Cast("Frost Bolt");
        var proc = fight.CompletedAt("Frost Bolt");
        fight.Cast("Frost Bolt");
        Assert.Single(procs.ChancesOf(UndyingHeart.ProcKey));

        fight.WaitUntil(proc + 5 + 0.1);
        fight.Cast("Frost Bolt");
        Assert.Equal(2, procs.ChancesOf(UndyingHeart.ProcKey).Count);
    }
}
