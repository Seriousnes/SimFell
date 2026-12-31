using FellowshipSim.Core.Domain;

namespace FellowshipSim.Tests;

public class AeonaRelayTests
{
    private const int Relays = 4000;

    private static Dictionary<PartyMember, int> Healed(AeonaTalentFight fight)
    {
        var healed = fight.Ctx.Party.ToDictionary(member => member, _ => 0);
        fight.Hero.OnHealingDone += (_, _, member, _) => healed[member]++;
        for (var relay = 0; relay < Relays; relay++) fight.Hero.Relay(fight.Ctx, fight.Hero.TimeShard, 1);
        return healed;
    }

    [Fact]
    public void RemainingHealthActorSet_With_PreRandomizePool_Gives_Each_Of_4_Tied_Members_A_Quarter_Of_The_Relays()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();

        Assert.All(Healed(fight).Values, count => Assert.InRange(count, 0.22 * Relays, 0.28 * Relays));
    }

    [Fact]
    public void RemainingHealthActorSet_Picks_Among_The_Tied_Lowest_Members_Alone()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();
        foreach (var member in new[] { fight.Ctx.Party[1], fight.Ctx.Party[3] })
        {
            fight.Ctx.Kill(member);
        }

        var healed = Healed(fight);

        Assert.Equal(0, healed[fight.Ctx.Party[1]]);
        Assert.Equal(0, healed[fight.Ctx.Party[3]]);
        Assert.InRange(healed[fight.Ctx.Party[0]], 0.46 * Relays, 0.54 * Relays);
        Assert.InRange(healed[fight.Ctx.Party[2]], 0.46 * Relays, 0.54 * Relays);
    }

    [Fact]
    public void RemainingHealthActorSet_Has_No_Draw_For_One_Lowest_Member()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();
        var least = fight.Ctx.Party[2];
        least.Health.Set(0.1 * least.Health.Max, fight.Ctx);

        Assert.Equal(Relays, Healed(fight)[least]);
    }
}
