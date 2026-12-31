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
public sealed class PeriodicEffectGenerator : IIncrementalGenerator
{
    private const string ClassName = "GamePeriodicEffects";
    private const string ValueType = "global::FellowshipSim.Core.Domain.TickHaste";
    private const string DotTag = "EffectType.Dot";
    private const string HotTag = "EffectType.Hot";
    private const string UnaffectedTag = "EffectLogic.TickrateNotAffectedByHaste";
    private const string FixedRateTag = "EffectLogic.TickrateNotAffectedByHasteExclusively";
    private const string InstantPolicy = "Instant";

    private sealed record PeriodicEffect(int Id, string Haste);

    private sealed record Export(EquatableArray<PeriodicEffect> Effects, string? BuildDate);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var export = context.AdditionalTextsProvider
            .Where(f => Path.GetFileName(f.Path) is ExportFiles.Entities or ExportFiles.Settings)
            .Collect()
            .Select((all, ct) => Read(all, ct));
        context.RegisterSourceOutput(export, (spc, e) =>
        {
            if (e == null) return;
            var table = new GameTable("HasteByEffect", CSharpTypes.Int, ValueType, false,
                new([.. e.Effects.Select(p => new TableEntry(p.Id.ToString(CultureInfo.InvariantCulture), p.Haste))]));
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

        var effects = new List<PeriodicEffect>();
        foreach (var line in entities.Lines)
        {
            ct.ThrowIfCancellationRequested();
            var text = line.ToString();
            if (!text.StartsWith(EffectLineStart, StringComparison.Ordinal)) continue;
            EffectDocument? effect;
            try
            {
                effect = JsonSerializer.Deserialize<EntityDocument>(text, EntityDocuments.Options) as EffectDocument;
            }
            catch (JsonException)
            {
                continue;
            }
            if (effect?.EffectTags is not { } tags || !tags.Contains(DotTag) && !tags.Contains(HotTag)) continue;
            if (effect.DurationPolicy == InstantPolicy) continue;
            effects.Add(new PeriodicEffect(effect.Id, HasteOf(tags)));
        }
        return new Export(new([.. effects.OrderBy(e => e.Id)]), buildDate);
    }

    private static string HasteOf(IReadOnlyCollection<string> tags) =>
        tags.Contains(UnaffectedTag) ? $"{ValueType}.None"
        : tags.Contains(FixedRateTag) ? $"{ValueType}.Delay"
        : $"{ValueType}.Rate | {ValueType}.Delay";
}
