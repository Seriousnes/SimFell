using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Fellowship.SDK;
using Fellowship.SDK.Documents;
using Fellowship.SDK.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using static FellowshipSim.Codex.Generators.ExportMarkers;

namespace FellowshipSim.Codex.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class DefensiveGenerator : IIncrementalGenerator
{
    private const string ClassName = "GameDefensives";
    private const string ValueType = "global::FellowshipSim.Core.Domain.AbilityDefense";
    private const string BeneficialTag = "EffectType.Beneficial";
    private const string SystemTag = "EffectLogic.System";
    private const string AbsorptionTag = "EffectType.Absorption";
    private const string IncomingDamageMultiplier = "IncomingDamageMultiplier";
    private const string PhysicalIncomingDamageMultiplier = "PhysicalIncomingDamageMultiplier";
    private const string MagicalIncomingDamageMultiplier = "MagicalIncomingDamageMultiplier";
    private const string DamageMitigationScale = "DamageMitigationScale";

    private static readonly string[] ReducingOps = ["MultiplyCompound", "Multiplicitive", "Override"];

    private sealed record Defense(int AbilityId, double Incoming, double Physical, double Magical, bool Absorbs, EquatableArray<int> Effects);

    private sealed record Export(EquatableArray<Defense> Defenses, string? BuildDate);

    private sealed class Accumulator
    {
        public double Incoming = 1.0, Physical = 1.0, Magical = 1.0;
        public bool Absorbs, Reduces;
        public readonly SortedSet<int> Effects = new();
    }

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var export = context.AdditionalTextsProvider
            .Where(f => Path.GetFileName(f.Path) is ExportFiles.Entities or ExportFiles.Settings)
            .Collect()
            .Select((all, ct) => Read(all, ct));
        context.RegisterSourceOutput(export, (spc, e) =>
        {
            if (e == null) return;
            var table = new GameTable("ByAbility", CSharpTypes.Int, ValueType, false,
                new([.. e.Defenses.Select(d => new TableEntry(Int(d.AbilityId),
                    $"new({Number(d.Incoming)}, {Number(d.Physical)}, {Number(d.Magical)}, {(d.Absorbs ? CSharpKeywords.True : CSharpKeywords.False)}, [{string.Join(", ", d.Effects.Select(Int))}])"))]));
            spc.AddSource(ClassName + ".g.cs", SourceText.From(GameTables.Write(ClassName, [table], e.BuildDate), Encoding.UTF8));
        });
    }

    private static Export? Read(ImmutableArray<AdditionalText> files, CancellationToken ct)
    {
        var entities = files.FirstOrDefault(f => Path.GetFileName(f.Path) == ExportFiles.Entities)?.GetText(ct);
        var settings = files.FirstOrDefault(f => Path.GetFileName(f.Path) == ExportFiles.Settings)?.GetText(ct);
        if (entities == null) return null;

        string? buildDate = null;
        if (settings != null)
        {
            var file = JsonSerializer.Deserialize<SettingsFile>(settings.ToString(), EntityDocuments.Options);
            buildDate = file?.BuildDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        var gatedAbilities = new HashSet<int>();
        var effects = new List<EffectDocument>();
        foreach (var line in entities.Lines)
        {
            ct.ThrowIfCancellationRequested();
            var text = line.ToString();
            if (!text.StartsWith(AbilityLineStart, StringComparison.Ordinal) && !text.StartsWith(EffectLineStart, StringComparison.Ordinal)) continue;
            EntityDocument? document;
            try
            {
                document = JsonSerializer.Deserialize<EntityDocument>(text, EntityDocuments.Options);
            }
            catch (JsonException)
            {
                continue;
            }
            switch (document)
            {
                case AbilityDocument ability when (ability.Cooldown is > 0 || ability.Cost is > 0) && (ability.Heroes ?? []).Count > 0 && ability.Category != AbilityCategory.Relic:
                    gatedAbilities.Add(ability.Id);
                    break;
                case EffectDocument effect: effects.Add(effect); break;
            }
        }

        var byAbility = new SortedDictionary<int, Accumulator>();
        foreach (var effect in effects)
        {
            var tags = effect.EffectTags ?? [];
            if (!tags.Contains(BeneficialTag) || tags.Contains(SystemTag)) continue;
            var owners = new[] { effect.AppliedBy, effect.PartOf }
                .Where(r => r is { Type: EntityType.Ability } && gatedAbilities.Contains(r.Id))
                .Select(r => r!.Id).Distinct().ToList();
            if (owners.Count == 0) continue;
            var incoming = 1.0;
            var physical = 1.0;
            var magical = 1.0;
            foreach (var modifier in effect.Modifiers ?? [])
            {
                if (modifier.Value is not { } value || value >= 1.0 || !ReducingOps.Contains(modifier.Op)) continue;
                switch (modifier.Attribute)
                {
                    case IncomingDamageMultiplier or DamageMitigationScale: incoming *= value; break;
                    case PhysicalIncomingDamageMultiplier: physical *= value; break;
                    case MagicalIncomingDamageMultiplier: magical *= value; break;
                }
            }
            var absorbs = tags.Contains(AbsorptionTag);
            var reduces = incoming < 1.0 || physical < 1.0 || magical < 1.0;
            foreach (var owner in owners)
            {
                if (!byAbility.TryGetValue(owner, out var accumulator)) byAbility[owner] = accumulator = new Accumulator();
                accumulator.Effects.Add(effect.Id);
                accumulator.Incoming *= incoming;
                accumulator.Physical *= physical;
                accumulator.Magical *= magical;
                accumulator.Absorbs |= absorbs;
                accumulator.Reduces |= reduces;
            }
        }

        var defenses = byAbility
            .Where(p => p.Value.Reduces || p.Value.Absorbs)
            .Select(p => new Defense(p.Key, p.Value.Incoming, p.Value.Physical, p.Value.Magical, p.Value.Absorbs, new([.. p.Value.Effects])))
            .ToList();
        return new Export(new([.. defenses]), buildDate);
    }

    private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
