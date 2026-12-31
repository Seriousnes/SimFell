using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Customization.ProtectiveEnchants;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Helena.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class PerkEnchantTests
{
    [Theory]
    [InlineData("Aeona", "Unfolding Doom", 45, 40)]
    [InlineData("Aeona", "Revert Magic", 6, 5)]
    [InlineData("Helena", "Shields Up", 30, 27)]
    [InlineData("Meiko", "Stone Shield", 30, 27)]
    [InlineData("Sylvie", "Ironleaf Ward", 60, 54)]
    [InlineData("Sylvie", "Cure Ailment", 6, 5)]
    [InlineData("Vigour", "Lightshaper's Ward", 60, 54)]
    [InlineData("Vigour", "Remove Magic", 6, 5)]
    [InlineData("Xavian", "Shining Halo", 30, 27)]
    public void The_Tower_Shortens_The_Cooldown_Of_The_Heros_Ability(string hero, string ability, double without, double with)
    {
        Assert.Equal(without, Cooldown(hero), 3);
        Assert.Equal(with, Cooldown(hero, TheTower.ProtectiveEnchantId), 3);

        double Cooldown(string name, params int[] enchantIds) =>
            Fight(name, enchantIds).Context.Player.Abilities.Single(a => a.Name == ability).Cooldown.TotalSeconds;
    }

    [Theory]
    [InlineData(true, 0.1, 22.5)]
    public void The_Tower_Takes_5_Seconds_Off_Unfolding_Doom_After_Chrono_Trigger_And_Before_Cooldown_Reduction(
        bool chronoTrigger, double cooldownReduction, double seconds)
    {
        var build = new CharacterBuild { Hero = "Aeona", Stamina = 500, PrimaryStat = 200, LegendaryItemIds = chronoTrigger ? [ChronoTrigger.ChestItemId] : [] };
        build.Augmentations.Add(new BuildEntry(TheTower.ProtectiveEnchantId));
        var aeona = (Aeona)HeroImporter.Import(build);
        aeona.ResetForIteration();
        aeona.Stats.CooldownReductionPct = cooldownReduction;
        var ctx = new SimulationContext(aeona);
        aeona.UnfoldingDoom.TriggerCooldown(ctx);
        var rate = aeona.CooldownRate(aeona.UnfoldingDoom, ctx.CurrentTime);
        Assert.Equal(seconds, rate * aeona.GetCooldownRemains(aeona.UnfoldingDoom, ctx.CurrentTime), 2);
    }

    [Fact]
    public void The_Tower_And_Cooldown_Reduction_Shorten_The_Recharge_Of_A_Shields_Up_Charge()
    {
        var (ctx, _) = Fight("Helena", TheTower.ProtectiveEnchantId);
        var helena = ctx.Player;
        var shieldsUp = helena.GetAbility<ShieldsUp>()!;
        helena.Stats.CooldownReductionPct = 0.1;
        Assert.Equal(2, shieldsUp.MaxCharges);
        shieldsUp.TriggerCooldown(ctx);
        var rate = helena.CooldownRate(shieldsUp, ctx.CurrentTime);
        Assert.Equal(24.3, rate * (helena.CooldownOf(shieldsUp).NextChargeAt - ctx.CurrentTime).TotalSeconds, 2);
    }

    private static EnemyFightSetup Fight(string hero, params int[] enchantIds)
    {
        var build = new CharacterBuild { Hero = hero, Stamina = 500, PrimaryStat = 200 };
        build.Augmentations.AddRange(enchantIds.Select(id => new BuildEntry(id)));
        var player = HeroImporter.Import(build);
        player.ResetForIteration();
        var ctx = new SimulationContext(player) { Deaths = true };
        ctx.Outcomes = new ScriptedIncomingHits(ctx.Outcomes);
        player.BeginFight(ctx);
        return new EnemyFightSetup(ctx, ctx.AddEnemy(1, 1, "Enemy"));
    }

    private static void Cast(SimulationContext ctx, Ability ability, EnemyTarget enemy)
    {
        ctx.BeginCast(ctx.Player, ability, enemy, force: true);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(0.01));
    }

    [Theory]
    [InlineData("Aeona", 0.80, 0.94, 0.15)]
    [InlineData("Ardeos", 0.60, 0.88, 0.25)]
    [InlineData("Elarion", 0.60, 0.90, 0.20)]
    [InlineData("Gunde", 0.60, 0.88, 0.25)]
    [InlineData("Helena", 0.75, 0.90, 0.20)]
    [InlineData("Mara", 0.60, 0.88, 0.25)]
    [InlineData("Meiko", 0.85, 0.85, 0.30)]
    [InlineData("Rime", 0.60, 0.85, 0.30)]
    [InlineData("Sylvie", 0.50, 0.90, 0.20)]
    [InlineData("Tariq", 0.60, 0.88, 0.25)]
    [InlineData("Vigour", 0.50, 0.90, 0.20)]
    [InlineData("Xavian", 0.85, 0.90, 0.20)]
    public void The_Dune_And_The_Wolf_Have_The_Numbers_Of_Enchants_55_And_63_Descriptions_By_Hero(string hero, double magicTaken, double taken, double heal)
    {
        var heroId = GameHeroData.ByName(hero)!.Id;
        Assert.Equal(magicTaken, Assert.Single(TheDune.BuffOf(heroId)!.Modifiers).Value, 9);
        Assert.Equal(taken, Assert.Single(TheWolf.BuffOf(heroId)!.Modifiers).Value, 9);
        Assert.Equal(heal, TheWolf.MaxHealthHealShareOf(heroId, new TheWolf.Tuning())!.Value, 9);
    }

    [Fact]
    public void The_Dune_Reduces_Helenas_Magic_Damage_Taken_By_25_Percent_While_Blood_Rally_Is_Up()
    {
        var (ctx, enemy) = Fight("Helena", TheDune.ProtectiveEnchantId);
        var buff = TheDune.BuffOf(ctx.Player.Record.Id)!;
        double MagicTaken() => ctx.MemberStat(ctx.HeroMember, StatType.MagicalIncomingDamageMultiplier);
        var plain = MagicTaken();

        Cast(ctx, ctx.Player.GetAbility<SweepingStrike>()!, enemy);
        Assert.True(ctx.Player.Auras.HasAura(SweepingStrike.BloodRally, ctx.CurrentTime));
        Assert.Equal(0.75 * plain, MagicTaken(), 9);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(5.9));
        Assert.True(ctx.Player.Auras.HasAura(buff, ctx.CurrentTime));
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(0.2));
        Assert.False(ctx.Player.Auras.HasAura(buff, ctx.CurrentTime));
        Assert.Equal(plain, MagicTaken(), 9);
    }

    [Fact]
    public void The_Dragon_Gives_An_Absorb_Of_6_Percent_Of_Max_Health_At_Shields_Up()
    {
        var (ctx, enemy) = Fight("Helena", TheDragon.ProtectiveEnchantId);
        var max = ctx.HeroMember.Health.Max;
        Assert.Equal(0.06, ctx.Player.PerkRow!.DragonMaxHealthShare);
        Assert.Equal(984, ctx.Player.PerkRow.TriggerAbilityId);

        Cast(ctx, ctx.Player.GetAbility<ShieldSlam>()!, enemy);
        Assert.Empty(ctx.HeroMember.Absorbs);
        Cast(ctx, ctx.Player.GetAbility<ShieldsUp>()!, enemy);
        var absorb = Assert.Single(ctx.HeroMember.Absorbs);
        Assert.Equal(2854, absorb.EffectId);
        Assert.Equal(0.06 * max, absorb.Amount, 6);
        Assert.Equal(0.5, absorb.ConsumptionScaler);
        Assert.Equal(2074, absorb.Ability?.Id);
        Assert.Equal(12.0, (absorb.EndTime - ctx.CurrentTime).TotalSeconds, 1);
        Cast(ctx, ctx.Player.GetAbility<ShieldsUp>()!, enemy);
        Assert.Single(ctx.HeroMember.Absorbs);
    }

    [Fact]
    public void The_Viper_Heals_30_Percent_Of_Damage_Dealt_For_8_Seconds_After_Shields_Up()
    {
        var (ctx, enemy) = Fight("Helena", TheViper.ProtectiveEnchantId);
        var max = ctx.HeroMember.Health.Max;
        ctx.HeroMember.Health.Lose(0.5 * max, ctx);
        var heals = new List<HealingDone>();
        ctx.Player.OnHealingDone += (done, ability, _, _) => { if (ability?.Id == 1002860) heals.Add(done); };

        ctx.ApplyDamage(ctx.Player, enemy, 1000, canCrit: false);
        Assert.Empty(heals);
        Cast(ctx, ctx.Player.GetAbility<ShieldsUp>()!, enemy);
        Assert.True(ctx.Player.Auras.HasAura(TheViper.Buff, ctx.CurrentTime));
        Assert.Equal(8.0, TheViper.Buff.Duration.TotalSeconds);
        heals.Clear();
        var dealt = ctx.ApplyDamage(ctx.Player, enemy, 1000, canCrit: false);
        var heal = Assert.Single(heals);
        Assert.True(dealt > 0);
        Assert.Equal(0.3 * dealt, heal.Amount + heal.Overheal, 6);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(8.1));
        heals.Clear();
        ctx.ApplyDamage(ctx.Player, enemy, 1000, canCrit: false);
        Assert.Empty(heals);
    }

    [Fact]
    public void Vigours_Levitate_1003_Triggers_The_Viper_For_8_Seconds_And_Lightshapers_Ward_Does_Not()
    {
        var (ctx, enemy) = Fight("Vigour", TheViper.ProtectiveEnchantId);
        Cast(ctx, ctx.Player.GetAbility<Core.Heroes.Vigour.Abilities.LightshapersWard>()!, enemy);
        Assert.False(ctx.Player.Auras.HasAura(TheViper.Buff, ctx.CurrentTime));
        var levitate = ctx.Player.GetAbility<Core.Heroes.Vigour.Abilities.Levitate>()!;
        Assert.Equal(1003, levitate.Id);
        var start = ctx.CurrentTime;
        Cast(ctx, levitate, enemy);
        ctx.RunUntil(start + SimTime.FromSeconds(7.9));
        Assert.True(ctx.Player.Auras.HasAura(TheViper.Buff, ctx.CurrentTime));
        ctx.RunUntil(start + SimTime.FromSeconds(8.1));
        Assert.False(ctx.Player.Auras.HasAura(TheViper.Buff, ctx.CurrentTime));
    }

    [Fact]
    public void Rimes_Frost_Ward_Triggers_The_Dragons_10_Percent_Absorb_And_The_Viper()
    {
        var (ctx, enemy) = Fight("Rime", TheDragon.ProtectiveEnchantId, TheViper.ProtectiveEnchantId);
        var max = ctx.HeroMember.Health.Max;
        Cast(ctx, ctx.Player.GetAbility<Core.Heroes.Rime.Abilities.FrostWard>()!, enemy);
        var absorb = Assert.Single(ctx.HeroMember.Absorbs);
        Assert.Equal(0.1 * max, absorb.Amount, 6);
        Assert.Equal(12.0, (absorb.EndTime - ctx.CurrentTime).TotalSeconds, 1);
        Assert.True(ctx.Player.Auras.HasAura(TheViper.Buff, ctx.CurrentTime));
    }

    [Fact]
    public void Sylvies_Life_Petal_1072_Triggers_The_Viper_And_Her_Hidden_Trail_1071_The_Dragon()
    {
        var (ctx, enemy) = Fight("Sylvie", TheDragon.ProtectiveEnchantId, TheViper.ProtectiveEnchantId);
        var max = ctx.HeroMember.Health.Max;
        Assert.Equal(1072, ctx.Player.PerkRow!.TriggerAbilityId);

        Cast(ctx, ctx.Player.GetAbility<Core.Heroes.Sylvie.Abilities.HiddenTrail>()!, enemy);
        Assert.False(ctx.Player.Auras.HasAura(TheViper.Buff, ctx.CurrentTime));
        Assert.Equal(0.1 * max, Assert.Single(ctx.HeroMember.Absorbs).Amount, 6);

        Cast(ctx, ctx.Player.GetAbility<Core.Heroes.Sylvie.Abilities.LifePetal>()!, enemy);
        Assert.True(ctx.Player.Auras.HasAura(TheViper.Buff, ctx.CurrentTime));
        Assert.Single(ctx.HeroMember.Absorbs);
    }

    [Fact]
    public void Sylvies_Viper_Trigger_Is_Life_Petal_And_Aeonas_Dragon_Absorb_Is_6_Percent_For_8_Seconds()
    {
        Assert.Equal(Core.Heroes.Sylvie.Abilities.LifePetal.AbilityId, TheViper.TriggerAbilityIdOf(Core.Heroes.Sylvie.Sylvie.HeroId));
        var aeona = GameHeroData.ByName("Aeona")!;
        Assert.Equal(0.06, TheDragon.MaxHealthShareOf(aeona));
        Assert.Equal(8.0, TheDragon.DurationOf(aeona));
        Assert.Equal(0.1, TheDragon.MaxHealthShareOf(GameHeroData.ByName("Xavian")!));
        Assert.Equal(0.06, TheDragon.MaxHealthShareOf(GameHeroData.ByName("Meiko")!));
    }
}
