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
public sealed class AbilityTagGenerator : IIncrementalGenerator
{
    private const string ClassName = "GameAbilityTags";
    private const string Skill = "AbilityType.Skill";
    private const string OffensiveSkill = "AbilityType.Skill.Offensive";
    private const string SecondarySkill = "AbilityType.Skill.Secondary";
    private const string Targeted = "AbilityType.Targeted";
    private const string Trait = "AbilityType.Trait";
    private const int EffectLogIdOffset = 1_000_000;

    private static readonly ImmutableArray<string> OutsideUndyingHeart =
    [
        SecondarySkill,
        "AbilityType.AutoAttack",
        "AbilityType.Defensive",
        "AbilityType.Interrupt",
        "AbilityType.Mounting",
        "AbilityType.Movement",
        "AbilityType.Relic",
        "AbilityType.SetBonus",
        "AbilityType.Taunt",
        Trait,
        "AbilityType.Utility",
    ];

    private static readonly ImmutableArray<string> OutsideTargetedOffensive = [.. OutsideUndyingHeart, "AbilityType.Control"];

    private static readonly TagQuery[] Queries =
    [
        new("Offensive", new([OffensiveSkill]), new([])),
        new("TargetedOffensive", new([OffensiveSkill, Targeted]), new(OutsideTargetedOffensive)),
        new("PrimarySkills", new([Skill]), new([SecondarySkill])),
        new("UndyingHeartSkills", new([Skill]), new(OutsideUndyingHeart)),
        new("TraitLogIds", new([Trait]), new([]), WithEffectLogIds: true),
    ];

    private sealed record TagQuery(string Name, EquatableArray<string> All, EquatableArray<string> None, bool WithEffectLogIds = false)
    {
        public bool Matches(IReadOnlyList<string> tags) => All.All(tag => Has(tags, tag)) && !None.Any(tag => Has(tags, tag));

        private static bool Has(IReadOnlyList<string> tags, string tag) =>
            tags.Any(own => own == tag || own.StartsWith(tag + ".", StringComparison.Ordinal));
    }

    private sealed record QueryAbilities(string Name, EquatableArray<int> Abilities);

    private sealed record Export(EquatableArray<QueryAbilities> Queries, string? BuildDate);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var export = context.AdditionalTextsProvider
            .Where(f => Path.GetFileName(f.Path) is ExportFiles.Entities or ExportFiles.Settings)
            .Collect()
            .Select((all, ct) => Read(all, ct));
        context.RegisterSourceOutput(export, (spc, e) =>
        {
            if (e != null) spc.AddSource(ClassName + ".g.cs", SourceText.From(Write(e), Encoding.UTF8));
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

        var abilities = Queries.Select(_ => new SortedSet<int>()).ToArray();
        foreach (var line in entities.Lines)
        {
            ct.ThrowIfCancellationRequested();
            var text = line.ToString();
            if (!text.StartsWith(AbilityLineStart, StringComparison.Ordinal) || !text.Contains(Skill) && !text.Contains(Trait)) continue;
            EntityDocument? document;
            try
            {
                document = JsonSerializer.Deserialize<EntityDocument>(text, EntityDocuments.Options);
            }
            catch (JsonException)
            {
                continue;
            }
            if (document is not AbilityDocument ability) continue;
            string[] tags = [.. ability.AbilityTags ?? []];
            for (var i = 0; i < Queries.Length; i++)
            {
                if (!Queries[i].Matches(tags)) continue;
                abilities[i].Add(ability.Id);
                if (Queries[i].WithEffectLogIds) abilities[i].UnionWith(EffectLogIds(ability));
            }
        }
        return new Export(new([.. Queries.Select((query, i) => new QueryAbilities(query.Name, new([.. abilities[i]])))]), buildDate);
    }

    private static IEnumerable<int> EffectLogIds(AbilityDocument ability) =>
        (ability.Applies ?? []).Concat(ability.Parts ?? []).Where(part => part.Type == EntityType.Effect).Select(part => part.Id + EffectLogIdOffset);

    private static string Write(Export export)
    {
        var source = new StringBuilder()
            .Append("// <auto-generated> by FellowshipSim.Codex.Generators from the game data")
            .Append(export.BuildDate != null ? $" of {export.BuildDate}" : "").Append(". </auto-generated>\n")
            .Append("#nullable enable\n")
            .Append("namespace ").Append(GameTables.Namespace).Append(";\n\n")
            .Append("public static partial class ").Append(ClassName).Append("\n{\n");
        var first = true;
        foreach (var query in export.Queries)
        {
            if (!first) source.Append('\n');
            first = false;
            source.Append("    public static global::System.Collections.Generic.IReadOnlySet<int> ").Append(query.Name)
                .Append(" { get; } = new global::System.Collections.Generic.HashSet<int>()\n    {\n");
            foreach (var ability in query.Abilities) source.Append("        ").Append(ability.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            source.Append("    };\n");
        }
        return source.Append("}\n").ToString();
    }
}
