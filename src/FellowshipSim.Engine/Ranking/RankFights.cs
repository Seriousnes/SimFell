namespace FellowshipSim.Engine.Ranking;

internal sealed class RankFights
{
    private readonly Dictionary<int, RankChunk> _unread = [];
    private double[] _values = [];
    private TargetErrorMoments _taken;
    private int _read;

    public int Count { get; private set; }

    public double Mean { get; private set; }

    public double Variance { get; private set; }

    public double MarginFloor { get; private set; }

    public ReadOnlySpan<double> Values => _values.AsSpan(0, Count);

    public int Chunks => _read + _unread.Count;

    public void Add(int chunk, RankChunk fights) => _unread[chunk] = fights;

    public void Read()
    {
        if (_unread.Count == 0) return;
        Array.Resize(ref _values, Chunks * RankSims.ChunkFights);
        while (_unread.Remove(_read, out var chunk))
        {
            chunk.Fights.CopyTo(_values, _read * RankSims.ChunkFights);
            _taken = _taken.Merge(new TargetErrorMoments(new DpsMoments(), chunk.UnmitigatedDamage, chunk.Seconds));
            _read++;
        }
        Count = _values.Length;
        MarginFloor = _taken.MarginFloor;
        Mean = MeanOf(Values);
        Variance = CovarianceOf(Values, Mean, Values, Mean);
    }

    public static double MeanOf(ReadOnlySpan<double> values)
    {
        var sum = 0.0;
        foreach (var value in values) sum += value;
        return sum / values.Length;
    }

    public static double CovarianceOf(ReadOnlySpan<double> left, double leftMean, ReadOnlySpan<double> right, double rightMean)
    {
        var sum = 0.0;
        for (var i = 0; i < left.Length; i++) sum += (left[i] - leftMean) * (right[i] - rightMean);
        return sum / left.Length;
    }
}
