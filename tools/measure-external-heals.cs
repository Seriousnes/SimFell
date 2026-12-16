#:project ../src/FellowshipSim.Engine/FellowshipSim.Engine.csproj
#:property PublishAot=false
using System.Globalization;
using System.Text.Json;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;

var root = Path.GetDirectoryName((string)AppContext.GetData("EntryPointFileDirectoryPath")!)!;
const string DataFolder = "data";
const string FightsFolder = "fights";
var folder = Path.Combine(root, DataFolder, FightsFolder);
var lowest = 0;
var highest = int.MaxValue;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == LevelsOption)
    {
        var band = args[++i].Split(LevelSeparator);
        lowest = int.Parse(band[0], CultureInfo.InvariantCulture);
        highest = int.Parse(band[^1], CultureInfo.InvariantCulture);
    }
    else folder = args[i];
}
var files = Directory.GetFiles(folder, FightFilePattern).Where(f => !Path.GetFileName(f).Contains(SliceMarker)).Order(StringComparer.Ordinal).ToList();

var byHero = new SortedDictionary<string, Tally>(StringComparer.Ordinal);
foreach (var file in files)
{
    var bytes = File.ReadAllBytes(file);
    var party = FightParty.Read(bytes);
    using var doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = JsonDocumentMaxDepth });
    var rootElement = doc.RootElement;
    var players = rootElement.GetProperty(FightProperty).GetProperty(FriendlyPlayersProperty).EnumerateArray().Select(p => (int)p.GetDouble()).ToHashSet();
    var events = rootElement.GetProperty(EventsProperty);
    var level = 0;
    foreach (var logEvent in events.EnumerateArray())
    {
        if (Str(logEvent, TypeProperty) != DungeonStartType) continue;
        level = (int)Num(logEvent, LevelProperty);
        break;
    }
    var label = Path.GetFileName(file).Replace(RawFileSuffix, "");
    if (level < lowest || level > highest) continue;
    foreach (var tank in party.Members.Where(m => GameHeroData.ByName(m.Hero)?.Role == Role.Tank))
    {
        var tally = Measure(events, tank.ActorId, players);
        if (!byHero.TryGetValue(tank.Hero, out var all)) byHero[tank.Hero] = all = new Tally();
        all.Merge(tally);
        all.Fights++;
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"{label,-34} {tank.Hero,-7} level {level,2}  taken {tally.Loss / tally.Seconds,6:F0}/s  self {tally.SelfHeal / tally.Seconds,5:F0}/s  others {tally.OtherHeal / tally.Seconds,5:F0}/s + absorbs {tally.OtherAbsorb / tally.Seconds,5:F0}/s  mean health {tally.MeanShare,5:P1}  deaths {tally.Deaths}"));
    }
}

Console.WriteLine();
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"== By hero, levels {lowest}-{(highest == int.MaxValue ? MaxLevelText : highest.ToString(CultureInfo.InvariantCulture))}"));
var pooled = new Tally();
foreach (var (hero, tally) in byHero)
{
    pooled.Merge(tally);
    pooled.Fights += tally.Fights;
    Write(hero, tally);
}
Write(AllHeroesLabel, pooled);
return 0;

static void Write(string hero, Tally tally)
{
    var seconds = tally.Seconds;
    var external = tally.OtherHeal + tally.OtherAbsorb;
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{hero}: {tally.Fights} fights, {seconds:F0} s, deaths {tally.Deaths} ({(double)tally.Deaths / Math.Max(1, tally.Fights):F2} a fight)"));
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"   health loss {tally.Loss / seconds:F0}/s; self heals {tally.SelfHeal / seconds:F0}/s, overheal {Share(tally.SelfOverheal, tally.SelfHeal + tally.SelfOverheal):P1}; self absorbs {tally.SelfAbsorb / seconds:F0}/s"));
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"   others' heals {tally.OtherHeal / seconds:F0}/s, overheal {Share(tally.OtherOverheal, tally.OtherHeal + tally.OtherOverheal):P1}; others' absorbs {tally.OtherAbsorb / seconds:F0}/s"));
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"   others' heals / health loss {Share(tally.OtherHeal, tally.Loss):P1}; (heals + absorbs) / (health loss + absorbs) {Share(external, tally.Loss + tally.OtherAbsorb):P1}"));
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"   heals from others with amount above 0: {tally.OtherHeals / seconds:F2}/s, effective size {Share(tally.OtherHeal, tally.OtherHeals * tally.MeanMax):P1} of max health (mean max health {tally.MeanMax:F0})"));
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"   mean health {tally.MeanShare:P1}; time below 80% {Share(tally.Below[0], tally.AliveSeconds):P1}, below 50% {Share(tally.Below[1], tally.AliveSeconds):P1}, below 30% {Share(tally.Below[^1], tally.AliveSeconds):P1}"));
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"   others' effective heals / missing health seconds {Share(tally.OtherHeal, tally.DeficitSeconds):F3}/s; with absorbs {Share(external, tally.DeficitSeconds):F3}/s"));
    var before = tally.BeforeShares.Order().ToList();
    if (before.Count > 0)
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"   health before a heal from others: p10 {Quantile(before, Tenth):P1}, p25 {Quantile(before, Quarter):P1}, median {Quantile(before, Half):P1}, p75 {Quantile(before, ThreeQuarters):P1}, p90 {Quantile(before, NineTenths):P1}"));
    var covered = tally.CoveredShares.Order().ToList();
    if (covered.Count > 0)
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"   share of missing health a heal from others restores: p25 {Quantile(covered, Quarter):P1}, median {Quantile(covered, Half):P1}, p75 {Quantile(covered, ThreeQuarters):P1}, mean {covered.Average():P1}"));
    foreach (var (label, windows) in new[] { new WindowSet(IncomingLabel, tally.IncomingWindows), new WindowSet(SupportLabel, tally.SupportWindows) })
    {
        var sorted = windows.Order().ToList();
        if (sorted.Count > 0)
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"   {label} over 5 s windows, share of max health a second: median {Quantile(sorted, Half):P1}, p90 {Quantile(sorted, NineTenths):P1}, p99 {Quantile(sorted, NinetyNinth):P1}, max {sorted[^1]:P1}"));
    }
    Console.WriteLine("   below full health, others' effective heals (by health before the heal) and absorbs (by health the hit would leave), share of max health a second:");
    var weights = 0.0;
    var meanMissing = 0.0;
    var meanRate = 0.0;
    for (var b = 0; b < Bins; b++)
    {
        var heals = Share(tally.HealsByBin[b], tally.SecondsByBin[b]);
        var absorbs = Share(tally.AbsorbsByBin[b], tally.SecondsByBin[b]);
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"     {(double)b / Bins,4:P0}-{(double)(b + 1) / Bins,4:P0}: heals {heals,7:P1}, absorbs {absorbs,7:P1}, both {heals + absorbs,7:P1} over {tally.SecondsByBin[b],8:F0} s"));
        weights += tally.SecondsByBin[b];
        meanMissing += tally.SecondsByBin[b] * Missing(b);
        meanRate += tally.HealsByBin[b];
    }
    meanMissing = Share(meanMissing, weights);
    meanRate = Share(meanRate, weights);
    var covariance = 0.0;
    var variance = 0.0;
    for (var b = 0; b < Bins; b++)
    {
        var rate = Share(tally.HealsByBin[b], tally.SecondsByBin[b]);
        covariance += tally.SecondsByBin[b] * (Missing(b) - meanMissing) * (rate - meanRate);
        variance += tally.SecondsByBin[b] * (Missing(b) - meanMissing) * (Missing(b) - meanMissing);
    }
    var slope = Share(covariance, variance);
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"   heals below full health: time-weighted mean {meanRate:F4}, fit {meanRate - slope * meanMissing:F4} + {slope:F4} x missing share, share of max health a second; others' absorbs over damage before absorbs {Share(tally.OtherAbsorb, tally.Loss + tally.SelfAbsorb + tally.OtherAbsorb):P1}"));
    var gaps = tally.Gaps.Order().ToList();
    if (gaps.Count > 0)
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"   seconds from a health loss to the next heal from others: p25 {Quantile(gaps, Quarter):F3}, median {Quantile(gaps, Half):F3}, p75 {Quantile(gaps, ThreeQuarters):F3}"));
}

static Tally Measure(JsonElement events, int tank, HashSet<int> players)
{
    var tally = new Tally();
    double? first = null;
    double? last = null;
    double? lastTime = null;
    var max = 0.0;
    var health = 0.0;
    var alive = true;
    double? lossAt = null;
    foreach (var logEvent in events.EnumerateArray())
    {
        var time = Num(logEvent, TimestampProperty) / SimTime.MillisecondsPerSecond;
        first ??= time;
        last = time;
        var type = Str(logEvent, TypeProperty);
        var source = Int(logEvent, SourceIdProperty);
        var target = Int(logEvent, TargetIdProperty);
        if (lastTime is { } previous && max > 0 && alive)
        {
            var span = time - previous;
            var share = Math.Clamp(health / max, 0.0, 1.0);
            tally.ShareSeconds += share * span;
            tally.AliveSeconds += span;
            tally.DeficitSeconds += (1.0 - share) * max * span;
            if (share < 1.0) tally.SecondsByBin[Bin(share)] += span;
            for (var b = 0; b < Thresholds.Length; b++)
            {
                if (share < Thresholds[b]) tally.Below[b] += span;
            }
        }
        lastTime = time;
        if (type == DeathType && target == tank)
        {
            tally.Deaths++;
            alive = false;
            continue;
        }
        if (type == ResurrectType && target == tank) alive = true;
        if (type == AbsorbedType && target == tank && !players.Contains(Int(logEvent, AttackerIdProperty)))
        {
            if (source == tank) tally.SelfAbsorb += Num(logEvent, AmountProperty);
            else if (players.Contains(source))
            {
                tally.OtherAbsorb += Num(logEvent, AmountProperty);
                if (max > 0) tally.AbsorbsByBin[Bin((health - Num(logEvent, AmountProperty)) / max)] += Num(logEvent, AmountProperty) / max;
                if (max > 0) Add(tally.Support, time - first!.Value, Num(logEvent, AmountProperty) / max);
            }
            continue;
        }
        var resources = target == tank ? TargetResourcesProperty : source == tank ? SourceResourcesProperty : null;
        var known = resources != null && logEvent.TryGetProperty(resources, out var unit) && unit.TryGetProperty(HitPointsProperty, out _) ? unit : default;
        if (type == DamageType && target == tank && !players.Contains(source))
        {
            var amount = Num(logEvent, AmountProperty);
            var loss = Math.Max(amount - Num(logEvent, AbsorbedProperty), 0);
            tally.Loss += loss;
            if (known.ValueKind == JsonValueKind.Object)
            {
                max = Num(known, MaxHitPointsProperty);
                health = Math.Min(max, Num(known, HitPointsProperty) + Math.Min(Num(logEvent, AbsorbedProperty), amount));
                alive = true;
            }
            var raw = logEvent.TryGetProperty(UnmitigatedAmountProperty, out _) ? Num(logEvent, UnmitigatedAmountProperty) - Num(logEvent, MitigatedProperty) : amount + Num(logEvent, AbsorbedProperty);
            if (max > 0) Add(tally.Incoming, time - first!.Value, raw / max);
            if (loss > 0) lossAt ??= time;
            continue;
        }
        if (type == HealType && target == tank && players.Contains(source))
        {
            var amount = Num(logEvent, AmountProperty);
            var overheal = Num(logEvent, OverhealProperty);
            if (source == tank)
            {
                tally.SelfHeal += amount;
                tally.SelfOverheal += overheal;
            }
            else
            {
                tally.OtherHeal += amount;
                tally.OtherOverheal += overheal;
                if (amount > 0 && known.ValueKind == JsonValueKind.Object)
                {
                    var unitMax = Num(known, MaxHitPointsProperty);
                    var after = Num(known, HitPointsProperty);
                    tally.OtherHeals++;
                    tally.MaxSum += unitMax;
                    tally.BeforeShares.Add((after - amount) / unitMax);
                    tally.HealsByBin[Bin((after - amount) / unitMax)] += amount / unitMax;
                    Add(tally.Support, time - first!.Value, amount / unitMax);
                    tally.CoveredShares.Add(amount / Math.Max(1.0, unitMax - (after - amount)));
                    if (lossAt is { } at) tally.Gaps.Add(time - at);
                    lossAt = null;
                }
            }
        }
        if (known.ValueKind == JsonValueKind.Object)
        {
            max = Num(known, MaxHitPointsProperty);
            health = Num(known, HitPointsProperty);
            alive = health > 0;
        }
    }
    tally.Seconds = (last ?? 0) - (first ?? 0);
    return tally;
}

static double Missing(int bin) => 1.0 - (bin + Half) / Bins;
static int Bin(double share) => Math.Clamp((int)(share * Bins), 0, Bins - 1);
static void Add(List<double> series, double offset, double value)
{
    var second = (int)offset;
    while (series.Count <= second) series.Add(0);
    series[second] += value;
}

static double Share(double part, double whole) => whole > 0 ? part / whole : 0;
static double Quantile(List<double> sorted, double quantile) => sorted[Math.Clamp((int)(quantile * (sorted.Count - 1)), 0, sorted.Count - 1)];
static string Str(JsonElement logEvent, string property) => logEvent.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";
static double Num(JsonElement logEvent, string property) => logEvent.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
static int Int(JsonElement logEvent, string property) => logEvent.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? (int)value.GetDouble() : -1;

sealed class Tally
{
    public int Fights, Deaths;
    public double Seconds, AliveSeconds, ShareSeconds, DeficitSeconds, MaxSum;
    public double Loss, SelfHeal, SelfOverheal, SelfAbsorb, OtherHeal, OtherOverheal, OtherAbsorb;
    public long OtherHeals;
    public readonly double[] Below = new double[Program.Thresholds.Length];
    public readonly List<double> BeforeShares = [], CoveredShares = [], Gaps = [];
    public readonly List<double> Incoming = [], Support = [];
    public readonly double[] SecondsByBin = new double[Program.Bins], HealsByBin = new double[Program.Bins], AbsorbsByBin = new double[Program.Bins];
    public readonly List<double> IncomingWindows = [], SupportWindows = [];

    public IEnumerable<double> Windows(List<double> series)
    {
        for (var start = 0; start + Program.WindowSeconds <= series.Count; start++)
        {
            var sum = 0.0;
            for (var i = start; i < start + Program.WindowSeconds; i++) sum += series[i];
            yield return sum / Program.WindowSeconds;
        }
    }

    public double MeanShare => AliveSeconds > 0 ? ShareSeconds / AliveSeconds : 0;

    public double MeanMax => OtherHeals > 0 ? MaxSum / OtherHeals : 0;

    public void Merge(Tally other)
    {
        Deaths += other.Deaths;
        Seconds += other.Seconds;
        AliveSeconds += other.AliveSeconds;
        ShareSeconds += other.ShareSeconds;
        DeficitSeconds += other.DeficitSeconds;
        MaxSum += other.MaxSum;
        Loss += other.Loss;
        SelfHeal += other.SelfHeal;
        SelfOverheal += other.SelfOverheal;
        SelfAbsorb += other.SelfAbsorb;
        OtherHeal += other.OtherHeal;
        OtherOverheal += other.OtherOverheal;
        OtherAbsorb += other.OtherAbsorb;
        OtherHeals += other.OtherHeals;
        for (var b = 0; b < Below.Length; b++) Below[b] += other.Below[b];
        for (var b = 0; b < Program.Bins; b++)
        {
            SecondsByBin[b] += other.SecondsByBin[b];
            HealsByBin[b] += other.HealsByBin[b];
            AbsorbsByBin[b] += other.AbsorbsByBin[b];
        }
        IncomingWindows.AddRange(other.Windows(other.Incoming));
        SupportWindows.AddRange(other.Windows(other.Support));
        BeforeShares.AddRange(other.BeforeShares);
        CoveredShares.AddRange(other.CoveredShares);
        Gaps.AddRange(other.Gaps);
    }
}

partial class Program
{
    public static readonly double[] Thresholds = [0.8, 0.5, 0.3];
    public const int Bins = 10;
    public const int WindowSeconds = 5;
    const double NinetyNinth = 0.99;
    const string UnmitigatedAmountProperty = "unmitigatedAmount";
    const string MitigatedProperty = "mitigated";
    const string IncomingLabel = "damage on the tank before absorbs";
    const string SupportLabel = "others' effective heals and absorbs";
    const string LevelsOption = "--levels";
    const char LevelSeparator = '-';
    const string MaxLevelText = "max";
    const string AllHeroesLabel = "All tanks";
    const string FightFilePattern = "*_fight*.raw.json";
    const string SliceMarker = "_p";
    const string RawFileSuffix = ".raw.json";
    const int JsonDocumentMaxDepth = 256;
    const double Tenth = 0.1;
    const double Quarter = 0.25;
    const double Half = 0.5;
    const double ThreeQuarters = 0.75;
    const double NineTenths = 0.9;
    const string FightProperty = "fight";
    const string FriendlyPlayersProperty = "friendlyPlayers";
    const string EventsProperty = "events";
    const string TypeProperty = "type";
    const string LevelProperty = "level";
    const string TimestampProperty = "timestamp";
    const string SourceIdProperty = "sourceID";
    const string TargetIdProperty = "targetID";
    const string AttackerIdProperty = "attackerID";
    const string AmountProperty = "amount";
    const string AbsorbedProperty = "absorbed";
    const string OverhealProperty = "overheal";
    const string SourceResourcesProperty = "sourceResources";
    const string TargetResourcesProperty = "targetResources";
    const string HitPointsProperty = "hitPoints";
    const string MaxHitPointsProperty = "maxHitPoints";
    const string DungeonStartType = "dungeonstart";
    const string DamageType = "damage";
    const string HealType = "heal";
    const string AbsorbedType = "absorbed";
    const string DeathType = "death";
    const string ResurrectType = "resurrect";
}

readonly record struct WindowSet(string Label, List<double> Windows);
