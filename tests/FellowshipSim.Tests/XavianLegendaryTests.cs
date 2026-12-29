using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Xavian;
using FellowshipSim.Core.Heroes.Xavian.Abilities;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Tests;

public class XavianLegendaryTests
{
    private const double Strength = 330;

    private static SimulationContext Fight(int legendaryItemId)
    {
        var build = new CharacterBuild { Hero = "Xavian", PrimaryStat = 200, Stamina = 500, LegendaryItemIds = [legendaryItemId] };
        var ctx = new SimulationContext(HeroImporter.Import(build));
        ctx.AddEnemy(1, 1_000_000, "Enemy");
        ctx.Player.ResetForIteration();
        ctx.Player.BeginFight(ctx);
        return ctx;
    }

    private static DamageTaken Hit(SimulationContext ctx, double afterMitigation)
    {
        var magicTaken = ctx.MemberStat(ctx.HeroMember, StatType.MagicalIncomingDamageMultiplier) * ctx.MemberStat(ctx.HeroMember, StatType.IncomingDamageMultiplier);
        return ctx.DealDamageTo(ctx.HeroMember,
            new IncomingHit(ctx.ActiveEnemies[0], 1, "Bolt", afterMitigation / magicTaken, DamageSchool.Magic, TestFlags.NoRoll));
    }

    private static DamageTaken LethalHit(SimulationContext ctx) => Hit(ctx, ctx.HeroMember.AbsorbAmount(ctx.CurrentTime) * 2 + ctx.HeroMember.Health.Current + 1000);

    [Fact]
    public void Fortress_In_The_Sands_Leaves_1_Health_From_A_Hit_Above_Health_By_More_Than_1_By_The_DeathPrevention_Listener()
    {
        var ctx = Fight(FortressInTheSands.LegsItemId);
        var member = ctx.HeroMember;
        var health = member.Health.Current;

        var taken = Hit(ctx, health + 100);

        Assert.False(member.Health.IsDead);
        Assert.Equal(1, member.Health.Current, 6);
        Assert.Equal(health - 1, taken.Amount, 6);
        Assert.Equal(101, taken.Absorbed, 6);
    }

    [Fact]
    public void Fortress_In_The_Sands_Applies_Solar_Shield_Without_Mana_Or_Cooldown_And_The_Lethal_Hit_Takes_Nothing_Of_It_By_CustomTrigger()
    {
        var ctx = Fight(FortressInTheSands.LegsItemId);
        var xavian = (Xavian)ctx.Player;
        var mana = xavian.ManaHeld;

        LethalHit(ctx);

        Assert.Equal(22.998 * Strength, Assert.Single(ctx.HeroMember.Absorbs).Amount, 6);
        Assert.True(xavian.Auras.HasAura(SolarShield.Buff, ctx.CurrentTime));
        Assert.True(xavian.Auras.HasAura(FortressInTheSands.Reduction, ctx.CurrentTime));
        Assert.Equal(mana, xavian.ManaHeld);
        Assert.True(xavian.IsCooldownReady(xavian.SolarShield, ctx.CurrentTime));
    }

    [Fact]
    public void Fortress_In_The_Sands_Shield_Absorbs_The_Next_Hit()
    {
        var ctx = Fight(FortressInTheSands.LegsItemId);
        LethalHit(ctx);

        var next = Hit(ctx, 1000);

        Assert.Equal(0, next.Amount, 6);
        Assert.Equal(1000, next.Absorbed, 6);
        Assert.Equal(1, ctx.HeroMember.Health.Current, 6);
        Assert.Equal(22.998 * Strength - 500, ctx.HeroMember.Absorbs.Single().Amount, 6);
    }

    [Fact]
    public void A_Hit_Above_Health_By_Less_Than_1_Kills_Through_Fortress_In_The_Sands_By_The_DeathPrevention_Listener()
    {
        var ctx = Fight(FortressInTheSands.LegsItemId);

        Hit(ctx, ctx.HeroMember.Health.Current + 0.5);

        Assert.True(ctx.HeroMember.Health.IsDead);
        Assert.False(ctx.Player.Auras.HasAura(FortressInTheSands.Exhausted, ctx.CurrentTime));
    }

    [Theory]
    [InlineData(29.9, true)]
    [InlineData(30.1, false)]
    public void Fortress_In_The_Sands_Prevents_One_Death_In_30_Seconds_By_Effect_2658(double seconds, bool dies)
    {
        var ctx = Fight(FortressInTheSands.LegsItemId);
        LethalHit(ctx);
        Assert.Equal(1_002_658, FortressInTheSands.Exhausted.LogId);

        ctx.RunUntil(SimTime.FromSeconds(seconds));
        LethalHit(ctx);

        Assert.Equal(dies, ctx.HeroMember.Health.IsDead);
    }

    [Fact]
    public void Grossly_Incandescent_Gives_Omega_Reprieval_At_The_Fifth_Swift_Reprieval_Brilliant_Flash_By_The_Stack_Graph()
    {
        var ctx = Fight(GrosslyIncandescent.HeadItemId);
        var xavian = (Xavian)ctx.Player;
        for (var cast = 1; cast <= 5; cast++)
        {
            Assert.False(xavian.Auras.HasAura(OmegaReprieval.Buff, ctx.CurrentTime));
            xavian.GrantSwiftReprieval(ctx);
            Assert.True(ctx.BeginCast(xavian, xavian.BrilliantFlash, ctx.ActiveEnemies[0]).Succeeded);
            ctx.RunUntil(ctx.CurrentTime + SimTime.FromSeconds(2));
        }
        Assert.Equal(1, xavian.Auras.GetStacks(OmegaReprieval.Buff, ctx.CurrentTime));
    }

    [Fact]
    public void Fortress_In_The_Sands_Reduction_Has_No_Log_Id_By_9_Fights_With_No_Event_Of_Effect_3367() =>
        Assert.True(FortressInTheSands.Reduction.LogId <= 0);
}
