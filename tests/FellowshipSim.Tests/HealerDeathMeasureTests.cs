using System.Text;
using System.Text.Json;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Dungeons.Affixes;
using FellowshipSim.Core.Engine;
using GrandMelee = FellowshipSim.Core.Heroes.Helena.Abilities.GrandMelee;
using MartialCommand = FellowshipSim.Core.Heroes.Helena.Talents.MartialCommand;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Replay;
using Xunit.Abstractions;

namespace FellowshipSim.Tests;

public class HealerDeathMeasureTests(ITestOutputHelper output)
{
    public static TheoryData<string, string, int> Fights => new()
    {
        { "Sylvie", "xkGbdm8aNDwTcgjF_fight17.raw.json", 4 },
        { "Sylvie", "p8VJDcBdxa7ghqG3_fight124.raw.json", 5 },
        { "Sylvie", "d1LvbCpBWXRM8Hcm_fight14.raw.json", 4 },
        { "Aeona", "Hzc78X3TFPvMVnhb_fight3.raw.json", 32 },
        { "Aeona", "PFtrX9RZJxmv1QfT_fight2.raw.json", 22 },
        { "Aeona", "WcTBrQNX46m9axqP_fight12.raw.json", 68 },
        { "Vigour", "D1fBhVPkwYKXWbpr_fight1.raw.json", 1 },
        { "Vigour", "Prvc4XmbdHBaVRKy_fight12.raw.json", 3 },
        { "Vigour", "7Zmfx9gq6HjvThzc_fight2.raw.json", 5 },
    };

    private static readonly object FileLock = new();

    [Fact]
    public void A_Dps_Players_Own_Mitigation_And_Healing()
    {
        if (Environment.GetEnvironmentVariable("HEALER_DPS_SELF") != "1") return;
        var flags = new Dictionary<int, EffectCalculationFlags>();
        foreach (var creature in GameCreatures.All)
        {
            foreach (var slot in creature.Abilities)
            {
                foreach (var hit in slot.Hits)
                {
                    if (hit.Healing) continue;
                    var hitFlags = hit.Preset?.Flags ?? TestFlags.NoRoll;
                    flags.TryAdd(slot.AbilityId, hitFlags);
                    flags.TryAdd(LogIds.Effect(hit.EffectId), hitFlags);
                }
            }
        }
        var byHero = new Dictionary<string, double[]>();
        var perFight = new List<DpsSelfFight>();
        foreach (var path in WholeFightFiles.All())
        {
            var raw = File.ReadAllBytes(path);
            var party = FightParty.Read(raw);
            var players = party.Members.Select(m => m.ActorId).ToHashSet();
            var dps = party.Members.Where(m => GameHeroData.ByName(m.Hero)?.Role == Role.Dps).ToDictionary(m => m.ActorId);
            if (dps.Count == 0) continue;
            var active = dps.Keys.ToDictionary(k => k, _ => new HashSet<int>());
            var sums = dps.Keys.ToDictionary(k => k, _ => new double[6]);
            using var doc = JsonDocument.Parse(raw, new JsonDocumentOptions { MaxDepth = 256 });
            foreach (var logEvent in doc.RootElement.GetProperty("events").EnumerateArray())
            {
                var type = logEvent.GetProperty("type").GetString()!;
                var source = logEvent.TryGetProperty("sourceID", out var sourceElement) ? sourceElement.GetInt32() : -1;
                var target = logEvent.TryGetProperty("targetID", out var targetElement) ? targetElement.GetInt32() : -1;
                if (!dps.TryGetValue(target, out var player)) continue;
                var ability = logEvent.TryGetProperty("abilityGameID", out var abilityElement) ? abilityElement.GetInt32() : 0;
                double Num(string key) => logEvent.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
                var sum = sums[target];
                switch (type)
                {
                    case "applybuff" or "applybuffstack" or "refreshbuff":
                        active[target].Add(ability);
                        break;
                    case "removebuff":
                        active[target].Remove(ability);
                        break;
                    case "death":
                        active[target].Clear();
                        break;
                    case "heal" when source == target:
                        sum[3] += Num("amount");
                        break;
                    case "absorbed" when source == target:
                        sum[4] += Num("amount");
                        break;
                    case "damage" when !players.Contains(source) && logEvent.TryGetProperty("unmitigatedAmount", out var unmitigatedElement) && unmitigatedElement.ValueKind == JsonValueKind.Number:
                    {
                        var amount = Num("amount");
                        var absorbed = Num("absorbed");
                        var pre = amount - Math.Min(absorbed, amount) + absorbed;
                        sum[2] += pre;
                        if (!flags.TryGetValue(ability, out var damageFlags))
                        {
                            sum[5] += unmitigatedElement.GetDouble();
                            break;
                        }
                        if (active[target].Overlaps(ModelledAuras)) break;
                        sum[0] += pre;
                        sum[1] += unmitigatedElement.GetDouble() * ((damageFlags & EffectCalculationFlags.Armor) != 0 ? DamageTakenFormula.ArmorMultiplier(player.Armor) : 1.0);
                        break;
                    }
                }
            }
            foreach (var (id, sum) in sums)
            {
                var hero = dps[id].Hero;
                if (!byHero.TryGetValue(hero, out var into)) byHero[hero] = into = new double[6];
                for (var i = 0; i < 6; i++) into[i] += sum[i];
                perFight.Add(new DpsSelfFight(hero, Path.GetFileName(path).Replace(".raw.json", ""), sum));
            }
        }
        var text = new StringBuilder();
        text.AppendLine($"auras left out: {string.Join(", ", ModelledAuras.Order())}");
        foreach (var (hero, heroSums) in byHero.OrderBy(h => h.Key))
        {
            var fights = perFight.Where(p => p.Hero == hero).ToList();
            text.AppendLine($"{hero}: {fights.Count} players; outside the modelled auras, before absorbs {heroSums[0]:N0} over the formula's {heroSums[1]:N0} = {heroSums[0] / heroSums[1]:F4};"
                + $" own heals {heroSums[3]:N0} and own absorbs {heroSums[4]:N0} over before absorbs {heroSums[2]:N0} = {(heroSums[3] + heroSums[4]) / heroSums[2]:F4}; unmitigated of no slot {heroSums[5]:N0}");
            foreach (var (_, fight, playerSums) in fights)
                text.AppendLine($"  {fight,-28} mitigation {(playerSums[1] > 0 ? playerSums[0] / playerSums[1] : 0):F3}  own {(playerSums[2] > 0 ? (playerSums[3] + playerSums[4]) / playerSums[2] : 0):F3}");
        }
        output.WriteLine(text.ToString());
        var dir = Path.Combine(TestPaths.RepositoryRoot, "data", "research", "tank-healer", "healer-sim-deaths");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "dps-self.txt"), text.ToString());
    }

    [Fact]
    public void Stops_And_Members_Hit_Of_Creature_Abilities()
    {
        if (Environment.GetEnvironmentVariable("HEALER_STOPS") is not { Length: > 0 } list) return;
        var dungeon = Environment.GetEnvironmentVariable("HEALER_STOPS_DUNGEON") ?? "Cithrel's Fall";
        var abilities = list.Split(',').Select(int.Parse).ToList();
        var slots = abilities.ToDictionary(a => a, a => GameCreatures.All.SelectMany(c => c.Abilities).First(s => s.AbilityId == a));
        var text = new StringBuilder();
        var totals = abilities.ToDictionary(a => a, _ => new long[8]);
        var seconds = abilities.ToDictionary(a => a, _ => new List<double>());
        var crowdControlSeconds = abilities.ToDictionary(a => a, _ => new List<double>());
        foreach (var path in WholeFightFiles.All())
        {
            var raw = File.ReadAllBytes(path);
            using var doc = JsonDocument.Parse(raw, new JsonDocumentOptions { MaxDepth = 256 });
            var root = doc.RootElement;
            var events = root.GetProperty("events");
            string? name = null;
            foreach (var logEvent in events.EnumerateArray())
            {
                if (logEvent.GetProperty("type").GetString() == "dungeonstart") { name = logEvent.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null; break; }
            }
            if (name != dungeon) continue;
            var party = FightParty.Read(raw);
            var roles = party.Members.ToDictionary(m => m.ActorId, m => GameHeroData.ByName(m.Hero)?.Role ?? Role.Dps);
            var tank = party.Members.FirstOrDefault(m => roles[m.ActorId] == Role.Tank)?.ActorId ?? -1;
            foreach (var ability in abilities)
            {
                var slot = slots[ability];
                var logIds = slot.Hits.Select(h => LogIds.Effect(h.EffectId)).Append(ability).ToHashSet();
                var window = slot.ChannelTime + 1.0;
                var begun = new Dictionary<ActorInstance, double>();
                var debuffed = new Dictionary<ActorInstance, double>();
                var casts = new List<StopCast>();
                var counts = new long[8];
                foreach (var logEvent in events.EnumerateArray())
                {
                    var type = logEvent.GetProperty("type").GetString()!;
                    var time = logEvent.GetProperty("timestamp").GetInt64() / 1000.0;
                    var source = logEvent.TryGetProperty("sourceID", out var sourceElement) ? sourceElement.GetInt32() : -1;
                    var instance = logEvent.TryGetProperty("sourceInstance", out var instanceElement) ? instanceElement.GetInt32() : 1;
                    var target = logEvent.TryGetProperty("targetID", out var targetElement) ? targetElement.GetInt32() : -1;
                    var id = logEvent.TryGetProperty("abilityGameID", out var abilityElement) ? abilityElement.GetInt32() : 0;
                    var fake = logEvent.TryGetProperty("fake", out var fakeElement) && fakeElement.GetBoolean();
                    switch (type)
                    {
                        case "applydebuff" when roles.ContainsKey(source):
                        {
                            var targetInstance = logEvent.TryGetProperty("targetInstance", out var instanceValue) ? instanceValue.GetInt32() : 1;
                            if (begun.TryGetValue(new ActorInstance(target, targetInstance), out var at) && !debuffed.ContainsKey(new ActorInstance(target, targetInstance))) debuffed[new ActorInstance(target, targetInstance)] = time - at;
                            break;
                        }
                        case "begincast" when !roles.ContainsKey(source):
                            if (begun.Remove(new ActorInstance(source, instance)))
                            {
                                counts[4]++;
                                if (debuffed.TryGetValue(new ActorInstance(source, instance), out var into)) crowdControlSeconds[ability].Add(into);
                            }
                            debuffed.Remove(new ActorInstance(source, instance));
                            if (id == ability)
                            {
                                begun[new ActorInstance(source, instance)] = time;
                                counts[0]++;
                            }
                            break;
                        case "cast" when id == ability && !fake && !roles.ContainsKey(source):
                            begun.Remove(new ActorInstance(source, instance));
                            casts.Add(new StopCast(time, roles.ContainsKey(target) ? target : tank, []));
                            counts[5]++;
                            break;
                        case "interrupt" when roles.TryGetValue(source, out var role)
                            && logEvent.TryGetProperty("extraAbilityGameID", out var extraElement) && extraElement.GetInt32() == ability:
                        {
                            var targetInstance = logEvent.TryGetProperty("targetInstance", out var instanceValue) ? instanceValue.GetInt32() : 1;
                            if (!begun.Remove(new ActorInstance(target, targetInstance), out var at)) break;
                            counts[role == Role.Tank ? 1 : role == Role.Dps ? 2 : 3]++;
                            seconds[ability].Add(time - at);
                            break;
                        }
                        case "death" when !roles.ContainsKey(target):
                        {
                            var targetInstance = logEvent.TryGetProperty("targetInstance", out var instanceValue) ? instanceValue.GetInt32() : 1;
                            begun.Remove(new ActorInstance(target, targetInstance));
                            break;
                        }
                        case "damage" when roles.ContainsKey(target) && logIds.Contains(id):
                            for (var i = casts.Count - 1; i >= 0 && time - casts[i].Time <= window; i--)
                            {
                                if (time >= casts[i].Time) { casts[i].Hit.Add(target); break; }
                            }
                            break;
                    }
                }
                var others = Math.Max(1, roles.Count - 1);
                foreach (var cast in casts)
                {
                    if (cast.Hit.Contains(cast.Picked)) counts[6]++;
                    counts[7] += cast.Hit.Count(m => m != cast.Picked);
                }
                text.AppendLine($"{ability} {slot.AbilityName,-22} {Path.GetFileName(path),-36} begun {counts[0],4} stops tank {counts[1],3} dps {counts[2],3} healer {counts[3],3} other {counts[4],3} completed {counts[5],4} picked {counts[6],4} others {counts[7],4} of {counts[5] * others,5}");
                for (var i = 0; i < 8; i++) totals[ability][i] += counts[i];
                _otherChances[ability] = _otherChances.GetValueOrDefault(ability) + counts[5] * others;
            }
        }
        foreach (var ability in abilities)
        {
            var abilityTotals = totals[ability];
            var stopSeconds = seconds[ability].Order().ToList();
            var orderedCcSeconds = crowdControlSeconds[ability].Order().ToList();
            text.AppendLine($"   {ability} stops with no interrupt after a player's debuff on the instance: {orderedCcSeconds.Count}, median {(orderedCcSeconds.Count > 0 ? orderedCcSeconds[orderedCcSeconds.Count / 2] : 0):F2} s into the cast");
            text.AppendLine($"== {ability} {slots[ability].AbilityName}: begun {abilityTotals[0]}, stops tank {abilityTotals[1]} dps {abilityTotals[2]} ({(abilityTotals[0] > 0 ? abilityTotals[2] / (double)abilityTotals[0] : 0):F3} of begun) healer {abilityTotals[3]} other {abilityTotals[4]} ({(abilityTotals[0] > 0 ? abilityTotals[4] / (double)abilityTotals[0] : 0):F3}),"
                + $" median {(stopSeconds.Count > 0 ? stopSeconds[stopSeconds.Count / 2] : 0):F2} s; completed {abilityTotals[5]}, picked {abilityTotals[6]} ({(abilityTotals[5] > 0 ? abilityTotals[6] / (double)abilityTotals[5] : 0):F3}), others {abilityTotals[7]} of {_otherChances.GetValueOrDefault(ability)} ({(_otherChances.GetValueOrDefault(ability) > 0 ? abilityTotals[7] / (double)_otherChances[ability] : 0):F3})");
        }
        output.WriteLine(text.ToString());
        var dir = Path.Combine(TestPaths.RepositoryRoot, "data", "research", "tank-healer", "healer-sim-deaths");
        Directory.CreateDirectory(dir);
        File.AppendAllText(Path.Combine(dir, "stops.txt"), text.ToString());
    }

    private readonly Dictionary<int, long> _otherChances = [];

    private static readonly IReadOnlySet<int> ModelledAuras = MemberDamageTakenAuras.All;

    private static int LogIdOf(AuraDef aura) => aura.LogId;

    [Fact]
    public void A_Tanks_Auras_On_The_Other_Players()
    {
        if (Environment.GetEnvironmentVariable("HEALER_TANK_AURAS") != "1") return;
        var total = new Dictionary<string, double>();
        var under = new Dictionary<HeroUnderAura, double>();
        var fights = new Dictionary<string, List<string>>();
        var names = new Dictionary<int, string>();
        var perFight = new List<TankAuraFight>();
        foreach (var path in WholeFightFiles.All())
        {
            var raw = File.ReadAllBytes(path);
            var party = FightParty.Read(raw);
            var tank = party.Members.FirstOrDefault(m => GameHeroData.ByName(m.Hero)?.Role == Role.Tank);
            if (tank == null) continue;
            var allies = party.Members.Where(m => m != tank).Select(m => m.ActorId).ToHashSet();
            var players = party.Members.Select(m => m.ActorId).ToHashSet();
            var active = allies.ToDictionary(a => a, _ => new HashSet<int>());
            var fightTotal = 0.0;
            var fightUnder = new Dictionary<int, double>();
            using var doc = JsonDocument.Parse(raw, new JsonDocumentOptions { MaxDepth = 256 });
            var root = doc.RootElement;
            foreach (var abilityRecord in root.GetProperty("master_data").GetProperty("abilities").EnumerateArray())
                names.TryAdd(abilityRecord.GetProperty("gameID").GetInt32(), abilityRecord.GetProperty("name").GetString() ?? "");
            foreach (var logEvent in root.GetProperty("events").EnumerateArray())
            {
                var type = logEvent.GetProperty("type").GetString()!;
                var source = logEvent.TryGetProperty("sourceID", out var sourceElement) ? sourceElement.GetInt32() : -1;
                var target = logEvent.TryGetProperty("targetID", out var targetElement) ? targetElement.GetInt32() : -1;
                if (!active.TryGetValue(target, out var auras)) continue;
                var ability = logEvent.TryGetProperty("abilityGameID", out var abilityElement) ? abilityElement.GetInt32() : 0;
                switch (type)
                {
                    case "applybuff" or "applybuffstack" or "refreshbuff" when source == tank.ActorId:
                        auras.Add(ability);
                        break;
                    case "removebuff" when source == tank.ActorId:
                        auras.Remove(ability);
                        break;
                    case "death":
                        auras.Clear();
                        break;
                    case "damage" when !players.Contains(source) && logEvent.TryGetProperty("unmitigatedAmount", out var unmitigatedElement) && unmitigatedElement.ValueKind == JsonValueKind.Number:
                        fightTotal += unmitigatedElement.GetDouble();
                        foreach (var aura in auras) fightUnder[aura] = fightUnder.GetValueOrDefault(aura) + unmitigatedElement.GetDouble();
                        break;
                }
            }
            total[tank.Hero] = total.GetValueOrDefault(tank.Hero) + fightTotal;
            foreach (var (aura, unmitigated) in fightUnder) under[new HeroUnderAura(tank.Hero, aura)] = under.GetValueOrDefault(new HeroUnderAura(tank.Hero, aura)) + unmitigated;
            perFight.Add(new TankAuraFight(tank.Hero, Path.GetFileName(path).Replace(".raw.json", ""), fightTotal, fightUnder));
        }
        var text = new StringBuilder();
        foreach (var (hero, sum) in total.OrderBy(t => t.Key))
        {
            var count = perFight.Count(f => f.Hero == hero);
            text.AppendLine($"{hero}: {count} fights, the allies' unmitigated {sum:N0}");
            foreach (var ((_, aura), unmitigated) in under.Where(x => x.Key.Hero == hero && x.Value >= 0.01 * sum).OrderByDescending(x => x.Value))
            {
                text.AppendLine($"  aura {aura} {names.GetValueOrDefault(aura),-30} {unmitigated / sum:F4} of the allies' unmitigated");
                foreach (var tankFight in perFight.Where(f => f.Hero == hero))
                    text.AppendLine($"    {tankFight.Fight,-28} {(tankFight.Total > 0 ? tankFight.Under.GetValueOrDefault(aura) / tankFight.Total : 0):F3}");
            }
        }
        output.WriteLine(text.ToString());
        var dir = Path.Combine(TestPaths.RepositoryRoot, "data", "research", "tank-healer", "healer-sim-deaths");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "tank-auras.txt"), text.ToString());
    }

    [Theory]
    [MemberData(nameof(Fights))]
    public void Auras_On_The_Members_At_The_Enemies_Hits(string heroName, string file, int healerId)
    {
        var path = Path.Combine(TestPaths.RepositoryRoot, "data", "fights", file);
        if (Environment.GetEnvironmentVariable("HEALER_AURAS") != "1" || !File.Exists(path)) return;
        var raw = File.ReadAllBytes(path);
        var party = FightParty.Read(raw);
        var roles = party.Members.ToDictionary(m => m.ActorId, m => m.ActorId == healerId ? "healer" : GameHeroData.ByName(m.Hero)?.Role == Role.Tank ? "tank" : "dps");
        var heroes = party.Members.ToDictionary(m => m.ActorId, m => m.Hero);
        using var doc = JsonDocument.Parse(raw, new JsonDocumentOptions { MaxDepth = 256 });
        var root = doc.RootElement;
        var abilities = root.GetProperty("master_data").GetProperty("abilities").EnumerateArray()
            .GroupBy(a => a.GetProperty("gameID").GetInt32()).ToDictionary(g => g.Key, g => new AbilityInfo(g.First().GetProperty("name").GetString() ?? "", g.First().GetProperty("type").GetString() ?? ""));
        var active = roles.Keys.ToDictionary(k => k, _ => new HashSet<int>());
        var total = new Dictionary<string, DamageSum>();
        var byType = new Dictionary<RoleSchool, DamageSum>();
        var under = new Dictionary<RoleUnderAura, DamageSum>();
        var byHeroRole = new Dictionary<HeroInRole, DamageSum>();
        foreach (var logEvent in root.GetProperty("events").EnumerateArray())
        {
            var type = logEvent.GetProperty("type").GetString()!;
            var source = logEvent.TryGetProperty("sourceID", out var sourceElement) ? sourceElement.GetInt32() : -1;
            var target = logEvent.TryGetProperty("targetID", out var targetElement) ? targetElement.GetInt32() : -1;
            if (!roles.TryGetValue(target, out var role)) continue;
            var ability = logEvent.TryGetProperty("abilityGameID", out var abilityElement) ? abilityElement.GetInt32() : 0;
            switch (type)
            {
                case "applybuff" or "applydebuff" or "applybuffstack" or "refreshbuff":
                    active[target].Add(ability);
                    break;
                case "removebuff" or "removedebuff":
                    active[target].Remove(ability);
                    break;
                case "death":
                    active[target].Clear();
                    break;
                case "damage" when !roles.ContainsKey(source):
                {
                    if (!logEvent.TryGetProperty("unmitigatedAmount", out var unmitigatedElement) || unmitigatedElement.ValueKind != JsonValueKind.Number) break;
                    var unmit = unmitigatedElement.GetDouble();
                    var amount = logEvent.TryGetProperty("amount", out var amountElement) ? amountElement.GetDouble() : 0;
                    var absorbed = logEvent.TryGetProperty("absorbed", out var absorbedElement) ? absorbedElement.GetDouble() : 0;
                    var pre = amount - Math.Min(absorbed, amount) + absorbed;
                    void Add<TKey>(Dictionary<TKey, DamageSum> sums, TKey key) where TKey : notnull
                    {
                        var current = sums.GetValueOrDefault(key);
                        sums[key] = new DamageSum(current.Unmitigated + unmit, current.BeforeAbsorbs + pre);
                    }
                    Add(total, role);
                    Add(byType, new RoleSchool(role, abilities.GetValueOrDefault(ability).Type ?? "?"));
                    if (absorbed == 0)
                    {
                        Add(byType, new RoleSchool(role + " no absorb", abilities.GetValueOrDefault(ability).Type ?? "?"));
                        Add(total, role + " no absorb");
                        if (!active[target].Overlaps(ModelledAuras)) Add(total, role + " no absorb, no modelled aura");
                    }
                    Add(byHeroRole, new HeroInRole(role, heroes[target]));
                    foreach (var aura in active[target]) Add(under, new RoleUnderAura(role, aura));
                    break;
                }
            }
        }
        var text = new StringBuilder();
        text.AppendLine($"=== {heroName} {file}");
        foreach (var (role, (totalUnmitigated, totalBeforeAbsorbs)) in total.OrderBy(x => x.Key))
        {
            text.AppendLine($"  {role}: before absorbs / unmitigated {totalBeforeAbsorbs / totalUnmitigated:F3} over {totalUnmitigated:N0}");
            foreach (var ((_, hero), damage) in byHeroRole.Where(x => x.Key.Role == role)) text.AppendLine($"    hero {hero,-10} {damage.BeforeAbsorbs / damage.Unmitigated:F3} over {damage.Unmitigated:N0}");
            foreach (var ((_, school), damage) in byType.Where(x => x.Key.Role == role).OrderByDescending(x => x.Value.Unmitigated))
                text.AppendLine($"    type {school,-4} {damage.Unmitigated / totalUnmitigated:P1} of the unmitigated, ratio {damage.BeforeAbsorbs / damage.Unmitigated:F3}");
            foreach (var ((_, aura), damage) in under.Where(x => x.Key.Role == role && x.Value.Unmitigated >= 0.02 * totalUnmitigated).OrderByDescending(x => x.Value.Unmitigated))
            {
                var outsideUnmitigated = totalUnmitigated - damage.Unmitigated;
                var outsideBeforeAbsorbs = totalBeforeAbsorbs - damage.BeforeAbsorbs;
                text.AppendLine($"    aura {aura,8} {abilities.GetValueOrDefault(aura).Name,-34} {damage.Unmitigated / totalUnmitigated,7:P1} under: {damage.BeforeAbsorbs / damage.Unmitigated:F3} without: {(outsideUnmitigated > 0 ? outsideBeforeAbsorbs / outsideUnmitigated : 0):F3}");
            }
        }
        output.WriteLine(text.ToString());
        var dir = Path.Combine(TestPaths.RepositoryRoot, "data", "research", "tank-healer", "healer-sim-deaths");
        Directory.CreateDirectory(dir);
        lock (FileLock) File.AppendAllText(Path.Combine(dir, "auras.txt"), text.ToString());
    }

    private readonly record struct DpsSelfFight(string Hero, string Fight, double[] Sums);

    private readonly record struct TankAuraFight(string Hero, string Fight, double Total, Dictionary<int, double> Under);

    private readonly record struct ActorInstance(int Actor, int Instance);

    private readonly record struct StopCast(double Time, int Picked, HashSet<int> Hit);

    private readonly record struct HeroUnderAura(string Hero, int Aura);

    private readonly record struct AbilityInfo(string Name, string Type);

    private readonly record struct DamageSum(double Unmitigated, double BeforeAbsorbs);

    private readonly record struct RoleSchool(string Role, string School);

    private readonly record struct RoleUnderAura(string Role, int Aura);

    private readonly record struct HeroInRole(string Role, string Hero);
}
