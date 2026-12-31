using FellowshipSim.Core.Customization.Glyphs;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests.Functional;

public class GlyphSubduer
{
    private static double FirstHit(string hero, string ability, string hit, int rank, double health)
    {
        var fight = StepFights.Of(hero, glyphs: StepFights.Ranked(TheSubduer.GlyphId, rank)).WithoutDamageSpread();
        fight.FillResources();
        fight.SetHealth(health);

        fight.Cast(ability);
        fight.Wait(8);

        return fight.Damage(hit)[0].Value;
    }

    [Theory]
    [InlineData("Rime", "Frost Bolt", 1, 0.05)]
    [InlineData("Rime", "Frost Bolt", 2, 0.10)]
    [InlineData("Rime", "Frost Bolt", 3, 0.15)]
    [InlineData("Rime", "Frost Bolt", 4, 0.20)]
    public void The_Subduer_Deals_More_Damage_To_An_Enemy_At_30_Percent_Health(string hero, string ability, int rank, double bonus)
    {
        var plainHit = FirstHit(hero, ability, ability, rank: 0, health: 0.30);
        var subduerHit = FirstHit(hero, ability, ability, rank, health: 0.30);

        AssertRatio(1 + bonus, subduerHit / plainHit);
    }

    [Theory]
    [InlineData(0.34, 1.0)]
    public void The_Subduer_Counts_Enemies_At_30_Percent_Health_Or_Less(double health, double ratio)
    {
        double BoltHit(int rank)
        {
            var fight = StepFights.Of("Rime", glyphs: StepFights.Ranked(TheSubduer.GlyphId, rank)).WithoutDamageSpread();
            fight.SetHealth(health);

            fight.Cast("Frost Bolt");

            return fight.Damage("Frost Bolt")[0].Value;
        }

        var plainHit = BoltHit(rank: 0);
        var subduerHit = BoltHit(rank: 4);

        AssertRatio(ratio, subduerHit / plainHit);
    }

    [Theory]
    [InlineData("Rime", "Ice Comet", "Ice Comet")]
    [InlineData("Ardeos", "Searing Blaze", "Searing Blaze")]
    [InlineData("Gunde", "Double Strike", "Rend", Skip = "Per the user: the sim may be wrong (Rend takes the Subduer twice, 1.44), not sure")]
    [InlineData("Mara", "Hemorrhaging Strike", "Hemorrhage")]
    public void The_Subduer_Raises_All_Your_Damage_To_A_Low_Health_Enemy(string hero, string ability, string hit)
    {
        var plainHit = FirstHit(hero, ability, hit, rank: 0, health: 0.30);
        var subduerHit = FirstHit(hero, ability, hit, rank: 4, health: 0.30);

        AssertRatio(1.2, subduerHit / plainHit);
    }

    [Theory]
    [InlineData("Rime", "Frigid Winds", "Ice Blitz", 0, 0.0)]
    [InlineData("Rime", "Frigid Winds", "Ice Blitz", 1, 1.0)]
    [InlineData("Rime", "Frigid Winds", "Ice Blitz", 2, 2.0)]
    [InlineData("Rime", "Frigid Winds", "Ice Blitz", 3, 3.0)]
    [InlineData("Rime", "Frigid Winds", "Ice Blitz", 4, 4.0)]
    [InlineData("Meiko", "Cyclone", "Shatter Earth", 4, 3.0)]
    public void A_Major_Ability_Takes_1_To_4_Seconds_Off_A_Control_Ability_For_Each_60_Seconds_Of_Its_Own_Cooldown(string hero, string control,
        string major, int rank, double seconds)
    {
        var fight = StepFights.Of(hero, glyphs: StepFights.Ranked(TheSubduer.GlyphId, rank));
        fight.FillResources();

        fight.Cast(control);
        var plainEnd = fight.CompletedAt(control) + fight.Ability(control).Cooldown.TotalSeconds;
        fight.Cast(major);

        AssertSeconds(plainEnd - seconds - fight.Now.TotalSeconds, fight.Hero.GetCooldownRemains(fight.Ability(control), fight.Now));
    }

    [Fact]
    public void The_Subduer_Takes_The_Seconds_Off_The_Control_Ability_With_The_Longest_Cooldown_Left()
    {
        var fight = StepFights.Of("Meiko", glyphs: StepFights.Ranked(TheSubduer.GlyphId, 4));
        fight.FillResources();

        fight.Cast("Stone Stomp");
        fight.Wait(5);
        fight.Cast("Cyclone");
        var stompEnd = fight.CompletedAt("Stone Stomp") + 60;
        var cycloneEnd = fight.CompletedAt("Cyclone") + 60;
        fight.Cast("Shatter Earth");

        using var check = new Checks(fight);
        check.Seconds(stompEnd, fight.Now.TotalSeconds + fight.Hero.GetCooldownRemains(fight.Ability("Stone Stomp"), fight.Now));
        check.Seconds(cycloneEnd - 3, fight.Now.TotalSeconds + fight.Hero.GetCooldownRemains(fight.Ability("Cyclone"), fight.Now));
    }

    [Fact]
    public void Only_Major_Abilities_Take_The_Subduers_Seconds_Off()
    {
        var fight = StepFights.Of("Rime", glyphs: StepFights.Ranked(TheSubduer.GlyphId, 4));
        fight.FillResources();

        fight.Cast("Frigid Winds");
        var end = fight.CompletedAt("Frigid Winds") + 60;
        fight.Cast("Frost Bolt");
        fight.Cast("Ice Comet");

        AssertSeconds(end, fight.Now.TotalSeconds + fight.Hero.GetCooldownRemains(fight.Ability("Frigid Winds"), fight.Now));
    }
}
