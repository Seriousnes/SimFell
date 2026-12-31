using FellowshipSim.Core.Customization.Sigils;
using FellowshipSim.Core.Customization.WeaponAbilities;

namespace FellowshipSim.Tests.Functional;

public class SigilInspiredAllegiance
{
    [Theory]
    [InlineData("Rime", "Frost Bolt", 1, 6)]
    [InlineData("Rime", "Frost Bolt", 2, 10)]
    [InlineData("Rime", "Frost Bolt", 3, 13)]
    [InlineData("Rime", "Frost Bolt", 4, 17)]
    public void Inspired_Allegiance_Gives_Haste_Rating_For_8_Seconds(string hero, string ability, int rank, double rating)
    {
        var fight = StepFights.Of(hero, augmentations: [new(InspiredAllegiance.SigilId, rank)]);
        fight.ForceProcs(key => key == InspiredAllegiance.ProcKey ? true : null);

        fight.Cast(ability);
        var start = fight.CompletedAt(ability);

        using var check = new Checks(fight);
        check.Equal(rating * 0.0016, fight.Haste());
        fight.WaitUntil(start + 8 - 0.1);
        check.True(fight.Has(InspiredAllegiance.Buff));
        fight.WaitUntil(start + 8 + 0.1);
        check.False(fight.Has(InspiredAllegiance.Buff));
    }

    [Theory]
    [InlineData("Rime", "Frost Bolt", IciclesOfAnzhyr.AbilityId, "Icicles of An'zhyr", 40.0, 1, 1.5)]
    [InlineData("Rime", "Frost Bolt", IciclesOfAnzhyr.AbilityId, "Icicles of An'zhyr", 40.0, 2, 4.0)]
    [InlineData("Rime", "Frost Bolt", IciclesOfAnzhyr.AbilityId, "Icicles of An'zhyr", 40.0, 3, 6.0)]
    [InlineData("Rime", "Frost Bolt", IciclesOfAnzhyr.AbilityId, "Icicles of An'zhyr", 40.0, 4, 8.0)]
    public void Inspired_Allegiance_Shortens_The_Weapon_Abilitys_Cooldown(string hero, string ability, int weaponId, string weapon,
        double cooldown, int rank, double seconds)
    {
        var fight = StepFights.Of(hero, weaponAbilityId: weaponId, augmentations: [new(InspiredAllegiance.SigilId, rank)]);
        var armed = false;
        fight.ForceProcs(key => key == InspiredAllegiance.ProcKey ? armed : null);
        fight.FillResources();

        fight.Cast(weapon);
        armed = true;
        fight.Cast(ability);
        var end = fight.CompletedAt(weapon) + cooldown - seconds;

        fight.WaitUntil(end - 0.1);
        Assert.False(fight.IsReady(weapon));
        fight.WaitUntil(end + 0.1);
        Assert.True(fight.IsReady(weapon));
    }

    [Theory]
    [InlineData("Flight of the Navir", true)]
    [InlineData("Frost Bolt", true)]
    [InlineData("Ice Blitz", false)]
    [InlineData("Frost Ward", false)]
    public void Inspired_Allegiance_Rolls_On_Abilities_With_The_Codexs_AbilityType_Skill_Offensive_Tag(string ability, bool rolls)
    {
        var fight = StepFights.Of("Rime", augmentations: [new(InspiredAllegiance.SigilId, 4)]);
        fight.ForceProcs(key => key == InspiredAllegiance.ProcKey ? true : null);
        fight.FillResources();

        fight.Cast(ability);

        Assert.Equal(rolls, fight.Has(InspiredAllegiance.Buff));
    }
}
