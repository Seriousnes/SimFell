namespace FellowshipSim.Core.Customization;

public static class GearFit
{
    public static IReadOnlyList<EnchantSlot> Kinds { get; } =
        [EnchantSlot.Aspects, EnchantSlot.Sigils, EnchantSlot.Glyphs, EnchantSlot.StatEnchants, EnchantSlot.Gems];

    public static int GearLimit(EnchantSlot kind, GearCapacity capacity) =>
        EnchantSlots.MostOfAKindPerPiece * (TakesOtherPieces(kind) ? capacity.Pieces : capacity.ArmorPieces);

    public static int WeaponLimit(EnchantSlot kind, GearCapacity capacity) => !capacity.Weapon ? 0 : kind switch
    {
        EnchantSlot.Aspects => EnchantSlots.WeaponAspects,
        EnchantSlot.Sigils => EnchantSlots.WeaponSigils,
        EnchantSlot.StatEnchants => EnchantSlots.WeaponStatEnchants,
        _ => 0,
    };

    public static bool Fits(Func<EnchantSlot, int> used, GearCapacity capacity, Func<EnchantSlot, int>? distinct = null) =>
        Overflow(used, capacity, distinct) == 0;

    public static int Overflow(Func<EnchantSlot, int> used, GearCapacity capacity, Func<EnchantSlot, int>? distinct = null) =>
        Overflow(Kinds.Select(used).ToArray(), capacity, Distinct(distinct));

    public static int Room(EnchantSlot kind, Func<EnchantSlot, int> used, GearCapacity capacity, Func<EnchantSlot, int>? distinct = null, bool another = true)
    {
        var counts = Kinds.Select(used).ToArray();
        var different = Distinct(distinct);
        var kindIndex = IndexOf(kind);
        var most = GearLimit(kind, capacity) + WeaponLimit(kind, capacity) - counts[kindIndex];
        var room = 0;
        while (room < most)
        {
            counts[kindIndex]++;
            if (another && room == 0) different[kindIndex]++;
            if (Overflow(counts, capacity, different) > 0) break;
            room++;
        }
        return room;
    }

    private static int[] Distinct(Func<EnchantSlot, int>? distinct) =>
        Kinds.Select(k => distinct?.Invoke(k) ?? int.MaxValue / 2).ToArray();

    private static bool TakesOtherPieces(EnchantSlot kind) => kind is EnchantSlot.StatEnchants or EnchantSlot.Gems;

    private static int IndexOf(EnchantSlot kind)
    {
        for (var i = 0; i < Kinds.Count; i++)
        {
            if (Kinds[i] == kind) return i;
        }
        throw new ArgumentOutOfRangeException(nameof(kind), kind, "Protective enchants are not on gear.");
    }

    private const int Source = 0, Armor = 6, Other = 7, Tree = 8, Sink = 9, Nodes = 10;

    private static int Overflow(int[] counts, GearCapacity capacity, int[] distinct)
    {
        var edges = new int[Nodes, Nodes];
        var per = EnchantSlots.MostOfAKindPerPiece;
        for (var i = 0; i < Kinds.Count; i++)
        {
            var kind = Kinds[i];
            edges[Source, 1 + i] = counts[i];
            edges[1 + i, Armor] = per * capacity.ArmorPieces;
            if (TakesOtherPieces(kind)) edges[1 + i, Other] = per * capacity.OtherPieces;
            edges[1 + i, Tree] = Math.Min(WeaponLimit(kind, capacity), distinct[i]);
        }
        edges[Armor, Sink] = EnchantSlots.SlotsPerPiece * capacity.ArmorPieces;
        edges[Other, Sink] = EnchantSlots.SlotsPerPiece * capacity.OtherPieces;
        edges[Tree, Sink] = EnchantSlots.WeaponTotal(capacity);
        return counts.Sum() - MaxFlow(edges);
    }

    private static int MaxFlow(int[,] capacity)
    {
        var flow = 0;
        var from = new int[Nodes];
        while (true)
        {
            Array.Fill(from, -1);
            from[Source] = Source;
            var queue = new Queue<int>([Source]);
            while (queue.Count > 0 && from[Sink] < 0)
            {
                var node = queue.Dequeue();
                for (var next = 0; next < Nodes; next++)
                {
                    if (from[next] >= 0 || capacity[node, next] <= 0) continue;
                    from[next] = node;
                    queue.Enqueue(next);
                }
            }
            if (from[Sink] < 0) return flow;
            var push = int.MaxValue;
            for (var node = Sink; node != Source; node = from[node]) push = Math.Min(push, capacity[from[node], node]);
            for (var node = Sink; node != Source; node = from[node])
            {
                capacity[from[node], node] -= push;
                capacity[node, from[node]] += push;
            }
            flow += push;
        }
    }
}
