using FellowshipSim.Core.Customization.ProtectiveEnchants;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Helena.Abilities;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Vigour.Abilities;
using FellowshipSim.Core.Heroes.Rime.Abilities;
using FellowshipSim.Core.Heroes.Xavian.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class TheStagTests
{
    private static EnemyFightSetup Fight(string hero, bool stag)
    {
        var build = new CharacterBuild { Hero = hero, Stamina = 500, PrimaryStat = 200 };
        if (stag) build.Augmentations.Add(new BuildEntry(TheStag.ProtectiveEnchantId));
        var player = HeroImporter.Import(build);
        player.ResetForIteration();
        var ctx = new SimulationContext(player);
        player.BeginFight(ctx);
        return new EnemyFightSetup(ctx, ctx.AddEnemy(1, 1, "Enemy"));
    }

    private static void Cast(SimulationContext ctx, Ability ability, EnemyTarget enemy)
    {
        ctx.BeginCast(ctx.Player, ability, enemy, force: true);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(0.01));
    }

    private static double Taken(SimulationContext ctx, EnemyTarget enemy)
    {
        var taken = ctx.DealDamageTo(ctx.HeroMember, new IncomingHit(enemy, 1, "Hit", 1000, DamageSchool.Magic, TestFlags.NoRoll, false));
        return taken.Unmitigated - taken.Mitigated;
    }

    private static double TakenAfterTrigger(string hero, bool stag, Func<Hero, Ability> trigger)
    {
        var (ctx, enemy) = Fight(hero, stag);
        Cast(ctx, trigger(ctx.Player), enemy);
        return Taken(ctx, enemy);
    }

    [Theory]
    [InlineData("Helena")]
    [InlineData("Meiko")]
    [InlineData("Xavian")]
    public void The_Stags_Instinct_2862_Is_Applied_For_8_Seconds_By_The_Tanks_Trigger_And_Multiplies_Damage_Taken_By_0_88(string hero)
    {
        var (ctx, enemy) = Fight(hero, stag: true);
        Assert.Equal(1002862, TheStag.TankBuff.LogId);
        Assert.False(ctx.Player.Auras.HasAura(TheStag.TankBuff, ctx.CurrentTime));
        Cast(ctx, Trigger(hero)(ctx.Player), enemy);
        var stag = ctx.Player.Auras.Get(TheStag.TankBuff, ctx.CurrentTime);
        Assert.NotNull(stag);
        Assert.Equal(8.0, (stag!.ExpiresAt - stag.AppliedAt).TotalSeconds, 1);
        Assert.False(ctx.Player.Auras.HasAura(TheStag.Buff, ctx.CurrentTime));
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(8.1));
        Assert.False(ctx.Player.Auras.HasAura(TheStag.TankBuff, ctx.CurrentTime));

        Assert.Equal(0.88, TakenAfterTrigger(hero, stag: true, Trigger(hero)) / TakenAfterTrigger(hero, stag: false, Trigger(hero)), 6);
    }

    private static Func<Hero, Ability> Trigger(string hero) => hero switch
    {
        "Helena" => h => h.GetAbility<ShieldsUp>()!,
        "Meiko" => h => h.GetAbility<StoneShield>()!,
        _ => h => h.GetAbility<SolarShield>()!,
    };

    [Fact]
    public void Xavians_Stag_Trigger_Is_Solar_Shield_And_Not_Shining_Halo()
    {
        var (ctx, enemy) = Fight("Xavian", stag: true);
        Assert.Equal(ctx.Player.GetAbility<SolarShield>()!.Id, TheStag.TriggerAbilityIdOf(ctx.Player.Record.Id));
        Cast(ctx, ctx.Player.GetAbility<ShiningHalo>()!, enemy);
        Assert.False(ctx.Player.Auras.HasAura(TheStag.TankBuff, ctx.CurrentTime));
    }

    [Fact]
    public void The_Stags_Instinct_2863_Lasts_While_Rimes_Frost_Ward_Is_Active_And_Multiplies_Damage_Taken_By_0_8()
    {
        var (ctx, enemy) = Fight("Rime", stag: true);
        Cast(ctx, ctx.Player.GetAbility<FrostWard>()!, enemy);
        Assert.True(ctx.Player.Auras.HasAura(FrostWard.Buff, ctx.CurrentTime));
        Assert.True(ctx.Player.Auras.HasAura(TheStag.Buff, ctx.CurrentTime));
        Assert.Equal(0.8, ctx.Player.Auras.Fold(StatType.IncomingDamageMultiplier, 1.0) / FoldAfterFrostWard(), 6);
        var wardEnd = ctx.Player.Auras.Get(FrostWard.Buff, ctx.CurrentTime)!.ExpiresAt;
        ctx.RunUntil(wardEnd + SimTime.FromSeconds(0.05));
        Assert.False(ctx.Player.Auras.HasAura(FrostWard.Buff, ctx.CurrentTime));
        Assert.False(ctx.Player.Auras.HasAura(TheStag.Buff, ctx.CurrentTime));
    }

    [Fact]
    public void The_Stags_Instinct_2863_Lasts_While_Vigours_Lightshapers_Ward_Is_On_A_Party_Member()
    {
        var (ctx, enemy) = Fight("Vigour", stag: true);
        ctx.MakeParty([new PartyMemberSpec("Tank", Role.Tank, "Helena", 600, 1759)]);
        var tank = ctx.Party.Single(m => !m.IsHero);
        ctx.BeginCast(ctx.Player, ctx.Player.GetAbility<LightshapersWard>()!, enemy, force: true, member: tank);
        ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(0.01));
        Assert.True(tank.Actor.Auras.HasAura(LightshapersWard.Buff, ctx.CurrentTime));
        Assert.False(ctx.Player.Auras.HasAura(LightshapersWard.Buff, ctx.CurrentTime));
        Assert.True(ctx.Player.Auras.HasAura(TheStag.Buff, ctx.CurrentTime));
        var wardEnd = tank.Actor.Auras.Get(LightshapersWard.Buff, ctx.CurrentTime)!.ExpiresAt;
        ctx.RunUntil(wardEnd + SimTime.FromSeconds(0.05));
        Assert.False(tank.Actor.Auras.HasAura(LightshapersWard.Buff, ctx.CurrentTime));
        Assert.False(ctx.Player.Auras.HasAura(TheStag.Buff, ctx.CurrentTime));
    }

    [Fact]
    public void The_Tower_Lengthens_Frost_Ward_By_4_Seconds()
    {
        var build = new CharacterBuild { Hero = "Rime", Stamina = 500, PrimaryStat = 200 };
        build.Augmentations.Add(new BuildEntry(TheTower.ProtectiveEnchantId));
        var rime = HeroImporter.Import(build);
        rime.ResetForIteration();
        var ctx = new SimulationContext(rime);
        rime.BeginFight(ctx);
        var enemy = ctx.AddEnemy(1, 1, "Enemy");
        Cast(ctx, rime.GetAbility<FrostWard>()!, enemy);
        var ward = rime.Auras.Get(FrostWard.Buff, ctx.CurrentTime)!;
        Assert.Equal(FrostWard.AbilityDuration + 4.0, (ward.ExpiresAt - ward.AppliedAt).TotalSeconds, 1);
    }

    [Fact]
    public void The_Wolf_Heals_Meiko_For_30_Percent_At_Shatter_Earth_And_Applies_2857_For_12_Seconds()
    {
        var build = new CharacterBuild { Hero = "Meiko", Stamina = 500, PrimaryStat = 200 };
        build.Augmentations.Add(new BuildEntry(TheWolf.ProtectiveEnchantId));
        var meiko = HeroImporter.Import(build);
        meiko.ResetForIteration();
        var ctx = new SimulationContext(meiko);
        meiko.BeginFight(ctx);
        var enemy = ctx.AddEnemy(1, 1, "Enemy");
        var max = ctx.HeroMember.Health.Max;
        ctx.HeroMember.Health.Lose(0.5 * max, ctx);
        var heals = new List<HealingDone>();
        meiko.OnHealingDone += (done, ability, _, _) => { if (ability?.Id == 1002856) heals.Add(done); };
        Assert.Equal(meiko.GetAbility<ShatterEarth>()!.Id, TheWolf.TriggerAbilityIdOf(meiko.Record.Id));
        meiko.TriggerCastCompleted(meiko.GetAbility<ShatterEarth>()!, enemy, ctx.CurrentTime);
        var heal = Assert.Single(heals);
        Assert.Equal(0.3 * max, heal.Amount + heal.Overheal, 6);
        var buff = meiko.Auras.Get(TheWolf.BuffOf(meiko.Record.Id)!, ctx.CurrentTime)!;
        Assert.Equal(12.0, (buff.ExpiresAt - buff.AppliedAt).TotalSeconds, 1);
    }

    private static double FoldAfterFrostWard()
    {
        var (ctx, enemy) = Fight("Rime", stag: false);
        Cast(ctx, ctx.Player.GetAbility<FrostWard>()!, enemy);
        return ctx.Player.Auras.Fold(StatType.IncomingDamageMultiplier, 1.0);
    }
}
