using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Meiko.Talents;
using FellowshipSim.Core.Heroes.Sylvie.Talents;
using FellowshipSim.Core.Heroes.Xavian.Talents;

namespace FellowshipSim.Tests;

public class EnemyAttackSpeedTests
{
    private static double SpeedUnder(params AuraDef[] debuffs)
    {
        var enemy = new EnemyTarget(1);
        foreach (var debuff in debuffs)
        {
            enemy.Auras.Apply(debuff, SimTime.FromSeconds(1));
            enemy.Auras.Apply(debuff, SimTime.FromSeconds(1));
        }
        return enemy.AttackSpeed(SimTime.FromSeconds(1));
    }

    [Fact]
    public void The_Aggregator_Multiplies_Compound_Factors_And_Adds_Divisors_Less_One_Under_The_Line()
    {
        Assert.Equal(1.0, SpeedUnder(), 9);
        Assert.Equal(0.8, SpeedUnder(DebilitatingVortex.Debuff), 9);
        Assert.Equal(0.8, SpeedUnder(ImposingPresence.Debuff), 9);
        Assert.Equal(0.5, SpeedUnder(RowdyRootsap.Debuff), 9);
        Assert.Equal(0.64, SpeedUnder(DebilitatingVortex.Debuff, ImposingPresence.Debuff), 9);
        Assert.Equal(0.4, SpeedUnder(RowdyRootsap.Debuff, ImposingPresence.Debuff), 9);
        Assert.Equal(0.32, SpeedUnder(DebilitatingVortex.Debuff, ImposingPresence.Debuff, RowdyRootsap.Debuff), 9);
    }

    [Fact]
    public void A_Swing_Rate_Is_The_Attack_Speed_Clamped_From_0_001_To_999()
    {
        var stopped = new EnemyTarget(1);
        stopped.Auras.Apply(AuraDef.Internal("Stop", 0, 1, StatModifier.More(StatType.AttackSpeed, 0)), SimTime.FromSeconds(1));
        Assert.Equal(0.001, stopped.SwingRate(SimTime.FromSeconds(1)), 9);
        var rushed = new EnemyTarget(2);
        rushed.Auras.Apply(AuraDef.Internal("Rush", 0, 1, StatModifier.Add(StatType.AttackSpeed, 5000)), SimTime.FromSeconds(1));
        Assert.Equal(999, rushed.SwingRate(SimTime.FromSeconds(1)), 9);
    }

    [Fact]
    public void Crowd_Control_Immunity_Is_Effect_142_Or_120_Among_A_Creatures_Passives_And_A_Boss_With_No_Creature()
    {
        var bosses = GameCreatures.All.Where(c => c.Rank == CreatureRank.Boss).ToList();
        Assert.Equal(36, bosses.Count);
        Assert.Equal(33, bosses.Count(b => CrowdControlImmunity.Of(b, boss: true)));
        Assert.Equal([79, 140, 270], bosses.Where(b => !CrowdControlImmunity.Of(b, boss: true)).Select(b => b.Id).Order());
        Assert.Equal(62, GameCreatures.All.Count(c => c.Rank != CreatureRank.Boss && CrowdControlImmunity.Of(c, boss: false)));
        Assert.True(CrowdControlImmunity.Of(null, boss: true));
        Assert.False(CrowdControlImmunity.Of(null, boss: false));
    }
}
