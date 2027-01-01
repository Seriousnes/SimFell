using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Aeona.Abilities;
using FellowshipSim.Core.Heroes.Aeona.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class AeonaEdgeOfRuinTests
{
    [Fact]
    public void Edge_Of_Ruins_Commit_Graph_Deals_0_562_Intellect_Times_8_Times_Haste()
    {
        var fight = new AeonaTalentFight([EdgeOfRuin.TalentId]);
        fight.Change(StatType.Haste, 0.25 - fight.Hero.GetHaste(fight.Now));
        fight.Hero.EchoesOfRuin.Splinters.Apply(fight.Ctx, fight.Enemy);
        var hits = fight.PlainHits(2060);

        fight.Hero.FleetingHour.Execute(fight.Ctx, fight.Enemy);

        Assert.Equal(8 * 1.25 * 0.562 * fight.Intellect * 1.1, Assert.Single(hits), 6);
    }

    [Fact]
    public void Edge_Of_Ruins_Commit_Graph_Deals_The_Root_Of_3_Over_The_Count_Beyond_3_Enemies()
    {
        var fight = new AeonaTalentFight([EdgeOfRuin.TalentId]);
        fight.Hero.EchoesOfRuin.Splinters.Apply(fight.Ctx, fight.Enemy);
        for (var id = 2; id <= 4; id++) fight.Hero.EchoesOfRuin.Splinters.Apply(fight.Ctx, fight.AddEnemy(id));
        fight.AddEnemy(5);
        var hits = fight.PlainHits(2060);

        fight.Hero.FleetingHour.Execute(fight.Ctx, fight.Enemy);

        var each = 8 * (1.0 + fight.Hero.GetHaste(fight.Now)) * 0.562 * fight.Intellect * 1.1 * Math.Sqrt(3.0 / 4.0);
        Assert.Equal(4, hits.Count);
        Assert.All(hits, hit => Assert.Equal(each, hit, 6));
    }

    [Fact]
    public void Effect_3152_Heals_The_Member_With_The_Least_Health_For_Its_Damage_Under_Ability_2060()
    {
        var fight = new AeonaTalentFight([EdgeOfRuin.TalentId]);
        var least = fight.Ctx.Party[2];
        fight.FillHealth();
        least.Health.Lose(0.9 * least.Health.Max, fight.Ctx);
        fight.Hero.EchoesOfRuin.Splinters.Apply(fight.Ctx, fight.Enemy);
        var dealt = 0.0;
        var healed = 0.0;
        fight.Hero.OnDamageDealt += (in DamageContext hit) => dealt += hit.Amount;
        fight.Hero.OnHealingDone += (done, ability, member, _) =>
        {
            Assert.Equal(2060, ability!.HealLogId);
            Assert.Same(least, member);
            healed += done.Raw;
        };

        fight.Hero.FleetingHour.Execute(fight.Ctx, fight.Enemy);

        Assert.True(dealt > 0);
        Assert.Equal(dealt, healed, 6);
    }
}
