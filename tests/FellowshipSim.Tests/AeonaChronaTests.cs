using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Aeona.Abilities;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class AeonaChronaTests
{
    private static readonly ProcKey[] ChronaCrits = [TimeShard.ChronaCritKey, TemporalBarrage.ChronaCritKey, EchoesOfRuin.ChronaCritKey];

    private static double Gained(string ability, bool chronaCrit, bool hitCrit, double seconds = 0.0)
    {
        var fight = StepFights.Of("Aeona");
        fight.Hero.Auras.Apply(AuraDef.Internal("Test Critical Strike", 0, modifiers: StatModifier.Add(StatType.CritChance, 0.05)), SimTime.Zero);
        fight.ForceProcs(key => ChronaCrits.Contains(key) ? chronaCrit : key == Hero.SpiritRefundProc ? false : null);
        fight.Cast(ability, crit: hitCrit);
        fight.Wait(seconds);
        return ((Aeona)fight.Hero).ChronaHeld;
    }

    [Theory]
    [InlineData("Time Shard", 6, 9)]
    [InlineData("Echoes of Ruin", 6, 9)]
    public void LisaUtils_GainResourcesRollCrit_Rolls_The_Chrona_Apart_From_The_Hit(string ability, double normal, double crit)
    {
        Assert.Equal(normal, Gained(ability, chronaCrit: false, hitCrit: true));
        Assert.Equal(crit, Gained(ability, chronaCrit: true, hitCrit: false));
    }

    [Fact]
    public void Each_Of_Temporal_Barrages_5_Bolts_Rolls_Its_Chrona()
    {
        Assert.Equal(20, Gained("Temporal Barrage", chronaCrit: false, hitCrit: true, seconds: 3.0));
        Assert.Equal(30, Gained("Temporal Barrage", chronaCrit: true, hitCrit: false, seconds: 3.0));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_Entropys_Claim_Tick_Gives_6_Chrona_In_Logs_With_Or_Without_A_Crit(bool hitCrit) =>
        Assert.Equal(6, Gained("Entropy's Claim", chronaCrit: false, hitCrit: hitCrit));

    [Fact]
    public void LisaUtils_GainResourcesRollCrit_Rolls_One_Controlled_Stream_For_Time_Shard_Temporal_Barrage_And_Echoes_Of_Ruin()
    {
        var fight = new AeonaTalentFight();
        foreach (var key in ChronaCrits) fight.Forced[key] = false;
        fight.Change(StatType.CritChance, 0.25 - fight.Hero.CritChance(fight.Now));

        fight.Hero.TimeShard.Execute(fight.Ctx, fight.Enemy);
        fight.Hero.EchoesOfRuin.Execute(fight.Ctx, fight.Enemy);
        fight.Hero.TemporalBarrage.Execute(fight.Ctx, fight.Enemy);

        double Chance(ProcKey key) => Math.Round(Assert.Single(fight.Procs.ChancesOf(key)), 4);
        Assert.Equal(0.0958, Chance(TimeShard.ChronaCritKey));
        Assert.Equal(0.1823, Chance(EchoesOfRuin.ChronaCritKey));
        Assert.Equal(0.2606, Chance(TemporalBarrage.ChronaCritKey));

        fight.Hero.ResetForIteration();
        fight.Hero.BeginFight(fight.Ctx);
        fight.Change(StatType.CritChance, 0.25 - fight.Hero.CritChance(fight.Now));
        fight.Hero.TimeShard.Execute(fight.Ctx, fight.Enemy);
        Assert.Equal(0.0958, Math.Round(fight.Procs.ChancesOf(TimeShard.ChronaCritKey)[^1], 4));
    }
}
