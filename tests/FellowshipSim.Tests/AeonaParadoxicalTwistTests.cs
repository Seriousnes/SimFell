using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Aeona.Abilities;
using FellowshipSim.Core.Heroes.Aeona.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class AeonaParadoxicalTwistTests
{
    private const double Bolt = 1.91 * 1.1;

    private static AeonaTalentFight Fight()
    {
        var fight = new AeonaTalentFight([ParadoxicalTwist.TalentId]);
        fight.Forced[TemporalBarrage.ChronaCritKey] = false;
        fight.Forced[Hero.SpiritRefundProc] = false;
        return fight;
    }

    [Fact]
    public void Ability_1926_Strikes_The_Same_2_Additional_Enemies_For_Its_Whole_Channel_With_1_Chrona_Each()
    {
        var fight = Fight();
        var second = fight.PlainHits(TemporalBarrage.AbilityId, fight.AddEnemy(2));
        var leaving = fight.AddEnemy(3);
        var third = fight.PlainHits(TemporalBarrage.AbilityId, leaving);
        var fourth = fight.PlainHits(TemporalBarrage.AbilityId, fight.AddEnemy(4));
        var primary = fight.PlainHits(TemporalBarrage.AbilityId, fight.Enemy);
        fight.Hero.FleetingHour.Execute(fight.Ctx, fight.Enemy);

        fight.Ctx.BeginCast(fight.Hero, fight.Hero.TemporalBarrage, fight.Enemy);
        fight.RunTo(0.1);
        fight.Ctx.RemoveEnemy(leaving, defeated: true, died: true);
        fight.RunTo(3.0);

        Assert.Equal(5, primary.Count);
        Assert.All(primary, hit => Assert.Equal(1.8 * Bolt * fight.Intellect, hit, 6));
        Assert.Equal(5, second.Count);
        Assert.All(second, hit => Assert.Equal(0.5 * Bolt * fight.Intellect, hit, 6));
        Assert.Single(third);
        Assert.Empty(fourth);
        Assert.Equal(5 * (4 + 2), fight.Hero.ChronaHeld, 6);
    }

    [Theory]
    [InlineData(true, 1.8)]
    [InlineData(false, 1.0)]
    public void Ability_1926_Reads_The_Proc_Once_At_Its_Activation(bool activeAtActivation, double multiplier)
    {
        var fight = Fight();
        var hits = fight.PlainHits(TemporalBarrage.AbilityId);
        if (activeAtActivation) fight.Hero.Auras.Apply(FleetingHour.Buff, fight.Now);

        fight.Ctx.BeginCast(fight.Hero, fight.Hero.TemporalBarrage, fight.Enemy);
        fight.RunTo(0.1);
        if (activeAtActivation) fight.Hero.Auras.Remove(FleetingHour.Buff, fight.Now);
        else fight.Hero.Auras.Apply(FleetingHour.Buff, fight.Now);
        fight.RunTo(3.0);

        Assert.Equal(5, hits.Count);
        Assert.All(hits, hit => Assert.Equal(multiplier * Bolt * fight.Intellect, hit, 6));
    }

    [Fact]
    public void Ability_1926_Cleanses_3_Percent_Of_The_Healed_Members_Maximum_Health_A_Bolt()
    {
        var fight = Fight();
        var member = fight.Ctx.Party[1];
        var full = member.Health.Max;
        fight.Stagger(member, 0.5 * full);
        var held = fight.Hero.DeferredFate.StaggerOf(member);
        fight.Hero.FleetingHour.Execute(fight.Ctx, fight.Enemy);

        fight.Ctx.BeginCast(fight.Hero, fight.Hero.TemporalBarrage, fight.Enemy, member: member);
        fight.RunTo(2.5);

        Assert.Equal(held - 5 * 0.03 * full, fight.Hero.DeferredFate.StaggerOf(member), 6);
    }
}
