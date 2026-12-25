using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed class CombinationKeys
{
    private readonly CombinationKey[][] _keys = [.. GearSlots.All.Select(_ => Array.Empty<CombinationKey>())];
    private readonly IReadOnlyList<GearSlot> _slots;

    public CombinationKeys(BagSelection selection, bool armorCounts)
    {
        _slots = [.. selection.Options.Where(o => o.Value.Count > 0).Select(o => o.Key).Order()];
        foreach (var (slot, pieces) in selection.Options)
        {
            _keys[(int)slot] = [.. pieces.Select(p => GearItem.Find(selection.Hero, p.ItemId) is { } item ? CombinationKey.Of(item, p.Tempers, armorCounts) : default)];
        }
    }

    public CombinationKey Of(GearSlot slot, int option) => _keys[(int)slot][option];

    public CombinationKey Of(BagCandidate candidate) => Of(candidate, _slots);

    internal CombinationKey Of(BagCandidate candidate, IReadOnlyList<GearSlot> slots)
    {
        var sum = default(CombinationKey);
        foreach (var slot in slots) sum += Of(slot, candidate.Option(slot));
        return sum;
    }
}
