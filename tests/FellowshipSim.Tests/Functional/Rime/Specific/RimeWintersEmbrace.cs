using FellowshipSim.Core.Heroes.Rime.Abilities;

namespace FellowshipSim.Tests.Functional;

public class RimeWintersEmbrace
{
    [Theory]
    [InlineData("Frost Bolt", 3.4, true)]
    [InlineData("Frost Bolt", 3.6, false)]
    public void A_Cast_Is_Buffed_When_It_Ends_Inside_The_Window(string ability, double castAt, bool buffed)
    {
        var plainScenario = StepFights.Rime().WithoutDamageSpread();
        plainScenario.RimeOf().WinterOrbs = 2;

        plainScenario.Cast(ability);
        plainScenario.Wait(4.0);
        var plainDamage = plainScenario.Damage(ability).First().Value;

        var embraceScenario = StepFights.Rime().WithoutDamageSpread();
        embraceScenario.RimeOf().WinterOrbs = 2;

        embraceScenario.Cast<BurstingIce>();
        embraceScenario.WaitUntil(castAt);

        embraceScenario.Cast(ability);
        embraceScenario.Wait(4.0);
        var embraceDamage = embraceScenario.Damage(ability).First().Value;

        AssertRatio(buffed ? 1.2 : 1.0, embraceDamage / plainDamage);
    }

    [Fact]
    public void An_Ice_Comet_Cast_Inside_The_Window_Is_Buffed_Though_It_Lands_After()
    {
        var plainScenario = StepFights.Rime().WithoutDamageSpread();
        plainScenario.RimeOf().WinterOrbs = 2;

        plainScenario.Cast<IceComet>();
        plainScenario.Wait(4.0);
        var plainCometDamage = plainScenario.Damage<IceComet>().Single().Value;

        var embraceScenario = StepFights.Rime().WithoutDamageSpread();
        embraceScenario.RimeOf().WinterOrbs = 2;

        embraceScenario.Cast<BurstingIce>();
        embraceScenario.WaitUntil(4.8);

        embraceScenario.Cast<IceComet>();
        embraceScenario.Wait(4.0);
        var comet = embraceScenario.Damage<IceComet>().Single();
        var windowEnd = embraceScenario.AurasRemoved(BurstingIce.WintersEmbrace).Single().Time;

        using var check = new Checks(embraceScenario);
        check.True(comet.Time > windowEnd, "the comet lands after the window");
        check.Ratio(1.2, comet.Value / plainCometDamage);
    }

    [Theory]
    [InlineData(4.0, 3)]
    public void Freezing_Torrent_Ticks_Are_Buffed_While_The_Window_Is_Up(double castAt, int buffedTicks)
    {
        var plainScenario = StepFights.Rime().WithoutDamageSpread();

        plainScenario.Cast<FreezingTorrent>();
        var plainTickDamage = plainScenario.Damage<FreezingTorrent>().First().Value;

        var embraceScenario = StepFights.Rime().WithoutDamageSpread();

        embraceScenario.Cast<BurstingIce>();
        embraceScenario.WaitUntil(castAt);

        embraceScenario.Cast<FreezingTorrent>();
        var ticks = embraceScenario.Damage<FreezingTorrent>();

        using var check = new Checks(embraceScenario);
        check.Equal(6, ticks.Count, what: "ticks");
        for (var i = 0; i < ticks.Count; i++)
            check.Ratio(i < buffedTicks ? 1.2 : 1.0, ticks[i].Value / plainTickDamage, what: $"tick {i + 1}");
    }

    [Theory]
    [InlineData(0.45, 3)]
    [InlineData(0.50, 4)]
    public void Instant_Casts_Are_Buffed_While_They_Fit_In_The_Window(double haste, int buffedCasts)
    {
        var plainScenario = StepFights.Rime(haste: haste).WithoutDamageSpread();
        plainScenario.RimeOf().WinterOrbs = 2;

        plainScenario.Cast<IceComet>();
        plainScenario.Cast<ColdSnap>();
        plainScenario.Wait(4.0);
        var plainCometDamage = plainScenario.Damage<IceComet>().Single().Value;
        var plainSnapDamage = plainScenario.Damage<ColdSnap>().Single().Value;

        var embraceScenario = StepFights.Rime(haste: haste).WithoutDamageSpread();
        embraceScenario.RimeOf().WinterOrbs = 4;

        embraceScenario.Cast<BurstingIce>();

        embraceScenario.Cast<IceComet>();
        embraceScenario.Cast<IceComet>();
        embraceScenario.Cast<ColdSnap>();
        embraceScenario.Cast<ColdSnap>();
        embraceScenario.Cast<IceComet>();
        embraceScenario.Wait(4.0);
        var comets = embraceScenario.Damage<IceComet>();
        var snaps = embraceScenario.Damage<ColdSnap>();
        double[] ratios =
        [
            comets[0].Value / plainCometDamage,
            comets[1].Value / plainCometDamage,
            snaps[0].Value / plainSnapDamage,
            snaps[1].Value / plainSnapDamage,
            comets[2].Value / plainCometDamage,
        ];

        using var check = new Checks(embraceScenario);
        for (var cast = 0; cast < ratios.Length; cast++)
            check.Ratio(cast < buffedCasts ? 1.2 : 1.0, ratios[cast], what: $"cast {cast + 1}");
    }
}
