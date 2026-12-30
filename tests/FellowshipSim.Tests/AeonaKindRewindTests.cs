using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Aeona.Abilities;
using FellowshipSim.Core.Heroes.Aeona.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class AeonaKindRewindTests
{
    [Fact]
    public void Kind_Rewinds_2_Seconds_Come_At_The_End_Of_Ability_1889s_Cast_Before_Its_Damage()
    {
        var fight = new AeonaTalentFight([KindRewind.TalentId]);
        var hero = fight.Hero;
        var ctx = fight.Ctx;
        hero.TemporalBarrage.TriggerCooldown(ctx);
        hero.EchoesOfRuin.Splinters.Apply(ctx, fight.Enemy);
        var before = hero.GetCooldownRemains(hero.TemporalBarrage, fight.Now);
        var atHit = new List<double>();
        hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId == TimeShard.AbilityId) atHit.Add(hero.GetCooldownRemains(hero.TemporalBarrage, fight.Now));
        };

        hero.TimeShard.Execute(ctx, fight.Enemy);

        Assert.Equal(before - 2.0, Assert.Single(atHit), 6);
        Assert.Equal(before - 2.0, hero.GetCooldownRemains(hero.TemporalBarrage, fight.Now), 6);
    }
}
