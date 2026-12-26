namespace FellowshipSim.Engine.Ranking;

internal sealed class RankFights(RankMeasure measure)
{
    private readonly Dictionary<int, RankChunk> _unread = [];
    private TargetErrorMoments _read;
    private int _readChunks;

    public FightSample Sample => new(_read.Fights.Mean, _read.Fights.SquaredDeviations / (Count - 1), Count);

    public int Count => (int)_read.Fights.Count;

    public double PercentBase => Math.Max(Math.Abs(_read.Fights.Mean), measure == RankMeasure.Ehrps ? _read.MarginFloor : 0);

    public int Chunks => _readChunks + _unread.Count;

    public void Add(int chunk, RankChunk fights) => _unread[chunk] = fights;

    public void Read()
    {
        while (_unread.Remove(_readChunks, out var chunk))
        {
            _read = _read.Merge(new TargetErrorMoments(MomentsOf(chunk), chunk.UnmitigatedDamage, chunk.Seconds));
            _readChunks++;
        }
    }

    private DpsMoments MomentsOf(RankChunk chunk)
    {
        var moments = new DpsMoments();
        for (var i = 0; i < chunk.Dps.Length; i++) moments = moments.Merge(new DpsMoments(1, measure == RankMeasure.Dps ? chunk.Dps[i] : chunk.Survival![i], 0));
        return moments;
    }
}
