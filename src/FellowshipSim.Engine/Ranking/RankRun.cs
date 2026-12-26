using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed class RankRun
{
    public const int BatchChunks = 4;

    public const double WrongDropChance = 0.01;

    private readonly Lock _lock = new();
    private readonly RankRequest _request;
    private readonly List<Entry> _entries;
    private readonly List<RankStageReport> _reports = [];
    private readonly Queue<Entry> _waiting = new();
    private readonly double _clearErrors;
    private List<Entry> _inStage = [];
    private TaskCompletionSource _added = NewSignal();
    private int _unfinished;
    private long _chunksToGive;
    private long _fights;
    private long _expectedFights;
    private long _fullFights;
    private long _expectedFullFights;

    public RankRun(RankRequest request)
    {
        if (request.Options.Stages.Count == 0) throw new SimEngineException("A ranking needs at least one stage.");
        if (request.Candidates.GroupBy(c => c.Id).FirstOrDefault(g => g.Skip(1).Any()) is { } repeated)
        {
            throw new SimEngineException($"Two candidates have the ID {repeated.Key}.");
        }
        _request = request;
        _entries = [new Entry(0, null), .. request.Candidates.Select((c, i) => new Entry(i + 1, c))];
        _expectedFullFights = (1L + Math.Clamp(request.Options.FullResults, 0, request.Candidates.Count)) * request.Settings.Iterations;
        _clearErrors = ClearErrors(request.Candidates.Count, request.Options.Stages.Count);
        Begin(1, _entries);
    }

    public int Stage { get; private set; }

    public bool StagesDone { get; private set; }

    public RankProgress Progress
    {
        get
        {
            lock (_lock)
            {
                var stages = _request.Options.Stages.Count;
                return StagesDone || Stage == stages
                    ? new RankProgress(stages, stages, _fights + _fullFights, _expectedFights + _expectedFullFights, CandidatesLeft)
                    : new RankProgress(Stage, stages, _fights, _expectedFights, CandidatesLeft);
            }
        }
    }

    public static double ClearErrors(int candidates, int stages) =>
        Math.Sqrt(2 * Math.Log(Math.Max(1, candidates) * stages / (2 * WrongDropChance)));

    public IReadOnlyList<RankWork> Take(int runners)
    {
        lock (_lock)
        {
            var share = (int)Math.Clamp((_chunksToGive + runners - 1) / runners, 1, BatchChunks);
            var batch = new List<RankWork>();
            while (share > 0 && _waiting.TryPeek(out var entry))
            {
                var chunks = Math.Min(share, entry.WantedChunks - entry.NextChunk);
                batch.Add(new RankWork(entry.Index, entry.Candidate, Stage, entry.NextChunk, chunks));
                entry.NextChunk += chunks;
                share -= chunks;
                _chunksToGive -= chunks;
                if (entry.NextChunk == entry.WantedChunks) _waiting.Dequeue();
            }
            return batch;
        }
    }

    public void Add(IReadOnlyList<RankWorkResult> results)
    {
        lock (_lock)
        {
            foreach (var (index, firstChunk, chunks) in results)
            {
                var entry = _entries[index];
                for (var i = 0; i < chunks.Count; i++) entry.Fights.Add(firstChunk + i, chunks[i]);
                _fights += (long)chunks.Count * RankSims.ChunkFights;
                if (entry.Ended) _unfinished--;
            }
            _added.TrySetResult();
            _added = NewSignal();
        }
    }

    private Task? WaitForAdded()
    {
        lock (_lock) return _unfinished > 0 ? _added.Task : null;
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void EndRound()
    {
        lock (_lock)
        {
            if (StagesDone || _unfinished > 0) throw new InvalidOperationException($"Stage {Stage} has {_unfinished} builds with fights to run.");
            foreach (var entry in _inStage) entry.Fights.Read();
            if (!WantMoreFights()) EndStage();
        }
    }

    private void EndStage()
    {
        var candidates = _inStage.Where(e => e.Candidate != null).ToList();
        var reached = CurrentStage.SurvivorsReach == RankReach.Base ? Worn : Ranked(_inStage).First();
        var kept = Ranked(candidates.Where(e => !IsClearlyBehind(e, reached))).ToList();
        var survivors = kept.Take(CurrentStage.MostSurvivors).ToList();
        _reports.Add(new RankStageReport(candidates.Count, survivors.Count, kept.Count > survivors.Count, _fights, CurrentStage.TargetError));
        if (Stage < _request.Options.Stages.Count && !IsDecided(survivors)) Begin(Stage + 1, [Worn, .. survivors]);
        else StagesDone = true;
    }

    private bool IsDecided(IReadOnlyList<Entry> survivors) => survivors.Count == 0
        || CurrentStage.SurvivorsReach == RankReach.Leader && IsClearlyBehind(Worn, survivors[0]) && survivors.All(e => e.Fights.Values.SequenceEqual(survivors[0].Fights.Values));

    private bool IsClearlyBehind(Entry entry, Entry reached)
    {
        var difference = PairedDifference.Of(entry.Fights, reached.Fights, Worn.Fights);
        return (LowerFirst ? difference.Mean : -difference.Mean) > _clearErrors * difference.Error;
    }

    public async Task RunStagesAsync(int runners, Func<int, IReadOnlyList<RankWork>, CancellationToken, Task<IReadOnlyList<RankWorkResult>>> sims,
        IProgress<RankProgress>? progress, CancellationToken ct)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        while (!StagesDone)
        {
            ct.ThrowIfCancellationRequested();
            await Task.WhenAll(Enumerable.Range(0, Math.Max(1, runners)).Select(RunAsync));
            ct.ThrowIfCancellationRequested();
            EndRound();
        }

        async Task RunAsync(int runner)
        {
            try
            {
                while (true)
                {
                    stop.Token.ThrowIfCancellationRequested();
                    var added = WaitForAdded();
                    if (added == null) return;
                    var batch = Take(Math.Max(1, runners));
                    if (batch.Count == 0)
                    {
                        await added.WaitAsync(stop.Token);
                        continue;
                    }
                    Add(await sims(runner, batch, stop.Token));
                    Report(progress);
                }
            }
            catch
            {
                await stop.CancelAsync();
                throw;
            }
        }
    }

    public async Task<RankResult> FinishAsync(Func<SimcProfile, IProgress<SimProgress>, Task<SimResult>> simulate, IProgress<RankProgress>? progress)
    {
        var rows = Rows();
        var best = rows.Take(_request.Options.FullResults).ToList();
        _expectedFullFights = (1L + best.Count) * _request.Settings.Iterations;
        var results = new List<RankedResult>();
        foreach (var entry in best.Prepend(Worn))
        {
            var before = _fullFights;
            var result = await simulate(RankSims.ProfileOf(_request.Base, entry.Candidate), new FullProgress(completed => FullFights(before + completed, progress)));
            _expectedFullFights += result.Iterations - _request.Settings.Iterations;
            FullFights(before + result.Iterations, progress);
            results.Add(new RankedResult(entry.Candidate?.Id, result));
        }
        return new RankResult(RowOf(Worn, null), rows.Select(e => RowOf(e, rows[0])).ToList(), _reports, results);
    }

    private int CandidatesLeft => _unfinished - (Worn.Ended ? 0 : 1);

    private RankStage CurrentStage => _request.Options.Stages[Stage - 1];

    private bool LowerFirst => _request.Options.Measure == RankMeasure.Ehrps;

    private Entry Worn => _entries[0];

    private void Begin(int stage, List<Entry> entries)
    {
        Stage = stage;
        _inStage = entries;
        _fights = _expectedFights = 0;
        foreach (var entry in entries) entry.LastStage = stage;
        WantMoreFights();
    }

    private bool WantMoreFights()
    {
        var most = 0;
        foreach (var entry in _inStage.Where(e => e.Candidate != null))
        {
            var wanted = FightsFor(entry);
            most = Math.Max(most, wanted);
            Want(entry, wanted);
        }
        Want(Worn, _inStage.Count > 1 ? most : FightsFor(Worn));
        return _unfinished > 0;
    }

    private int FightsFor(Entry entry)
    {
        if (entry.Fights.Count == 0) return CurrentStage.FightsFor(0, 0);
        var variance = entry == Worn ? Worn.Fights.Variance : PairedDifference.Of(entry.Fights, Worn.Fights).Variance;
        var mean = Math.Max(Math.Abs(Worn.Fights.Mean), Worn.Fights.MarginFloor);
        return CurrentStage.FightsFor(mean > 0 ? Math.Sqrt(variance) / mean * Percentage.PerFraction : double.PositiveInfinity, entry.Fights.Count);
    }

    private void Want(Entry entry, int fights)
    {
        var more = fights / RankSims.ChunkFights - entry.WantedChunks;
        if (more <= 0) return;
        entry.WantedChunks += more;
        _chunksToGive += more;
        _expectedFights += (long)more * RankSims.ChunkFights;
        _unfinished++;
        _waiting.Enqueue(entry);
    }

    private List<Entry> Rows() =>
        _entries.Skip(1).GroupBy(e => e.LastStage).OrderByDescending(g => g.Key).SelectMany(Ranked).ToList();

    private IEnumerable<Entry> Ranked(IEnumerable<Entry> entries) =>
        (LowerFirst ? entries.OrderBy(GainOf) : entries.OrderByDescending(GainOf)).ThenBy(e => e.Index);

    private double GainOf(Entry entry) => PairedDifference.GainOf(entry.Fights, Worn.Fights);

    private RankRow RowOf(Entry entry, Entry? best) => new(entry.Candidate?.Id, Worn.Fights.Mean + GainOf(entry),
        DpsMoments.MarginOf(Math.Sqrt(entry.Fights.Variance), entry.Fights.Count), entry.Fights.Count, entry.LastStage,
        best == null ? null : PairedDifference.Of(entry.Fights, Worn.Fights).Margin,
        best == null || entry == best ? null : PairedDifference.Of(entry.Fights, best.Fights, Worn.Fights).Margin);

    private void Report(IProgress<RankProgress>? progress)
    {
        if (progress == null) return;
        lock (_lock) progress.Report(Progress);
    }

    private void FullFights(long fights, IProgress<RankProgress>? progress)
    {
        lock (_lock)
        {
            _fullFights = fights;
            Report(progress);
        }
    }

    private sealed class Entry(int index, RankCandidate? candidate)
    {
        public int Index { get; } = index;
        public RankCandidate? Candidate { get; } = candidate;
        public RankFights Fights { get; } = new();
        public int WantedChunks { get; set; }
        public int NextChunk { get; set; }
        public int LastStage { get; set; }

        public bool Ended => Fights.Chunks == WantedChunks;
    }

    private sealed class FullProgress(Action<int> completed) : IProgress<SimProgress>
    {
        public void Report(SimProgress value) => completed(value.CompletedFights);
    }
}
