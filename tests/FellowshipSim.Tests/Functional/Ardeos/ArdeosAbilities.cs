using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Ardeos;
using FellowshipSim.Core.Heroes.Ardeos.Abilities;
using FellowshipSim.Core.Heroes.Ardeos.Talents;

namespace FellowshipSim.Tests.Functional;

public class ArdeosAbilities
{

    [Theory]
    [InlineData(0.1, 0.2, 0.0)]
    [InlineData(0.2, 0.0, 100.0)]
    public void Detonate_Scales_With_Haste_Expertise_And_Main_Stat(double haste, double expertise, double mainStat)
    {
        List<StepEvent> DetonateHits(double haste = 0, double expertise = 0, double mainStat = 0)
        {
            var fight = StepFights.Ardeos(haste: haste, expertise: expertise, mainStat: mainStat).WithoutDamageSpread();

            fight.Cast<SearingBlaze>();
            fight.Set(Ardeos.Cinders, 100);

            fight.Cast<Detonate>();
            fight.Wait(2);

            return fight.Damage<Detonate>();
        }

        var plainHit = DetonateHits()[0].Value;
        var statsHits = DetonateHits(haste, expertise, mainStat);
        var expected = (1 + haste) * (1 + expertise) * (StatBlock.BasePrimaryStat + mainStat) / StatBlock.BasePrimaryStat;

        using var check = new Checks();
        check.Equal(3, statsHits.Count);
        foreach (var hit in statsHits) check.Ratio(expected, hit.Value / plainHit, what: $"hit at {hit.Time.TotalSeconds:F3}s");
    }

    [Fact]
    public void Detonate_Hits_Each_Enemy_With_An_Effect_3_Times_And_No_Other()
    {
        var fight = StepFights.Ardeos(enemies: 5);

        fight.Cast<SearingBlaze>(target: fight.Enemies()[1]);
        fight.Cast<SearingBlaze>(target: fight.Enemies()[2]);
        fight.Set(Ardeos.Cinders, 100);

        fight.Cast<Detonate>(target: fight.Enemies()[0]);
        fight.Wait(2);

        using var check = new Checks(fight);
        check.Equal(6, fight.Damage<Detonate>().Count);
        check.Equal(3, fight.Damage<Detonate>().Count(hit => hit.Target == fight.Enemies()[1].Name));
        check.Equal(3, fight.Damage<Detonate>().Count(hit => hit.Target == fight.Enemies()[2].Name));
    }

    [Fact]
    public void Detonate_Hits_The_First_Enemy_After_0_5_Seconds_And_Each_Next_Enemy_0_4_Seconds_Later()
    {
        var fight = StepFights.Ardeos(enemies: 3);
        foreach (var enemy in fight.Enemies()) fight.Cast<SearingBlaze>(target: enemy);
        fight.Set(Ardeos.Cinders, 100);

        fight.Cast<Detonate>();
        var cast = fight.CompletedAt("Detonate");
        fight.Wait(3);

        using var check = new Checks(fight);
        for (var i = 0; i < 3; i++)
        {
            var hits = fight.Damage<Detonate>().Where(hit => hit.Target == fight.Enemies()[i].Name).ToList();
            check.Equal(3, hits.Count);
            for (var hit = 0; hit < hits.Count; hit++) check.Seconds(cast + 0.5 + 0.4 * i + 0.3 * hit, hits[hit].Time.TotalSeconds, what: $"hit {hit + 1} on enemy {i + 1}");
        }
    }

    [Fact]
    public void Wildfire_Raises_Detonate_Damage_By_30_Percent()
    {
        List<StepEvent> DetonateHits(bool wildfire)
        {
            var fight = StepFights.Ardeos().WithoutDamageSpread();

            fight.Cast<SearingBlaze>();
            fight.Set(Ardeos.Cinders, 100);
            if (wildfire) fight.Cast<Wildfire>();

            fight.Cast<Detonate>();
            fight.Wait(2);

            return fight.Damage<Detonate>();
        }

        var plainHit = DetonateHits(wildfire: false)[0].Value;
        var wildfireHits = DetonateHits(wildfire: true);

        using var check = new Checks();
        check.Equal(3, wildfireHits.Count);
        foreach (var hit in wildfireHits) check.Ratio(1.3, hit.Value / plainHit, what: $"hit at {hit.Time.TotalSeconds:F3}s");
    }

    [Fact]
    public void Searing_Blaze_Tick_Deals_4_Percent_More_For_Its_One_Stack()
    {
        var fight = StepFights.Ardeos().WithoutDamageSpread();

        fight.Cast<SearingBlaze>();
        fight.Cast<EngulfingFlames>();
        fight.Wait(4);

        AssertRatio(0.64695 * 1.04 / 1.8886, fight.Ticks(1820)[0].Value / fight.Ticks(2325)[0].Value);
    }

    [Theory]
    [InlineData("Engulfing Flames", 9.0)]
    public void Incinerate_Never_Extends_An_Effect_Past_Its_Full_Duration(string effect, double duration)
    {
        var fight = StepFights.Ardeos();
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast(effect);

        fight.Cast<Incinerate>();
        var lastHit = fight.DirectHits<Incinerate>().Last().Time.TotalSeconds;
        var end = lastHit + duration;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.HasDebuff(effect));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.HasDebuff(effect));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.2)]
    [InlineData(0.4)]
    public void Incinerates_Partial_Last_Hit_Deals_Full_Damage(double haste)
    {
        var fight = StepFights.Ardeos(haste: haste).WithoutDamageSpread();
        fight.Set(Hero.SpiritPoints, 100);

        fight.Cast<Incinerate>();

        var hits = fight.DirectHits<Incinerate>();

        using var check = new Checks(fight);
        foreach (var hit in hits) check.Ratio(1.0, hit.Value / hits[0].Value, what: $"hit at {hit.Time.TotalSeconds:F3}s");
    }

    [Theory]
    [InlineData(5, 1.0)]
    [InlineData(8, 5.0 / 8)]
    public void Fire_Ball_Falls_Off_By_The_Enemies_At_Its_Cast(int enemies, double shareSquared)
    {
        double BallHit(int count)
        {
            var fight = StepFights.Ardeos(enemies: count).WithoutDamageSpread();

            fight.Cast<FireBall>(target: fight.Enemies()[0]);
            if (count > 1) fight.Defeat(fight.Enemies()[^1]);
            fight.Wait(1.0);

            return fight.DirectHits<FireBall>()[0].Value;
        }

        AssertRatio(Math.Sqrt(shareSquared), BallHit(enemies) / BallHit(1));
    }
}
