using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Meiko.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class MeikoPeacefieldTests
{
    private readonly record struct Heals(double Serenity, List<HealingDone> Ticks, List<double> Times);

    private static Heals Fight(double haste, bool crit, bool atFullHealth)
    {
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200, Stamina = 500, Talents = [Peacefield.TalentId] });
        var ctx = new SimulationContext(hero) { Deaths = false };
        ctx.MakeParty([]);
        var heals = new ScriptedHeals(ctx.Outcomes) { Outcome = new HealOutcome(crit, 1.0) };
        ctx.Outcomes = heals;
        var enemy = ctx.AddEnemy(1_000_000_000, 1, "Enemy");
        hero.BeginFight(ctx);
        hero.Auras.Apply(AuraDef.Internal("Test Haste", 0, 1, StatModifier.Add(StatType.Haste, haste)), ctx.CurrentTime);
        if (!atFullHealth) ctx.HeroMember.Health.Lose(ctx.HeroMember.Health.Max - 1, ctx);
        var serenity = 0.0;
        var ticks = new List<HealingDone>();
        var times = new List<double>();
        hero.OnHealingDone += (done, ability, _, _) =>
        {
            if (ability is Serenity) serenity = done.Raw;
            if (ability is not Peacefield.Hot) return;
            ticks.Add(done);
            times.Add(ctx.CurrentTime.TotalSeconds);
        };
        hero.GetAbility<Serenity>()!.Execute(ctx, enemy);
        heals.Outcome = new HealOutcome(false, 1.0);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(20));
        return new Heals(serenity, ticks, times);
    }

    [Theory]
    [InlineData(0.0, 6, 0.8)]
    [InlineData(0.5, 9, 1.2)]
    public void Haste_Adds_Ticks_Of_Two_Fifteenths_Of_Serenity_By_GA_Meiko_Passive_Talent_InstantSelfDefensive_ApplyHot(double haste, int ticks, double total)
    {
        var heals = Fight(haste, crit: false, atFullHealth: false);
        Assert.Equal(ticks, heals.Ticks.Count);
        Assert.Equal(1.5 / (1 + haste), heals.Times[0], 2);
        Assert.All(heals.Ticks, tick => Assert.Equal(heals.Serenity * 0.8 * 1.5 / 9, tick.Raw, 3));
        Assert.Equal(total * heals.Serenity, heals.Ticks.Sum(tick => tick.Raw), 2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Each_Tick_Has_The_Crit_And_The_Overheal_Of_Serenitys_Heal_By_Its_TotalHealthChange(bool atFullHealth)
    {
        var plain = Fight(0.0, crit: false, atFullHealth);
        var crit = Fight(0.0, crit: true, atFullHealth);
        Assert.True(plain.Serenity > 0);
        Assert.True(crit.Serenity > 1.5 * plain.Serenity);
        Assert.Equal(crit.Serenity / plain.Serenity, crit.Ticks[0].Raw / plain.Ticks[0].Raw, 9);
        Assert.All(crit.Ticks, tick => Assert.False(tick.IsCrit));
    }

    private readonly record struct TickLook(double Time, double Raw);

    private static List<TickLook> TwoSerenities(Action<SimulationContext> between)
    {
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Meiko", PrimaryStat = 200, Stamina = 500, Talents = [Peacefield.TalentId] });
        var ctx = new SimulationContext(hero) { Deaths = true };
        ctx.MakeParty([]);
        var heals = new ScriptedHeals(ctx.Outcomes) { Outcome = new HealOutcome(true, 1.0) };
        ctx.Outcomes = heals;
        var enemy = ctx.AddEnemy(1_000_000_000, 1, "Enemy");
        hero.BeginFight(ctx);
        ctx.HeroMember.Health.Lose(ctx.HeroMember.Health.Max - 1, ctx);
        var ticks = new List<TickLook>();
        hero.OnHealingDone += (done, ability, _, _) =>
        {
            if (ability is Peacefield.Hot) ticks.Add(new TickLook(ctx.CurrentTime.TotalSeconds, done.Raw));
        };
        hero.GetAbility<Serenity>()!.Execute(ctx, enemy);
        heals.Outcome = new HealOutcome(false, 1.0);
        ctx.RunUntil(SimTime.FromSeconds(2));
        between(ctx);
        ctx.RunUntil(SimTime.FromSeconds(30));
        return ticks;
    }

    [Fact]
    public void A_New_Serenity_Replaces_The_Running_Peacefield_By_StackCountMax_1_Of_Effect_2256()
    {
        var ticks = TwoSerenities(ctx => ctx.Player.GetAbility<Serenity>()!.Execute(ctx, ctx.ActiveEnemies[0]));
        Assert.Equal([1.5, 3.5, 5.0, 6.5, 8.0, 9.5, 11.0], ticks.Select(tick => Math.Round(tick.Time, 1)));
        Assert.True(ticks[0].Raw > 1.5 * ticks[1].Raw);
        Assert.All(ticks.Skip(1), tick => Assert.Equal(ticks[1].Raw, tick.Raw, 6));
    }

    [Fact]
    public void Meikos_Death_Ends_Peacefield_By_RemoveOnDeath_Of_Effect_2256()
    {
        var ticks = TwoSerenities(ctx =>
        {
            ctx.Kill(ctx.HeroMember);
            ctx.Revive(ctx.HeroMember, 0.5);
        });
        Assert.Single(ticks);
    }
}
