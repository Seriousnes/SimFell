using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Mara.Abilities;
using FellowshipSim.Core.Heroes.Mara.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class SeethingBurstLogTests
{
    private const int BurstLogId = 1131;
    private const int PoisonLogId = 1_001_716;
    private const int StealthLogId = 1_001_591;
    private const double BiteTime = 3.0;

    private static readonly UnitRef Player = new(1, 1);
    private static readonly UnitRef Dummy = new(100, 1);
    private static readonly UnitRef Other = new(101, 1);

    private static LogDamage Hit(int logId, double time, UnitRef target, double amount) =>
        new() { Time = time, AbilityId = logId, AbilityName = "Hit", Target = target, Amount = amount };

    private static LogAura Stealth(double time, LogAuraType type) =>
        new() { Time = time, Type = type, AbilityId = StealthLogId, AbilityName = "Brooding Shadows", Source = Player, Target = Player };

    private static ReplayCommand Cast(int abilityId, string name, double time) =>
        new() { Time = time, Kind = CommandKind.Cast, AbilityId = abilityId, AbilityName = name, Target = Dummy };

    private static ReplayResult Replay(double period, params LogDamage[] burstRows)
    {
        var character = Character();
        var ticks = Enumerable.Range(1, 3).Select(tick => Hit(PoisonLogId, BiteTime + tick * period, Dummy, 1000));
        var script = new ReplayScript
        {
            Schema = ReplayScript.SchemaVersion,
            ReportCode = "test",
            FightId = 1,
            FightName = "Test",
            DurationSeconds = BiteTime + 3.5 * period,
            Player = new ReplayPlayer { Id = Player.Id, Name = "Tester", Hero = "Mara" },
            Character = character,
            Commands =
            [
                new ReplayCommand { Time = 0.5, Kind = CommandKind.EnemyArise, Enemy = Dummy, Name = "Dummy", MaxHp = 1e9, Hp = 1e9 },
                new ReplayCommand { Time = 0.5, Kind = CommandKind.EnemyArise, Enemy = Other, Name = "Other", MaxHp = 1e9, Hp = 1e9 },
                Cast(BroodingShadows.AbilityId, "Brooding Shadows", 1.0),
                Cast(WidowsBite.AbilityId, "Widow's Bite", BiteTime),
            ],
            Observations = new ReplayObservations
            {
                Damage = [.. ticks.Concat(burstRows).OrderBy(hit => hit.Time)],
                Auras = [Stealth(1.0, LogAuraType.ApplyBuff), Stealth(BiteTime, LogAuraType.RemoveBuff)],
            },
        };
        return new ReplayDriver(ReplayDriver.CreateHero(script), script, new ReplayOptions { StopOnFirstFailure = false }).Run();
    }

    private static CharacterBuild Character() => new() { Hero = "Mara", PrimaryStat = 1000, Talents = [SeethingBurst.TalentId] };

    private static ProcRollStats Rolls(ReplayResult result) => Assert.Single(result.ProcStats, stats => stats.Key == "seething_burst");

    private static double Period() => 2.0 / (1.0 + HeroImporter.Import(Character()).GetHaste(SimTime.Zero));

    [Fact]
    public void A_Burst_Is_The_Hits_Of_1131_At_A_Seething_Poison_Tick()
    {
        var period = Period();
        var burstTime = BiteTime + 2 * period;
        var result = Replay(period, Hit(BurstLogId, burstTime, Dummy, 1500), Hit(BurstLogId, burstTime, Other, 1500));

        Assert.Equal(1, Rolls(result).Procs);
        Assert.Equal(2, result.AllHits.Count(hit => hit.AbilityId == BurstLogId && hit.LandedTime.HasValue && hit.Log != null));
    }

    [Fact]
    public void Ability_1131s_Own_Hits_Prove_And_Match_No_Burst()
    {
        var period = Period();
        var burstTime = BiteTime + 2 * period;
        var result = Replay(period,
            Hit(BurstLogId, BiteTime + period + 0.1, Dummy, 0), Hit(BurstLogId, burstTime - 0.1, Dummy, 0),
            Hit(BurstLogId, burstTime, Dummy, 1500), Hit(BurstLogId, burstTime + 0.1, Other, 0));

        Assert.Equal(1, Rolls(result).Procs);
        var matched = Assert.Single(result.AllHits, hit => hit.AbilityId == BurstLogId && hit.LandedTime.HasValue && hit.Log != null);
        Assert.Equal(burstTime, matched.Log!.Time);
        Assert.Equal(1500, matched.Log.Amount);
    }
}
