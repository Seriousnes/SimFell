namespace FellowshipSim.Core.Overrides;

public sealed class Tunings
{
    private static class Compiled<T> where T : RecordTuning, new()
    {
        public static readonly T Values = new();
    }

    private readonly Dictionary<Type, RecordTuning>? _copies;

    private readonly Dictionary<RetunedAura, AuraDef> _auras = [];

    private Tunings() { }

    internal Tunings(Dictionary<Type, RecordTuning> copies) => _copies = copies;

    public static Tunings Default { get; } = new();

    public T Of<T>() where T : RecordTuning, new() =>
        _copies != null && _copies.TryGetValue(typeof(T), out var copy) ? (T)copy : Compiled<T>.Values;

    public AuraDef Aura(AuraDef aura)
    {
        if (_copies == null || aura.Retuned is not { } retuned || !ReferenceEquals(retuned.Compiled, aura)) return aura;
        if (_auras.TryGetValue(retuned, out var tuned)) return tuned;
        tuned = retuned.Make(this);
        _auras.Add(retuned, tuned);
        return tuned;
    }

    internal static Tunings SetOnce(Tunings? current, Tunings value) => current == null
        ? value
        : throw new InvalidOperationException("The tunings of a hero, talent or gear record are set once, before the record reads a value.");
}
