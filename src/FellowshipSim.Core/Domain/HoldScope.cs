namespace FellowshipSim.Core.Domain;

internal readonly ref struct HoldScope
{
    private readonly Ability? _ability;
    private readonly bool _held;
    private readonly bool _required;

    public HoldScope(Ability? ability, bool? hold)
    {
        if (hold is not { } held || ability is not { CanHold: true }) return;
        _ability = ability;
        _held = ability.Held;
        _required = ability.HoldRequired;
        ability.Held = held;
        ability.HoldRequired = held;
    }

    public void Dispose()
    {
        if (_ability == null) return;
        _ability.Held = _held;
        _ability.HoldRequired = _required;
    }
}
