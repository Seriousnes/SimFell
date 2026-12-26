namespace FellowshipSim.Engine.Ranking;

internal sealed class RankFights
{
    private readonly Dictionary<int, RankChunk> _chunks = [];
    private double[] _values = [];

    public int Count { get; private set; }

    public double Mean { get; private set; }

    public double Variance { get; private set; }

    public double MarginFloor { get; private set; }

    public ReadOnlySpan<double> Values => _values.AsSpan(0, Count);

    public int Chunks => _chunks.Count;

    public void Add(int chunk, RankChunk fights) => _chunks[chunk] = fights;

    public void Read()
    {
        if (_chunks.Count * RankSims.ChunkFights == Count) return;
        var moments = new TargetErrorMoments();
        Array.Resize(ref _values, _chunks.Count * RankSims.ChunkFights);
        for (var chunk = 0; chunk < _chunks.Count; chunk++)
        {
            var (fights, unmitigated, seconds) = _chunks[chunk];
            fights.CopyTo(_values, chunk * RankSims.ChunkFights);
            moments = moments.Merge(new TargetErrorMoments(new DpsMoments(), unmitigated, seconds));
        }
        Count = _values.Length;
        MarginFloor = moments.MarginFloor;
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
