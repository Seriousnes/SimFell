using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed record DropCandidates(IReadOnlyList<DropCandidate> Rows, IReadOnlyList<LeftOutDrop> LeftOut, bool ChangesCapacity)
{
    public static DropCandidates For(CharacterBuild build, IReadOnlyList<string> dungeons, int? dropTempers, int maxLegendaries,
        IReadOnlyDictionary<Modifier, double> values) =>
        Of(build, [.. GearItem.Of(build.Hero).Where(i => i.Dungeons.Any(dungeons.Contains))], dropTempers, maxLegendaries, values);

    public static DropCandidates Of(CharacterBuild build, IReadOnlyList<GearItem> drops, int? dropTempers, int maxLegendaries,
        IReadOnlyDictionary<Modifier, double> values)
    {
        var worn = build.WearingWholeGear();
        var capacity = GearCapacity.Of(worn);
        var ratings = new RatingValues(values);
        var rows = new List<DropCandidate>();
        var leftOut = new List<LeftOutDrop>();
        var changesCapacity = false;

        foreach (var item in drops)
        {
            foreach (var slot in GearSlots.Of(item.Kind))
            {
                var replaced = worn.Gear.FirstOrDefault(p => p.Slot == slot);
                var piece = new GearPiece(slot, item.Id, TempersOf(item));
                if (worn.Gear.Any(p => p.Slot != slot && p.ItemId == item.Id)) continue;
                if (replaced?.ItemId == item.Id && replaced.ToBagItem().IsAtLeast(piece.ToBagItem())) continue;
                var gear = Wear(worn.Gear, piece);
                var legendaries = gear.Where(p => p.Slot != slot && Find(p)?.Legendary == true).ToList();
                if (!item.Legendary || legendaries.Count < maxLegendaries)
                {
                    Add(item, slot, replaced, gear);
                    continue;
                }
                foreach (var legendary in legendaries)
                {
                    if (BestRegal(gear, legendary.Slot) is { } regal) Add(item, slot, replaced, Wear(gear, regal));
                    else leftOut.Add(new LeftOutDrop(item, legendary.Slot));
                }
            }
        }
        return new DropCandidates(rows, leftOut, changesCapacity);

        GearItem? Find(GearPiece piece) => GearItem.Find(build.Hero, piece.ItemId);

        int TempersOf(GearItem item) => Math.Min(dropTempers ?? item.MaxTempers, item.MaxTempers);

        GearPiece? BestRegal(IReadOnlyList<GearPiece> gear, GearSlot slot) =>
            drops.Where(i => !i.Legendary && i.Kind == GearSlots.Kind(slot) && gear.All(p => p.ItemId != i.Id))
                .OrderByDescending(i => ratings.Of(i.StatsAt(TempersOf(i)))).ThenBy(i => i.Id)
                .Select(i => new GearPiece(slot, i.Id, TempersOf(i))).FirstOrDefault();

        void Add(GearItem item, GearSlot slot, GearPiece? replaced, IReadOnlyList<GearPiece> gear)
        {
            var modifiers = ModifiersFor(gear);
            rows.Add(new DropCandidate(rows.Count + 1, item, slot, replaced == null ? null : Find(replaced),
                new BuildChange(Gear: gear, Modifiers: modifiers.Count > 0 ? modifiers : null,
                    ProtectiveEnchantIds: capacity.NecklaceTree && !GearCapacity.Of(new BuildChange(Gear: gear).ApplyTo(worn)).NecklaceTree ? [] : null)));
        }

        IReadOnlyList<ModifierChange> ModifiersFor(IReadOnlyList<GearPiece> gear)
        {
            var changed = new BuildChange(Gear: gear).ApplyTo(worn);
            var capacityNow = GearCapacity.Of(changed);
            if (capacityNow == capacity) return [];
            changesCapacity = true;
            return DropCandidates.ModifiersFor(changed, capacity, capacityNow, values);
        }
    }

    internal static IReadOnlyList<ModifierChange> ModifiersFor(CharacterBuild changed, GearCapacity before, GearCapacity after, IReadOnlyDictionary<Modifier, double> values)
    {
        var modifiers = new BuildModifiers(changed);
        var removed = modifiers.ToFit(after, values, fill: false);
        var room = EnchantSlots.TotalLimit(after) - EnchantSlots.TotalLimit(before) - removed.Sum(m => m.Count);
        return room > 0 ? MostAdded(modifiers.ToFit(after, values, fill: true), room) : removed;
    }

    private static IReadOnlyList<GearPiece> Wear(IReadOnlyList<GearPiece> gear, GearPiece piece) =>
        [.. gear.Where(p => p.Slot != piece.Slot).Append(piece).OrderBy(p => p.Slot)];

    private static IReadOnlyList<ModifierChange> MostAdded(IReadOnlyList<ModifierChange> changes, int most)
    {
        var kept = new List<ModifierChange>();
        foreach (var change in changes)
        {
            var count = Math.Min(change.Count, most);
            if (count == 0) continue;
            kept.Add(change with { Count = count });
            most -= Math.Max(0, count);
        }
        return kept;
    }
}
