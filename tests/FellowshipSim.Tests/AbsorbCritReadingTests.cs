using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class AbsorbCritReadingTests(ITestOutputHelper output)
{
    private static double? Half(int _) => 0.5;

    [Fact]
    public void A_Fall_With_No_Crit_Reads_No_Crit()
    {
        var crits = AbsorbCritReading.Read([new(1_001_321, 4894), new(1_002_551, 4894)], 17353, 12458, Half);
        Assert.NotNull(crits);
        Assert.False(crits[1_001_321]);
        Assert.False(crits[1_002_551]);
    }

    [Fact]
    public void A_Fall_Of_A_Quarter_Reads_The_Crit()
    {
        var crits = AbsorbCritReading.Read([new(1, 4000), new(2, 1000)], 10000, 10000 - 4000 * 0.25 - 1000 * 0.5, Half);
        Assert.NotNull(crits);
        Assert.True(crits[1]);
        Assert.False(crits[2]);
    }

    [Fact]
    public void Equal_Parts_With_One_Crit_Leave_Both_Open()
    {
        var crits = AbsorbCritReading.Read([new(1, 2000), new(2, 2000)], 10000, 10000 - 2000 * 0.25 - 2000 * 0.5, Half);
        Assert.NotNull(crits);
        Assert.Empty(crits);
    }

    [Fact]
    public void An_Absorb_With_No_Scaler_Or_No_Fit_Reads_Nothing()
    {
        Assert.Null(AbsorbCritReading.Read([new(1, 2000)], 10000, 9000, _ => null));
        Assert.Null(AbsorbCritReading.Read([new(1, 2000)], 10000, 9700, Half));
    }

    [Theory]
    [InlineData("Helena")]
    [InlineData("Xavian")]
    public async Task The_Exact_Replay_Has_The_Logs_Absorb_Crits(string heroName)
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        var compared = 0;
        var disagreements = new List<CritDisagreement>();
        var fights = LogTestFights.Of(heroName);
        foreach (var (reportCode, fightId, playerId) in fights)
        {
            var raw = await library.GetRawFightBytesAsync(null, reportCode, fightId, playerId);
            foreach (var player in ReplayScriptBuilder.Players(raw).Where(p => p.Id == playerId && p.Hero.Equals(heroName, StringComparison.OrdinalIgnoreCase)))
            {
                var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, player.Id));
                if (script.FightDate is not { } date || !GamePatch.Current.Covers(date, null) || script.Character == null) continue;
                var hero = ReplayDriver.CreateHero(script);
                var hits = new List<AbsorbHit>();
                Dictionary<int, double> parts = new();
                Dictionary<int, AbsorbPool> before = new();
                Dictionary<int, AbsorbPool> Pools(SimulationContext context) => context.HeroMember.Absorbs
                    .Where(a => a.IsActive(context.CurrentTime) && ReferenceEquals(a.Caster, hero))
                    .GroupBy(a => LogIds.Effect(a.EffectId)).ToDictionary(g => g.Key, g => new AbsorbPool(g.Sum(a => a.Amount), g.First().ConsumptionScaler));
                var open = false;
                hero.OnIncomingHit += (_, c) => { before = Pools(c); parts = new(); open = true; };
                hero.OnAbsorbed += (absorb, member, amount, c) =>
                {
                    if (open && ReferenceEquals(member, c.HeroMember)) parts[LogIds.Effect(absorb.EffectId)] = parts.GetValueOrDefault(LogIds.Effect(absorb.EffectId)) + amount;
                };
                hero.OnDamageTaken += (_, _, c) => { open = false; hits.Add(new AbsorbHit(before, Pools(c).ToDictionary(p => p.Key, p => p.Value.Amount), parts)); };
                var result = new ReplayDriver(hero, script, new ReplayOptions { StopOnFirstFailure = false }).Run();
                Assert.Equal(result.HitsTaken.Count, hits.Count);
                var logParts = HealthReplay.PairAbsorbed(script, new ReplayOptions().AbsorbedPairSeconds);
                for (var i = 0; i < hits.Count; i++)
                {
                    var hit = result.HitsTaken[i].Log;
                    if (hit.AbsorbBefore is not > 0 || hit.AbsorbLeft is not > 0 || hits[i].Parts.Count != 1) continue;
                    var id = hits[i].Parts.Keys.First();
                    if (!logParts.TryGetValue(hit, out var logged)) continue;
                    if (logged.Any(a => a.AbilityId != id) || logged.Any(a => a.Source != playerId)) continue;
                    if (!hits[i].Before.TryGetValue(id, out var pool) || !hits[i].After.TryGetValue(id, out var poolAfter)) continue;
                    var reading = AbsorbCritReading.Read([new AbsorbPart(id, logged.Sum(a => a.Amount))], hit.AbsorbBefore.Value, hit.AbsorbLeft.Value, _ => pool.Scaler);
                    if (reading == null || !reading.TryGetValue(id, out var logCrit)) continue;
                    var logFactor = logCrit ? DamageTakenFormula.AbsorbDeductionCritScaler : 1.0;
                    var engineFactor = (pool.Amount - poolAfter) / (hits[i].Parts[id] * pool.Scaler);
                    compared++;
                    if (Math.Abs(engineFactor - logFactor) > Tolerance.Rounding) disagreements.Add(new CritDisagreement($"{reportCode} fight {fightId}", hit.Time, hit.AbilityName, logFactor, engineFactor));
                }
            }
        }
        output.WriteLine($"{heroName}: hits whose log settles the crit {compared}, engine factor not the log's {disagreements.Count}");
        Assert.True(fights.Count == 0 || compared > 0, $"{heroName}: no hit of the listed fights has a crit the log settles");
        Assert.True(disagreements.Count == 0, LogDisagreements.Message($"{heroName}'s absorb deduction factors", compared, disagreements));
    }

    private readonly record struct CritDisagreement(string Fight, double Time, string Ability, double LogFactor, double EngineFactor)
    {
        public override string ToString() => $"{Fight} @ {Time:F3} {Ability}: log factor {LogFactor}, engine factor {EngineFactor:F4}";
    }

    private readonly record struct AbsorbPool(double Amount, double Scaler);

    private readonly record struct AbsorbHit(Dictionary<int, AbsorbPool> Before, Dictionary<int, double> After, Dictionary<int, double> Parts);
}
