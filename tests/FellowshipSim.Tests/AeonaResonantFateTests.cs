using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Aeona.Abilities;
using FellowshipSim.Core.Heroes.Aeona.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class AeonaResonantFateTests
{
    private static AeonaTalentFight Fight()
    {
        var fight = new AeonaTalentFight([ResonantFate.TalentId]);
        fight.FillHealth();
        return fight;
    }

    private static int Stacks(AeonaTalentFight fight) => fight.Hero.Auras.GetStacks(ResonantFate.Stacks, fight.Now);

    private static void Overheal(AeonaTalentFight fight, double stacks) =>
        fight.Hero.Relay(fight.Ctx, fight.Hero.TimeShard, stacks * 1.464 * fight.Hero.Stats.PrimaryStat);

    [Fact]
    public void The_Overheal_Graph_Starts_With_1_Stack_And_Keeps_The_Remainder_Of_1_464_Base_Intellect_A_Stack()
    {
        var fight = Fight();
        fight.Change(StatType.PrimaryAttributeMultiplier, 1.0);
        Assert.Equal(1, Stacks(fight));

        Overheal(fight, 1.5);
        Assert.Equal(1, Stacks(fight));
        Overheal(fight, 1.0);
        Assert.Equal(2, Stacks(fight));
        Overheal(fight, 8.6);
        Assert.Equal(11, Stacks(fight));
        Overheal(fight, 500);
        Assert.Equal(100, Stacks(fight));
    }

    [Fact]
    public void The_Overheal_Graph_Counts_No_Heal_Without_The_DamageToHeal_Tag()
    {
        var fight = Fight();
        var member = fight.Ctx.Party[1];
        fight.Hero.TemporalBarrage.HealAmount(fight.Ctx, member, 100_000);
        fight.Hero.FlashRevision.HealAmount(fight.Ctx, member, 100_000);
        Assert.Equal(1, Stacks(fight));

        fight.Hero.MassRelay(fight.Ctx, fight.Hero.Oblivion, 10.1 * 1.464 * fight.Hero.Stats.PrimaryStat, 0.5);
        Assert.Equal(20, Stacks(fight));
    }

    [Fact]
    public void Effect_3259_Is_On_The_Healed_Member_And_The_Stacks_Return_To_1_For_The_20_Seconds_Of_2586()
    {
        var fight = Fight();
        var member = fight.Ctx.Party[1];
        fight.Hero.GainChrona(fight.Ctx, 90);
        Overheal(fight, 99.5);
        fight.Stagger(fight.Ctx.HeroMember, 100);
        fight.Hero.AmendFate.Execute(fight.Ctx, fight.Enemy);
        Assert.Equal(99, Stacks(fight));

        Overheal(fight, 1);
        fight.Stagger(member, 100);
        fight.Ctx.BeginCast(fight.Hero, fight.Hero.AmendFate, fight.Enemy, member: member);

        Assert.True(member.Actor.Auras.HasAura(ResonantFate.Reduction, fight.Now));
        Assert.False(fight.Ctx.HeroMember.Actor.Auras.HasAura(ResonantFate.Reduction, fight.Now));
        Assert.Equal(15.0, member.Actor.Auras.Get(ResonantFate.Reduction, fight.Now)!.Duration.TotalSeconds);
        Assert.Equal(1, Stacks(fight));
        Overheal(fight, 50);
        Assert.Equal(1, Stacks(fight));
        fight.RunTo(20.1);
        fight.FillHealth();
        Overheal(fight, 50.5);
        Assert.Equal(50, Stacks(fight));
    }
}
