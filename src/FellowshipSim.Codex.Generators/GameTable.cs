namespace FellowshipSim.Codex.Generators;

internal sealed record GameTable(string Name, string Summary, string KeyType, string ValueType, bool IgnoreCase, EquatableArray<TableEntry> Entries);
