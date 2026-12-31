using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Elarion.Abilities;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class EruptRollReplayTests
{
    [Fact]
    public void A_Salvo_Without_The_Barrage_Tag_Has_No_Proc_Count_And_No_Issue_In_An_Exact_Replay()
    {
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Elarion", PrimaryStat = 1000 });
        var ctx = new SimulationContext(hero);
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        var script = new ReplayScript { Player = new ReplayPlayer { Id = 1, Hero = "Elarion" } };
        var options = new ReplayOptions { StopOnFirstFailure = false };
        var verifier = new ReplayVerifier(script, options, hero);
        var log = new LogOutcomeSource(script, options, new HitLedger([]), verifier);

        var successes = Enumerable.Range(0, 1000).Count(_ => log.RollProc(LunarlightSalvo.UntaggedEruptProcKey, 0.25, ctx));

        Assert.InRange(successes, 200, 300);
        Assert.Empty(log.ProcStats);
        Assert.Empty(verifier.Issues);
        Assert.False(log.RollProc(LunarlightSalvo.EruptProcKey, 0.25, ctx));
        Assert.Equal(1, log.ProcStats[LunarlightSalvo.EruptProcKey].Rolls);
    }
}
