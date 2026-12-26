using System.Collections.Concurrent;

namespace FellowshipSim.Core.Engine;

public sealed class ProcKey
{
    private const ulong HashOffset = 14695981039346656037UL;

    private const ulong HashPrime = 1099511628211UL;

    private const int StreamIdShift = 8;

    private static readonly ConcurrentDictionary<string, ProcKey> Keys = new(StringComparer.OrdinalIgnoreCase);

    private ProcKey(string name)
    {
        Name = name;
        StreamId = (long)(name.Aggregate(HashOffset, (hash, letter) => unchecked((hash ^ char.ToUpperInvariant(letter)) * HashPrime)) >> StreamIdShift);
    }

    public string Name { get; }

    public long StreamId { get; }

    public static ProcKey Of(string name) => Keys.GetOrAdd(name, static text => new ProcKey(text));

    public override string ToString() => Name;
}
