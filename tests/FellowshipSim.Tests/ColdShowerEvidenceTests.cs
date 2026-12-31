using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Rime.Abilities;
using FellowshipSim.Core.Heroes.Rime.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class ColdShowerEvidenceTests
{
    private const int PlayerId = 1;

    private static LogAura IcyFlowEvent(double time, LogAuraType type, int? stack = null) => new()
    {
        Time = time,
        AbilityId = IcyFlow.Buff.LogId,
        Type = type,
        Stack = stack,
        Source = new UnitRef(PlayerId, 0),
        Target = new UnitRef(PlayerId, 0),
    };

    private static bool[] Rolls(double[] tickTimes, LogAura[] auras, params ReplayCommand[] casts)
    {
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Rime", PrimaryStat = 1000 });
        var ctx = new SimulationContext(hero);
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        var script = new ReplayScript { Player = new ReplayPlayer { Id = PlayerId, Hero = "Rime" } };
        script.Observations.Auras.AddRange(auras);
        script.Commands.AddRange(casts);
        var options = new ReplayOptions();
        var log = new LogOutcomeSource(script, options, new HitLedger([]), new ReplayVerifier(script, options, hero));
        return tickTimes.Select(time =>
        {
            ctx.RunUntil(SimTime.FromSeconds(time));
            return log.RollProc(ColdShower.IcyFlowProcKey, 0.07, ctx);
        }).ToArray();
    }

    [Fact]
    public void Each_Icy_Flow_Stack_Lost_At_A_Tick_Proves_One_Comet()
    {
        LogAura[] auras =
        [
            IcyFlowEvent(0.2, LogAuraType.ApplyBuff),
            IcyFlowEvent(0.5, LogAuraType.ApplyBuffStack, stack: 2),
            IcyFlowEvent(1.4, LogAuraType.RemoveBuffStack, stack: 1),
            IcyFlowEvent(1.8, LogAuraType.RemoveBuff),
        ];

        Assert.Equal([false, true, false, true], Rolls([1.0, 1.4, 1.401, 1.8], auras));
    }

    [Theory]
    [InlineData(IceComet.AbilityId)]
    [InlineData(RisingTalons.AbilityId)]
    [InlineData(GlacialBlast.AbilityId)]
    [InlineData(TalonStrike.AbilityId)]
    public void A_Stack_Used_By_A_Cast_Spender_Proves_No_Comet(int abilityId)
    {
        LogAura[] auras = [IcyFlowEvent(0.2, LogAuraType.ApplyBuff), IcyFlowEvent(1.401, LogAuraType.RemoveBuff)];
        var cast = new ReplayCommand { Time = 1.4, Kind = CommandKind.Cast, AbilityId = abilityId };

        Assert.Equal([false], Rolls([1.4], auras, cast));
    }

    [Fact]
    public void A_Cast_Of_Another_Ability_Leaves_The_Proof()
    {
        LogAura[] auras = [IcyFlowEvent(0.2, LogAuraType.ApplyBuff), IcyFlowEvent(1.401, LogAuraType.RemoveBuff)];
        var cast = new ReplayCommand { Time = 1.4, Kind = CommandKind.Cast, AbilityId = ColdSnap.AbilityId };

        Assert.Equal([true], Rolls([1.4], auras, cast));
    }

    [Fact]
    public void A_Stack_Lost_10_Milliseconds_From_A_Tick_Proves_No_Comet()
    {
        LogAura[] auras = [IcyFlowEvent(0.2, LogAuraType.ApplyBuff), IcyFlowEvent(1.41, LogAuraType.RemoveBuff)];

        Assert.Equal([false], Rolls([1.4], auras));
    }
}
