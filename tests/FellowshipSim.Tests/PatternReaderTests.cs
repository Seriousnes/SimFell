using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Heroes.Meiko.Abilities;
using FellowshipSim.Core.Heroes.Sylvie.Abilities;
using FellowshipSim.Core.Heroes.Sylvie.Talents;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class PatternReaderTests(ITestOutputHelper output)
{
    private static string? Path(string fight)
    {
        var path = System.IO.Path.Combine(TestPaths.RepositoryRoot, "data", "fights", $"{fight}.raw.json");
        return File.Exists(path) ? path : null;
    }

    private readonly record struct RateSums(double Log, double Pattern);

    private readonly record struct BaseHit(IncomingHitPhase Phase, int Target, bool Landed, double Base);

    private readonly record struct PhaseTarget(IncomingHitPhase Phase, int Target);

    private readonly record struct EnemyDebuff(EnemyInstance Enemy, int LogId);

    private readonly record struct HitKey(IncomingHitPhase Phase, int Target, bool Landed) : IComparable<HitKey>
    {
        public int CompareTo(HitKey other) =>
            Phase != other.Phase ? Phase.CompareTo(other.Phase) : Target != other.Target ? Target.CompareTo(other.Target) : Landed.CompareTo(other.Landed);
    }

    private readonly record struct CastShape(IncomingHitTarget Target, int Count);

    private static RateSums Rates(PatternReading reading)
    {
        var seconds = reading.Seconds(IncomingHitPhase.Any);
        return new RateSums(reading.Groups.Sum(g => g.BaseAmount) / seconds,
            reading.Kinds().Sum(k => reading.PatternRate(k) * reading.Seconds(k.Phase)) / seconds);
    }

    [Theory]
    [InlineData("6MzG2Ffjq1Hb7ZcL_fight7")]
    [InlineData("KXvaNWGpZqRVwQ6g_fight13")]
    [InlineData("PCyzqnLDHxkdfwFB_fight15")]
    [InlineData("8N9xTJktWgZXKmwq_fight1")]
    public void A_Fights_Pattern_Has_The_Logs_Base_Damage_A_Second(string fight)
    {
        if (Path(fight) is not { } path)
        {
            output.WriteLine($"No {fight}.");
            return;
        }
        var reading = PatternReader.Read(File.ReadAllBytes(path), fight: fight);
        var (log, pattern) = Rates(reading);
        output.WriteLine($"{fight}: boss {reading.BossSeconds:F1} s, trash {reading.TrashSeconds:F1} s; log {log:F2}, pattern {pattern:F2} ({pattern / log:F5})");
        foreach (var hitGroup in reading.Groups) output.WriteLine($"  {hitGroup.Phase} {hitGroup.Name} {hitGroup.Target} {hitGroup.Count}: {hitGroup.Hits} hits, {hitGroup.Casts} casts");
        foreach (var kind in reading.Kinds()) output.WriteLine($"  {IncomingHitLine.Format(kind)}");
        Assert.InRange(pattern / log, 0.98, 1.02);
    }

    [Fact]
    public void The_Reader_Finds_The_Kinds_Of_6MzG2Ffjq1Hb7ZcL_Fight_7()
    {
        if (Path("6MzG2Ffjq1Hb7ZcL_fight7") is not { } path) return;
        var reading = PatternReader.Read(File.ReadAllBytes(path));
        var kinds = reading.Kinds();
        output.WriteLine(string.Join("\n", kinds.Select(IncomingHitLine.Format)));
        foreach (var hitGroup in reading.Groups) output.WriteLine($"{hitGroup.Phase} {hitGroup.Name} {hitGroup.Target} {hitGroup.Count}: {hitGroup.Hits} hits, {hitGroup.Casts} casts");
        string Line(string kind, IncomingHitTarget target, IncomingHitPhase phase) => PatternReader.LineName(kind, target, 1, phase, null);
        string KindOf(IncomingHitKind kind) => reading.Groups.First(g => PatternReading.LineNameOf(g) == kind.Name).Name;
        Assert.Contains(kinds, k => k.Name == Line(PatternReader.AutoAttack, IncomingHitTarget.Tank, IncomingHitPhase.Trash));
        Assert.Contains(kinds, k => k.Name == Line(PatternReader.Aoe, IncomingHitTarget.All, IncomingHitPhase.Boss));
        Assert.Contains(kinds, k => k.Name == Line(PatternReader.PhysicalHit, IncomingHitTarget.Tank, IncomingHitPhase.Boss));
        Assert.All(kinds, k => Assert.Contains(KindOf(k), PatternReader.KindNames));
        Assert.Equal(kinds.Count, kinds.Select(k => k.Name).Distinct().Count());
        Assert.All(kinds, k => Assert.NotEqual(IncomingHitPhase.Any, k.Phase));
        Assert.All(kinds.Where(k => KindOf(k) == PatternReader.Dot), k => Assert.True(k.Periodic));
        Assert.All(kinds.Where(k => KindOf(k) == PatternReader.Aoe), k => Assert.Equal(IncomingHitTarget.All, k.Target));
        Assert.All(kinds.Where(k => KindOf(k) == PatternReader.TankBuster), k => Assert.True(k.Amount >= PatternReader.TankBusterBaseAmount));
    }

    private static readonly Dictionary<int, double> EnfeebledAndRootsap = new()
    {
        [LogIds.Effect(SpiritedVortex.EnfeebledEffectId)] = 0.9,
        [LogIds.Effect(EnfeeblingRootsap.DebuffEffectId)] = 0.8,
    };

    private static readonly Dictionary<int, double> RowdyRootsapSpeed = new()
    {
        [LogIds.Effect(RowdyRootsap.DebuffEffectId)] = 0.5,
    };

    private readonly record struct Swing(double Seconds, int Target);

    private static List<Swing> SlowedSwings(byte[] raw)
    {
        var head = RawFightHead.Read(raw);
        var start = RawFightValue.Num(head["fight"]["startTime"]);
        var creatureOf = head["fight"]["enemyNPCs"].Items.ToDictionary(n => (int)RawFightValue.Num(n["id"]), n => (int)RawFightValue.Num(n["gameID"]));
        var slowed = new HashSet<EnemyInstance>();
        var swings = new List<Swing>();
        RawEvents.ForEach(raw, head.EventsStart, (in RawEvent e) =>
        {
            if (e.TargetId is { } debuffed && RowdyRootsapSpeed.ContainsKey((int)e.AbilityGameId))
            {
                if (e.Type is RawEventType.ApplyDebuff or RawEventType.RefreshDebuff) slowed.Add(new EnemyInstance(debuffed, e.TargetInstance));
                else if (e.Type == RawEventType.RemoveDebuff) slowed.Remove(new EnemyInstance(debuffed, e.TargetInstance));
                return;
            }
            if (e.Type != RawEventType.Damage || e.SourceId is not { } source || e.TargetId is not { } target) return;
            if (!slowed.Contains(new EnemyInstance(source, e.SourceInstance))) return;
            var ability = (long)e.AbilityGameId;
            if (GameCreatures.ById(creatureOf.GetValueOrDefault(source)) is not { } creature
                || !creature.Abilities.Any(s => s.AutoAttack && s.AbilityId == ability)) return;
            swings.Add(new Swing(Math.Round((e.Timestamp - start) / 1000, 6), target));
        });
        return swings;
    }

    [Theory]
    [InlineData("Z1KpFzgALDNTjrGx_fight7")]
    [InlineData("zyVWqf3r9h2PXFZw_fight15")]
    public void A_Swing_Under_Rowdy_Rootsap_Counts_Twice_In_Its_Lines_Rate_At_Its_Own_Amount(string fight)
    {
        if (Path(fight) is not { } path) return;
        var raw = File.ReadAllBytes(path);
        var swings = SlowedSwings(raw);
        Assert.NotEmpty(swings);
        var reading = PatternReader.Read(raw);
        var matched = 0;
        foreach (var group in reading.Groups)
        {
            if (group.Name != PatternReader.AutoAttack)
            {
                Assert.Equal(group.BaseAmount, group.RateAmount, 6);
                continue;
            }
            var left = swings.CountBy(s => s).ToDictionary(p => p.Key, p => p.Value);
            var extra = 0.0;
            foreach (var hit in group.CastList.SelectMany(c => c.Hits))
            {
                var swing = new Swing(Math.Round(hit.Seconds, 6), hit.Target);
                if (left.GetValueOrDefault(swing) == 0) continue;
                left[swing]--;
                matched++;
                extra += hit.Base * (1 / 0.5 - 1);
            }
            Assert.Equal(group.BaseAmount + extra, group.RateAmount, 6);
        }
        output.WriteLine($"{fight}: {swings.Count} swings under Rowdy Rootsap, {matched} in the auto-attack lines");
        Assert.True(matched > 0);
    }

    private static List<BaseHit> LoggedHits(byte[] raw, double damageScale)
    {
        var head = RawFightHead.Read(raw);
        var start = RawFightValue.Num(head["fight"]["startTime"]);
        var members = FightParty.Read(raw).Members.Select(m => m.ActorId).ToHashSet();
        var enemies = head["fight"]["enemyNPCs"].Items.Select(n => (int)RawFightValue.Num(n["id"])).ToHashSet();
        var (boss, combat, _) = PatternReader.PhaseWindows(raw);
        var hits = new List<BaseHit>();
        var debuffs = new Dictionary<EnemyDebuff, double>();
        RawEvents.ForEach(raw, head.EventsStart, (in RawEvent e) =>
        {
            if (e.TargetId is { } debuffed && EnfeebledAndRootsap.TryGetValue((int)e.AbilityGameId, out var scale))
            {
                if (e.Type is RawEventType.ApplyDebuff or RawEventType.RefreshDebuff) debuffs[new EnemyDebuff(new EnemyInstance(debuffed, e.TargetInstance), (int)e.AbilityGameId)] = scale;
                else if (e.Type == RawEventType.RemoveDebuff) debuffs.Remove(new EnemyDebuff(new EnemyInstance(debuffed, e.TargetInstance), (int)e.AbilityGameId));
                return;
            }
            if (e.Type != RawEventType.Damage || e.SourceId is not { } source || e.TargetId is not { } target) return;
            if (!enemies.Contains(source) || !members.Contains(target) || (long)e.AbilityGameId == IncomingHitTerms.ThornsAbilityId) return;
            var at = (e.Timestamp - start) / 1000;
            bool In(IReadOnlyList<TimeWindow> windows) => windows.Any(w => at >= w.Start && at <= w.End);
            if (!In(combat)) return;
            var unmitigated = e.UnmitigatedAmount.IsNone ? 0 : double.Parse(e.UnmitigatedAmount.Of(raw), System.Globalization.CultureInfo.InvariantCulture);
            var avoided = e.HitType is (int)RawHitType.Miss or (int)RawHitType.Dodge or (int)RawHitType.Parry || unmitigated <= 0;
            var attacker = new EnemyInstance(source, e.SourceInstance);
            hits.Add(new BaseHit(In(boss) ? IncomingHitPhase.Boss : IncomingHitPhase.Trash, target, !avoided,
                unmitigated / damageScale / debuffs.Where(d => d.Key.Enemy == attacker).Aggregate(1.0, (product, d) => product * d.Value)));
        });
        return hits;
    }

    [Theory]
    [InlineData("6MzG2Ffjq1Hb7ZcL_fight7", 45.7, 1.0)]
    [InlineData("KXvaNWGpZqRVwQ6g_fight13", 47.94, 1.0)]
    [InlineData("PCyzqnLDHxkdfwFB_fight15", 41.55, 1.1)]
    [InlineData("8N9xTJktWgZXKmwq_fight1", 37.37, 1.0)]
    public void A_Fights_Groups_Have_Each_Logged_Hit_Once_At_Its_Base_Amount(string fight, double damageScale, double enemyPrimaryStat)
    {
        if (Path(fight) is not { } path) return;
        var raw = File.ReadAllBytes(path);
        var reading = PatternReader.Read(raw);
        output.WriteLine(string.Join("; ", reading.Groups.Select(g => $"{g.Phase} {g.Name} {g.Target} {g.Count} {g.Hits}/{g.Casts}")));
        var logged = LoggedHits(raw, damageScale * enemyPrimaryStat);
        Assert.NotEmpty(logged);
        var read = reading.Groups.SelectMany(g => g.CastList.SelectMany(c => c.Hits.Select(h => new BaseHit(g.Phase, h.Target, !h.Avoided, h.Base)))).ToList();
        Assert.Equal(logged.CountBy(h => new HitKey(h.Phase, h.Target, h.Landed)).Order(Comparer), read.CountBy(h => new HitKey(h.Phase, h.Target, h.Landed)).Order(Comparer));
        foreach (var of in logged.Where(h => h.Landed).GroupBy(h => new PhaseTarget(h.Phase, h.Target)))
        {
            var found = read.Where(h => h.Landed && new PhaseTarget(h.Phase, h.Target) == of.Key).Select(h => h.Base).Order().ToList();
            Assert.All(of.Select(h => h.Base).Order().Zip(found), p => Assert.Equal(p.First, p.Second, 6));
        }
    }

    private static readonly Comparer<KeyValuePair<HitKey, int>> Comparer =
        Comparer<KeyValuePair<HitKey, int>>.Create((a, b) => a.Key.CompareTo(b.Key));

    [Theory]
    [InlineData("6MzG2Ffjq1Hb7ZcL_fight7")]
    [InlineData("KXvaNWGpZqRVwQ6g_fight13")]
    [InlineData("PCyzqnLDHxkdfwFB_fight15")]
    [InlineData("8N9xTJktWgZXKmwq_fight1")]
    public void A_Fights_Groups_Have_Their_Hits_And_Casts(string fight)
    {
        if (Path(fight) is not { } path) return;
        var raw = File.ReadAllBytes(path);
        var tank = FightParty.Read(raw).Members.First(m => GameHeroData.ByName(m.Hero)?.Role == Core.Domain.Role.Tank).ActorId;
        foreach (var hitGroup in PatternReader.Read(raw).Groups)
        {
            Assert.Equal(hitGroup.CastList.Count, hitGroup.Casts);
            Assert.Equal(hitGroup.CastList.Sum(c => c.Hits.Count), hitGroup.Hits);
            foreach (var cast in hitGroup.CastList)
            {
                var on = cast.Hits.Select(h => h.Target).Distinct().ToList();
                var (target, count) = on.Count >= 3 ? new CastShape(IncomingHitTarget.All, 1)
                    : on.Count == 1 && on[0] == tank ? new CastShape(IncomingHitTarget.Tank, 1)
                    : on.Contains(tank) ? new CastShape(IncomingHitTarget.Random, on.Count)
                    : new CastShape(IncomingHitTarget.NotTank, on.Count);
                Assert.Equal(target, hitGroup.Target);
                Assert.Equal(count, hitGroup.Count);
                if (hitGroup.Target == IncomingHitTarget.Tank && hitGroup.Name is PatternReader.TankBuster or PatternReader.PhysicalHit or PatternReader.Spell)
                    Assert.Equal(hitGroup.Name == PatternReader.TankBuster, cast.Hits.Average(h => h.Base) >= 1000);
                if (hitGroup.Name is not PatternReader.Dot) Assert.True(cast.Hits.Max(h => h.Seconds) - cast.Hits.Min(h => h.Seconds) <= 0.1 * cast.Hits.Count);
            }
        }
    }

    [Theory]
    [InlineData("6MzG2Ffjq1Hb7ZcL_fight7")]
    [InlineData("KXvaNWGpZqRVwQ6g_fight13")]
    [InlineData("PCyzqnLDHxkdfwFB_fight15")]
    [InlineData("8N9xTJktWgZXKmwq_fight1")]
    public void A_Fights_Lines_Have_The_Spreads_Of_Its_Amounts_And_Gaps(string fight)
    {
        if (Path(fight) is not { } path) return;
        var reading = PatternReader.Read(File.ReadAllBytes(path));
        var hosts = reading.Hosts();
        var kinds = reading.Kinds();
        foreach (var kind in kinds)
        {
            var host = reading.Folded().Keys.Single(g => PatternReading.LineNameOf(g) == kind.Name && g.Target == kind.Target && g.Phase == kind.Phase
                && (kind.Target is IncomingHitTarget.Tank or IncomingHitTarget.All || g.Count == kind.Count));
            var casts = hosts.Where(h => h.Value == host).SelectMany(h => h.Key.CastList).ToList();
            var landed = casts.SelectMany(c => c.Hits).Where(h => !h.Avoided).Select(h => h.Base).ToList();
            var gaps = casts.Select(c => c.PhaseSeconds).Order().Zip(casts.Select(c => c.PhaseSeconds).Order().Skip(1), (a, b) => b - a).ToList();
            var coefficientOfVariation = PatternReading.CoefficientOfVariation(gaps);
            output.WriteLine($"{IncomingHitLine.Format(kind)}: {landed.Count} landed, amounts CV {PatternReading.CoefficientOfVariation(landed):F3}, {gaps.Count} gaps, CV {coefficientOfVariation:F3}");
            if (!(kind.Periodic && kind.Interval == kind.Duration)) Assert.Equal(Math.Round(landed.Average(), 1), kind.Amount, 1);
            Assert.Equal(Math.Round(Math.Min(2, 2 * Math.Sqrt(3) * PatternReading.CoefficientOfVariation(landed)), 2), kind.Spread);
            Assert.Equal(gaps.Count >= 2 ? Math.Round(Math.Min(3, Math.Sqrt(Math.Log(1 + coefficientOfVariation * coefficientOfVariation))), 2) : null, kind.IntervalSigma);
        }
        Assert.Contains(kinds, k => k.Spread > 0);
        Assert.Contains(kinds, k => k.IntervalSigma > 0);
    }

    [Fact]
    public void FromFight_Writes_The_Lines_Beside_The_Dungeon_And_The_Party()
    {
        if (Path("PCyzqnLDHxkdfwFB_fight15") is not { } path) return;
        var raw = File.ReadAllBytes(path);
        var xavian = XavianDefensiveSimTests.XavianOf(raw).ActorId;
        var character = new SimcProfile(new CharacterBuild { Hero = "Xavian", Name = "x", PrimaryStat = 200, Stamina = 500 }, "actions=auto_attack\n");
        var profile = SimProfile.FromFight(character, new SimSettings(10, 300, IncomingDamage: true, Pattern: DamagePattern.Default with { Scale = 1.5 }), raw, xavian);
        var text = profile.Format();
        Assert.Empty(SimProfile.Problems(text));
        Assert.Equal(PatternReader.FromFight(raw, xavian), profile.Settings.Pattern!.Hits);
        Assert.Equal(1.5, profile.Settings.Pattern.Scale);
        Assert.Equal(profile.Settings.Pattern, SimProfile.Parse(text).Settings.Pattern);
        Assert.Equal(3, text.Split('\n').Count(l => l.StartsWith("party_member=")));
        Assert.Throws<ArgumentException>(() => PatternReader.FromFight(raw, 99_999));
    }

    [Fact]
    public void The_Default_List_Is_The_Readers_Over_The_36_Whole_Fight_Files_Of_ADR_0405()
    {
        var readings = DefaultPatternFights.Files().Select(f => PatternReader.Read(f.Raw, fight: System.IO.Path.GetFileName(f.Path))).ToList();
        output.WriteLine($"{readings.Count} files of {GamePatch.Current.Name}");
        if (readings.Count == 0) return;
        var all = PatternReading.Combine(readings);
        Assert.Equal(readings.Sum(r => r.BossSeconds), all.BossSeconds, 6);
        Assert.Equal(readings.Sum(r => r.TrashSeconds), all.TrashSeconds, 6);
        Assert.Equal(readings.Sum(r => r.Groups.Sum(g => g.Hits)), all.Groups.Sum(g => g.Hits));
        var (log, pattern) = Rates(all);
        output.WriteLine($"log {log:F2}, pattern {pattern:F2} ({pattern / log:F5})");
        Assert.InRange(pattern / log, 0.98, 1.02);
        Assert.Equal(11_079, (int)Math.Round(all.BossSeconds));
        Assert.Equal(19_512, (int)Math.Round(all.TrashSeconds));
        Assert.Equal(DamagePatternDefaults.Hits, all.Kinds());
    }
}
