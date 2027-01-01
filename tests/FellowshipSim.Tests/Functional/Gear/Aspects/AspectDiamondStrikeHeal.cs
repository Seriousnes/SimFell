using FellowshipSim.Core.Customization.Aspects;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests.Functional;

public class AspectDiamondStrikeHeal
{
    private const string Strike = "Diamond Strike";

    private readonly record struct HealFight(SimulationContext Context, Hero Hero, ForcedProcs Procs, List<double> Heals)
    {
        public void Heal(PartyMember member) => Hero.Abilities.Single(a => a.Name == "Life Petal").Heal(Context, member, 1.0);
    }

    private static HealFight Fight(int rank, bool? proc = true, params int[] otherAspects)
    {
        var build = new CharacterBuild
        {
            Hero = "Sylvie", PrimaryStat = 1000, Stamina = 500,
            Augmentations = [new BuildEntry(DiamondStrike.AspectId, rank), .. otherAspects.Select(id => new BuildEntry(id, 1))],
        };
        var hero = HeroImporter.Import(build);
        var ctx = new SimulationContext(hero);
        ctx.MakeParty([new PartyMemberSpec("Ally", Role.Dps, "Rime", 500, 0)]);
        var procs = new ForcedProcs(new ScriptedHeals(ctx.Outcomes), key => key == DiamondStrike.HealProcKey ? proc : null);
        ctx.Outcomes = procs;
        hero.CurrentTarget = ctx.AddEnemy(1, 1, "Enemy", maxHealth: 100_000_000);
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        var heals = new List<double>();
        hero.OnHealingDone += (done, ability, _, _) =>
        {
            if (ability?.Name == Strike) heals.Add(done.Raw);
        };
        return new HealFight(ctx, hero, procs, heals);
    }

    private static List<double> RollsOf(HealFight fight) => fight.Procs.ChancesOf(DiamondStrike.HealProcKey);

    [Theory]
    [InlineData(1, 0.72)]
    [InlineData(2, 1.27)]
    [InlineData(3, 1.82)]
    [InlineData(4, 2.37)]
    public void A_Diamond_Strike_Heal_Is_A_Share_Of_Main_Stat_By_Effect_94(int rank, double coefficient)
    {
        var fight = Fight(rank);
        var reference = fight.Hero.Abilities.Single(a => a.Name == "Life Petal");

        fight.Heal(fight.Context.Party[1]);

        AssertRatio(coefficient * reference.BaseHeal(fight.Context, 1.0), Assert.Single(fight.Heals));
    }

    [Fact]
    public void Each_Diamond_Strike_Heal_Adds_40_Percent_To_The_Next_On_That_Member_Up_To_5_Stacks_By_Effect_97()
    {
        var fight = Fight(1);

        for (var i = 0; i < 8; i++) fight.Heal(fight.Context.Party[1]);
        fight.Heal(fight.Context.HeroMember);

        Assert.Equal(9, fight.Heals.Count);
        for (var i = 1; i < 8; i++) AssertRatio(1 + 0.4 * Math.Min(i, 5), fight.Heals[i] / fight.Heals[0]);
        AssertRatio(1.0, fight.Heals[8] / fight.Heals[0]);
    }

    [Fact]
    public void Diamond_Strikes_Heal_Amplification_Lasts_20_Seconds_By_Effect_97()
    {
        var fight = Fight(1);
        var member = fight.Context.Party[1];

        fight.Heal(member);

        fight.Context.RunUntil(SimTime.FromSeconds(19.9));
        Assert.Equal(1, member.Actor.Auras.GetStacks(DiamondStrike.HealAmplified, fight.Context.CurrentTime));
        fight.Context.RunUntil(SimTime.FromSeconds(20.1));
        Assert.Equal(0, member.Actor.Auras.GetStacks(DiamondStrike.HealAmplified, fight.Context.CurrentTime));
    }

    [Fact]
    public void A_Heal_Tick_And_A_Full_Overheal_Roll_And_An_Absorb_And_Diamond_Strikes_Own_Heal_Do_Not_By_Ability_168()
    {
        var fight = Fight(1);
        var (ctx, hero) = (fight.Context, fight.Hero);
        var member = ctx.Party[1];
        var petal = hero.Abilities.Single(a => a.Name == "Life Petal");
        member.Health.Set(member.Health.Max, ctx);

        petal.HealAmount(ctx, member, 10, periodic: true);
        fight.Heal(member);
        ctx.ApplyAbsorb(member, hero, 1, 100, 10, 1);

        Assert.Equal(2, RollsOf(fight).Count);
        Assert.Equal(2, fight.Heals.Count);
    }

    [Fact]
    public void Amethyst_Splinters_Heal_Has_The_Tag_AbilityType_Trait_And_Rolls_No_Diamond_Strike_By_Ability_168()
    {
        var fight = Fight(1, proc: false, AmethystSplinters.AspectId);
        var ticks = 0;
        fight.Hero.OnHealingDone += (_, ability, _, _) => ticks += ability?.Name == "Amethyst Splinter" ? 1 : 0;
        var ctx = fight.Context;
        ctx.Outcomes = new CritHeals(ctx.Outcomes);

        fight.Heal(ctx.Party[1]);
        ctx.RunUntil(SimTime.FromSeconds(9));

        Assert.True(ticks > 0);
        Assert.Single(RollsOf(fight));
    }

    [Fact]
    public void Diamond_Strikes_First_Heal_Roll_Has_An_Eighth_Of_6_7_Procs_A_Minute_Under_Haste()
    {
        var fight = Fight(1, proc: false);

        fight.Heal(fight.Context.Party[1]);

        Assert.Equal(6.7 * (1 + fight.Hero.GetHaste(fight.Context.CurrentTime)) / 8, Assert.Single(RollsOf(fight)), 6);
    }

    private sealed class CritHeals(IOutcomeSource inner) : OutcomeSourceDecorator(inner)
    {
        public override HealOutcome ResolveHeal(in HealRequest heal, SimulationContext ctx) => new(heal.CanCrit, 1.0);
    }
}
