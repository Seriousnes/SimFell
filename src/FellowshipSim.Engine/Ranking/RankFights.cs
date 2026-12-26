namespace FellowshipSim.Engine.Ranking;

internal sealed class RankFights
{
    private readonly Dictionary<int, RankChunk> _unread = [];
    private readonly List<TargetErrorMoments> _taken = [];
    private double[] _values = [];

    public int Count { get; private set; }

    public double Mean { get; private set; }

    public double Variance { get; private set; }

    public ReadOnlySpan<double> Values => _values.AsSpan(0, Count);

    public int Chunks => _taken.Count + _unread.Count;

    public void Add(int chunk, RankChunk fights) => _unread[chunk] = fights;

    public void Read()
    {
        var next = _taken.Count;
        while (_unread.ContainsKey(next)) next++;
        if (next == _taken.Count) return;
        Array.Resize(ref _values, next * RankSims.ChunkFights);
        while (_unread.Remove(_taken.Count, out var chunk))
        {
            chunk.Fights.CopyTo(_values, _taken.Count * RankSims.ChunkFights);
            _taken.Add(_taken.LastOrDefault().Merge(new TargetErrorMoments(new DpsMoments(), chunk.UnmitigatedDamage, chunk.Seconds)));
        }
        Count = _values.Length;
        Mean = MeanOf(Values);
        Variance = VarianceOf(Values, Mean);
    }

    public double MarginFloorOver(int fights) => _taken[fights / RankSims.ChunkFights - 1].MarginFloor;

    public static double MeanOf(ReadOnlySpan<double> values)
    {
        var sum = 0.0;
        foreach (var value in values) sum += value;
        return sum / values.Length;
    }

    public static double VarianceOf(ReadOnlySpan<double> values, double mean)
    {
        var sum = 0.0;
        foreach (var value in values) sum += (value - mean) * (value - mean);
        return sum / values.Length;
    }
}
