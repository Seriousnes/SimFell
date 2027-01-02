namespace FellowshipSim.UI.Shared;

public sealed record SelectOption(string Key, string Label, bool Selected, string? Tooltip = null, string? Icon = null, bool Invalid = false);
