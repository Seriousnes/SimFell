using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class StrikesFromBehindTests
{
    private const int DamageLogId = 77;

    private const int DodgeHitType = 7;

    private static SimulationContext Context(HeroPosition position)
    {
        var hero = HeroImporter.Import(new CharacterBuild { Hero = "Tariq", PrimaryStat = 1000 });
        hero.Position = position;
        return new SimulationContext(hero);
    }

    private static bool Replayed(bool freeDice, HeroPosition position, double hitTime, bool? fromBehind, int? hitType = null, int instance = 1)
    {
        var ctx = Context(position);
        var enemy = ctx.AddEnemy(100, 1, "Dummy", 1e12);
        var script = new ReplayScript { Player = new ReplayPlayer { Id = 1, Hero = "Tariq" } };
        script.Observations.Damage.Add(new LogDamage
        {
            Time = hitTime, AbilityId = DamageLogId, AbilityName = "Hit", Target = new UnitRef(100, instance), FromBehind = fromBehind, HitType = hitType,
        });
        var options = new ReplayOptions();
        IOutcomeSource outcomes = freeDice
            ? new FreeDiceOutcomeSource(script, new SimulationRng(1), options)
            : new LogOutcomeSource(script, options, new HitLedger(script.Observations.Damage), new ReplayVerifier(script, options, ctx.Player));
        return outcomes.StrikesFromBehind(DamageLogId, enemy, ctx);
    }

    [Theory]
    [InlineData(HeroPosition.Front, false)]
    [InlineData(HeroPosition.Back, true)]
    public void A_Sims_Hit_Is_From_The_Heros_Position(HeroPosition position, bool behind)
    {
        var ctx = Context(position);
        Assert.Equal(behind, ctx.Outcomes.StrikesFromBehind(DamageLogId, ctx.AddEnemy(100, 1, "Dummy", 1e12), ctx));
        Assert.Equal(behind, new RandomOutcomeSource(new SimulationRng(1)).StrikesFromBehind(DamageLogId, ctx.AllEnemies[0], ctx));
    }

    [Theory]
    [InlineData(false, HeroPosition.Back, false)]
    [InlineData(false, HeroPosition.Front, true)]
    [InlineData(true, HeroPosition.Back, false)]
    [InlineData(true, HeroPosition.Front, true)]
    public void A_Replayed_Hit_Is_From_Its_Logged_Side(bool freeDice, HeroPosition position, bool fromBehind) =>
        Assert.Equal(fromBehind, Replayed(freeDice, position, 0.0, fromBehind));

    [Theory]
    [InlineData(false, HeroPosition.Back)]
    [InlineData(false, HeroPosition.Front)]
    [InlineData(true, HeroPosition.Back)]
    [InlineData(true, HeroPosition.Front)]
    public void A_Replayed_Hit_With_No_Logged_Side_Is_From_The_Heros_Position(bool freeDice, HeroPosition position)
    {
        var back = position == HeroPosition.Back;
        Assert.Equal(back, Replayed(freeDice, position, 0.0, fromBehind: null));
        Assert.Equal(back, Replayed(freeDice, position, 1.0, fromBehind: !back));
        Assert.Equal(back, Replayed(freeDice, position, 0.0, fromBehind: !back, instance: 2));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Logged_Dodge_With_No_Side_Is_From_The_Front_Since_No_Enemy_Dodges_An_Attack_From_Behind(bool freeDice) =>
        Assert.False(Replayed(freeDice, HeroPosition.Back, 0.0, fromBehind: null, DodgeHitType));
}
