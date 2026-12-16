using FellowshipSim.Core.Domain;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class NaturalSelectionLogTests(ITestOutputHelper output)
{
    public const double LoggedMaxHealthTolerance = 1.0;

    private readonly record struct AbsenceSpan(double From, double To);

    private readonly record struct MaxHealthDisagreement(string Fight, double Time, double LogMax, double EngineMax)
    {
        public override string ToString() => $"{Fight} @ {Time:F3}: log max health {LogMax:F0}, engine {EngineMax:F1}";
    }

    [Theory]
    [InlineData("Helena", 138)]
    [InlineData("Meiko", 208)]
    public async Task The_Max_Health_Follows_Natural_Selection(string heroName, int expectedInSpans)
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        var logId = LogIds.Effect(PartyBuffs.NaturalSelectionEffectId);
        var inSpans = 0;
        var disagreements = new List<MaxHealthDisagreement>();
        var firstIsRemoval = 0;
        var players = 0;
        foreach (var (reportCode, fightId, playerId) in LogTestFights.Of(heroName))
        {
            var raw = await library.GetRawFightBytesAsync(null, reportCode, fightId, playerId);
            foreach (var player in ReplayScriptBuilder.Players(raw).Where(p => p.Id == playerId && p.Hero.Equals(heroName, StringComparison.OrdinalIgnoreCase)))
            {
                var script = ReplayScript.FromJson(ReplayScriptBuilder.Build(raw, player.Id));
                if (script.FightDate is not { } date || !GamePatch.Current.Covers(date, null) || script.Character == null) continue;
                var events = script.Commands.Where(c => c.Kind == CommandKind.ExternalAura && c.AbilityId == logId && c.Target?.Id == playerId).OrderBy(c => c.Time).ToList();
                if (events.Count == 0) continue;
                players++;
                if (events[0].AuraEventType == LogAuraType.RemoveBuff) firstIsRemoval++;
                var spans = new List<AbsenceSpan>();
                for (var i = 0; i < events.Count; i++)
                {
                    if (events[i].AuraEventType != LogAuraType.RemoveBuff) continue;
                    var back = events.Skip(i + 1).FirstOrDefault(c => c.AuraEventType == LogAuraType.ApplyBuff);
                    spans.Add(new(events[i].Time, back?.Time ?? double.PositiveInfinity));
                }
                var hero = ReplayDriver.CreateHero(script);
                var result = new ReplayDriver(hero, script, new ReplayOptions { StopOnFirstFailure = false }).Run();
                foreach (var reading in result.HealthReadings.Where(r => spans.Any(s => r.Time > s.From + 0.0005 && r.Time < s.To - 0.0005)))
                {
                    inSpans++;
                    if (Math.Abs(reading.EngineMax - reading.LogMax) > LoggedMaxHealthTolerance) disagreements.Add(new MaxHealthDisagreement($"{reportCode} fight {fightId}", reading.Time, reading.LogMax, reading.EngineMax));
                }
            }
        }
        output.WriteLine($"{heroName}: players with Natural Selection {players}, first event a removal {firstIsRemoval}; readings in its spans {inSpans}, max health not the log's {disagreements.Count}");
        if (players == 0) return;
        Assert.Equal(players, firstIsRemoval);
        Assert.Equal(expectedInSpans, inSpans);
        Assert.True(disagreements.Count == 0, LogDisagreements.Message($"{heroName}'s max health without Natural Selection", inSpans, disagreements));
    }
}
