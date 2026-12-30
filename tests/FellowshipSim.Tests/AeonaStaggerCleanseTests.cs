using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;

namespace FellowshipSim.Tests;

public class AeonaStaggerCleanseTests
{
    [Fact]
    public void Ability_1973_Rolls_0_9_To_1_1_Caps_And_Gives_Mana_For_Each_Member_On_Its_Own()
    {
        var fight = new AeonaTalentFight();
        fight.Change(StatType.PrimaryAttributeMultiplier, -0.9);
        fight.FillHealth();
        fight.Hero.Resources.Consume(Aeona.Mana, 1000);
        fight.Hero.GainChrona(fight.Ctx, 100);
        var party = fight.Ctx.Party;
        fight.Stagger(party[1], 1000);
        fight.Stagger(party[2], 1000);
        fight.Stagger(party[3], 1);
        var mana = fight.Hero.ManaHeld;
        var cleansed = new Dictionary<PartyMember, double>();
        fight.Hero.StaggerCleansed += (_, _, member, amount) => cleansed[member] = amount;

        fight.Hero.RestoreContinuity.Execute(fight.Ctx, fight.Enemy);

        Assert.Equal(3, cleansed.Count);
        Assert.Equal(1, cleansed[party[3]], 6);
        Assert.NotEqual(cleansed[party[1]], cleansed[party[2]], 6);
        Assert.InRange(cleansed[party[1]] / cleansed[party[2]], 0.9 / 1.1, 1.1 / 0.9);
        Assert.Equal(cleansed.Sum(row => 0.32 * 1440 * row.Value / row.Key.Health.Max), fight.Hero.ManaHeld - mana, 6);
    }

    [Fact]
    public void A_Mass_Relay_Gives_Each_Living_Member_The_Full_Amount()
    {
        var fight = new AeonaTalentFight();
        fight.FillHealth();
        fight.Ctx.Kill(fight.Ctx.Party[2]);
        var healed = new Dictionary<PartyMember, double>();
        fight.Hero.OnHealingDone += (done, _, member, _) => healed.Add(member, done.Raw);

        fight.Hero.MassRelay(fight.Ctx, fight.Hero.Oblivion, 1000, 0.5);

        Assert.Equal(3, healed.Count);
        Assert.DoesNotContain(fight.Ctx.Party[2], healed.Keys);
        Assert.All(healed.Values, amount => Assert.Equal(500, amount, 6));
    }
}
