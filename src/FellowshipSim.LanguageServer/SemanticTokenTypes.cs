using FellowshipSim.Core.APL;

namespace FellowshipSim.LanguageServer;

/// <summary>The protocol's semantic token type of each <see cref="AplTokenKind"/>.</summary>
public static class SemanticTokenTypes
{
    /// <summary>Every kind's type, in the enum's order: <c>apl</c> and the kind's name.</summary>
    public static IReadOnlyList<string> All { get; } = Enum.GetValues<AplTokenKind>().Select(Of).ToList();

    public static string Of(AplTokenKind kind) => $"apl{kind}";

    /// <summary>The index of <paramref name="kind"/>'s type in <see cref="All"/>.</summary>
    public static int IndexOf(AplTokenKind kind) => Array.IndexOf(Enum.GetValues<AplTokenKind>(), kind);
}