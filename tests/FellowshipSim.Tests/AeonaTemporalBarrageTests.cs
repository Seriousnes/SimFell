using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Aeona.Abilities;
using FellowshipSim.Core.Heroes.Aeona.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class AeonaTemporalBarrageTests
{
    [Fact]
    public void Ability_1926_Reads_Intellect_Once_At_The_Start_Of_Its_Channel()
    {
        var fight = new AeonaTalentFight();
        var member = fight.Ctx.Party[1];
        var intellect = fight.Intellect;
        var hits = fight.PlainHits(TemporalBarrage.AbilityId);
        var heals = new List<double>();
        fight.Hero.OnHealingDone += (done, _, healed, _) => { if (healed == member) heals.Add(done.Raw); };

        fight.Ctx.BeginCast(fight.Hero, fight.Hero.TemporalBarrage, fight.Enemy);
        fight.RunTo(0.1);
        fight.Change(StatType.PrimaryAttributeMultiplier, 1.0);
        Assert.Equal(2 * intellect, fight.Intellect, 6);
        fight.RunTo(3.0);
        Assert.Equal(5, hits.Count);
        Assert.All(hits, hit => Assert.Equal(1.91 * 1.1 * intellect, hit, 6));

        heals.Clear();
        fight.RunTo(20);
        fight.Ctx.BeginCast(fight.Hero, fight.Hero.TemporalBarrage, fight.Enemy, member: member);
        fight.RunTo(20.1);
        fight.Change(StatType.PrimaryAttributeMultiplier, 0.0);
        fight.RunTo(23);
        Assert.Equal(5, heals.Count);
        Assert.All(heals, heal => Assert.Equal(5.22 * 2 * intellect, heal, 6));
    }

    [Fact]
    public void Temporal_Shift_Takes_0_3_Seconds_Off_Fleeting_Hour_For_Each_Tick_On_A_Member()
    {
        var fight = new AeonaTalentFight([TemporalShift.TalentId]);
        fight.Hero.FleetingHour.TriggerCooldown(fight.Ctx);
        var before = fight.Hero.GetCooldownRemains(fight.Hero.FleetingHour, fight.Now);

        fight.Ctx.BeginCast(fight.Hero, fight.Hero.TemporalBarrage, fight.Enemy, member: fight.Ctx.Party[1]);
        Assert.Equal(before - 0.3, fight.Hero.GetCooldownRemains(fight.Hero.FleetingHour, fight.Now), 6);
        fight.RunTo(3.0);

        Assert.Equal(before - 3.0 - 5 * 0.3, fight.Hero.GetCooldownRemains(fight.Hero.FleetingHour, fight.Now), 6);
    }
}
