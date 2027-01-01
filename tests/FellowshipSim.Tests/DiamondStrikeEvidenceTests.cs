using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Customization.Aspects;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class DiamondStrikeEvidenceTests
{
    private readonly record struct HealReplay(LogOutcomeSource Log, SimulationContext Context, ReplayVerifier Verifier)
    {
        public bool Roll(PartyMember member, double chance) => Log.RollProc(DiamondStrike.HealProcKey, chance, Context, member: member);
    }

    private static HealReplay Replay()
    {
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Sylvie", PrimaryStat = 1000 });
        var ctx = new SimulationContext(hero);
        ctx.MakeParty([new PartyMemberSpec("Ally", Role.Dps, "Rime", 500, 0)]);
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        var script = new ReplayScript { Player = new ReplayPlayer { Id = 1, Hero = "Sylvie" } };
        var options = new ReplayOptions();
        var verifier = new ReplayVerifier(script, options, hero);
        var log = new LogOutcomeSource(script, options, new HitLedger([]), verifier)
        {
            HealTargetIds = new Dictionary<PartyMember, int> { [ctx.HeroMember] = 1, [ctx.Party[1]] = 2 },
            LogHeals = [new LogHeal { Time = 1.0, AbilityId = 1000094, Source = 1, Target = 2, Amount = 100 }],
        };
        return new HealReplay(log, ctx, verifier);
    }

    [Fact]
    public void A_Logged_Heal_1000094_Proves_One_Proc_On_The_Healed_Member()
    {
        var fight = Replay();
        var member = fight.Context.Party[1];

        Assert.False(fight.Roll(member, 0.1));
        fight.Context.RunUntil(SimTime.FromSeconds(1.0));
        Assert.False(fight.Roll(fight.Context.HeroMember, 0.1));
        Assert.True(fight.Roll(member, 0.1));
        Assert.False(fight.Roll(member, 0.1));
    }

    [Fact]
    public void A_Logged_Heal_1000094_On_The_Second_Member_Of_An_Area_Heal_Has_The_Chance_Of_The_Areas_First_Roll()
    {
        var fight = Replay();
        fight.Context.RunUntil(SimTime.FromSeconds(1.0));

        Assert.False(fight.Roll(fight.Context.HeroMember, 0.1));
        Assert.True(fight.Roll(fight.Context.Party[1], 0.0));

        Assert.Empty(fight.Verifier.Issues);
    }
}
