using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Aeona.Abilities;
using FellowshipSim.Core.Heroes.Aeona.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class AeonaQuickeningTests
{
    [Fact]
    public void Quickenings_ControlledRandomBool_Rolls_1_Less_0_9042456_To_The_Time_Shards_Since_The_Last_Proc()
    {
        var fight = new AeonaTalentFight([Quickening.TalentId]);
        fight.Forced[Quickening.ProcKey] = false;
        void Shard() => fight.Hero.TimeShard.Execute(fight.Ctx, fight.Enemy);
        Shard();
        Shard();
        fight.Forced[Quickening.ProcKey] = true;
        Shard();
        Shard();
        Shard();

        Assert.Equal([0.0958, 0.1823, 0.2606, 0.0958, 0.0958], fight.Procs.ChancesOf(Quickening.ProcKey).Select(chance => Math.Round(chance, 4)));
        Assert.Equal(2, fight.Hero.Auras.GetStacks(Quickening.Buff, fight.Now));
    }
}
