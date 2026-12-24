using FellowshipSim.Core.Customization.WeaponAbilities;

namespace FellowshipSim.Tests.Functional;

public class WeaponCooldowns
{
    [Theory]
    [InlineData("Rime", Chronoshift.AbilityId, "Chronoshift", 180.0)]
    [InlineData("Rime", IciclesOfAnzhyr.AbilityId, "Icicles of An'zhyr", 40.0)]
    [InlineData("Rime", VoidbringersTouch.AbilityId, "Voidbringer's Touch", 90.0)]
    [InlineData("Rime", NaturesFury.AbilityId, "Nature's Fury", 60.0)]
    [InlineData("Gunde", FatedStrike.AbilityId, "Fated Strike", 60.0)]
    [InlineData("Gunde", SahrilsWrath.AbilityId, "Sahril's Wrath", 120.0)]
    public void A_Weapon_Abilitys_Cooldown_Is_Not_Shortened_By_Haste_Or_Cooldown_Recovery(string hero, int weaponId, string weapon,
        double cooldown)
    {
        var fight = StepFights.Of(hero, haste: 0.5, weaponAbilityId: weaponId);

        fight.Cast(weapon);
        var end = fight.CompletedAt(weapon) + cooldown;

        fight.WaitUntil(end - 0.1);
        Assert.False(fight.IsReady(weapon));
        fight.WaitUntil(end + 0.1);
        Assert.True(fight.IsReady(weapon));
    }

    [Theory]
    [InlineData("Rime", IciclesOfAnzhyr.AbilityId, "Icicles of An'zhyr", "Ice Comet")]
    [InlineData("Rime", VoidbringersTouch.AbilityId, "Voidbringer's Touch", "Ice Comet")]
    [InlineData("Gunde", SahrilsWrath.AbilityId, "Sahril's Wrath", "Double Strike")]
    public void A_Weapon_Ability_Can_Be_Cast_During_The_Global_Cooldown(string hero, int weaponId, string weapon, string instant)
    {
        var fight = StepFights.Of(hero, weaponAbilityId: weaponId);
        fight.FillResources();

        fight.StartCast(fight.Ability(instant));

        using var check = new Checks(fight);
        check.False(fight.IsFree);
        check.True(fight.TryCast(weapon).Succeeded);
    }
}
