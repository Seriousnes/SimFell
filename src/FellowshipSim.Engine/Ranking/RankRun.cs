using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed class RankRun
{
    public const int BatchChunks = 8;

    public const double WrongDropChance = 0.01;

    private readonly Lock _lock = new();
    private readonly RankRequest _request;
    private readonly List<Entry> _entries;
    private readonly List<RankStageReport> _reports = [];
    private readonly Queue<Entry> _waiting = new();
    private readonly List<Entry> _withTheirFights = [];
    private double? _percentBase;
    private List<Entry> _inStage = [];
    private TaskCompletionSource _added = NewSignal();
    private readonly HashSet<Entry> _finished = [];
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
        _entries = [new Entry(0, null, request.Options.Measure), .. request.Candidates.Select((c, i) => new Entry(i + 1, c, request.Options.Measure))];
        _expectedFullFights = request.Options.FullResults > 0 ? (1L + Math.Min(request.Options.FullResults, request.Candidates.Count)) * request.Settings.Iterations : 0;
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
                return StagesDone
                    ? new RankProgress(stages + 1, stages, _fullFights, _expectedFullFights)
                    : new RankProgress(Stage, stages, _fights, _expectedFights, _finished.Count(e => e != Worn), Candidates);
            }
        }
    }

    public static double ClearErrors(int candidates, int stages, double degreesOfFreedom) =>
        StudentT.ErrorsOf(Math.Sqrt(2 * Math.Log((double)Math.Max(1, candidates) * stages / (2 * WrongDropChance))), degreesOfFreedom);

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
                if (entry.HasItsFights) _withTheirFights.Add(entry);
            }
            FinishOrTopUp();
            _added.TrySetResult();
            _added = NewSignal();
        }
    }

    private Task? WaitForAdded()
    {
        lock (_lock) return HasTheStagesFights ? null : _added.Task;
    }

    private bool HasTheStagesFights => _finished.Count == _inStage.Count;

    private int Candidates => _inStage.Count - 1;

    private void FinishOrTopUp()
    {
        if (_percentBase == null && !_withTheirFights.Contains(Worn)) return;
        foreach (var entry in _withTheirFights) entry.Fights.Read();
        _percentBase ??= Worn.Fights.PercentBase;
        foreach (var entry in _withTheirFights)
        {
            var fights = CurrentStage.WithTopUp(DeviationPercentOf(entry), entry.Fights.Count, ShareOf(entry));
            if (fights > entry.Fights.Count) Want(entry, fights);
            else _finished.Add(entry);
        }
        _withTheirFights.Clear();
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void EndStage()
    {
        lock (_lock)
        {
            if (StagesDone || !HasTheStagesFights) throw new InvalidOperationException($"Stage {Stage} has builds with fights to run.");
            KeepSurvivors();
        }
    }

    private void KeepSurvivors()
    {
        var candidates = _inStage.Where(e => e.Candidate != null).ToList();
        var reached = CurrentStage.SurvivorsReach == RankReach.Base ? Worn : Ranked(_inStage).First();
        var kept = Ranked(candidates.Where(e => !IsClearlyBehind(e, reached))).ToList();
        var survivors = kept.Take(CurrentStage.MostSurvivors).ToList();
        _reports.Add(new RankStageReport(candidates.Count, survivors.Count, kept.Count > survivors.Count, _fights, CurrentStage.TargetError, CurrentStage.Precision));
        if (Stage < _request.Options.Stages.Count && survivors.Count > 0) Begin(Stage + 1, [Worn, .. survivors]);
        else StagesDone = true;
    }

    private bool IsClearlyBehind(Entry entry, Entry reached)
    {
        var difference = SampleDifference.Of(entry.Fights.Sample, reached.Fights.Sample);
        return (LowerFirst ? difference.Mean : -difference.Mean)
            > ClearErrors(_request.Candidates.Count, _request.Options.Stages.Count, difference.DegreesOfFreedom) * difference.Error;
    }

    public async Task RunStagesAsync(int runners, Func<int, IReadOnlyList<RankWork>, CancellationToken, Task<IReadOnlyList<RankWorkResult>>> sims,
        IProgress<RankProgress>? progress, CancellationToken ct)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        while (!StagesDone)
        {
            ct.ThrowIfCancellationRequested();
            Report(progress);
            await Task.WhenAll(Enumerable.Range(0, Math.Max(1, runners)).Select(RunAsync));
            ct.ThrowIfCancellationRequested();
            EndStage();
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

    public async Task<RankResult> FinishAsync(Func<SimcProfile, SimSettings, IProgress<SimProgress>, Task<SimResult>> simulate, IProgress<RankProgress>? progress)
    {
        var rows = Rows();
        IReadOnlyList<Entry> full = _request.Options.FullResults > 0 ? [Worn, .. rows.Take(_request.Options.FullResults)] : [];
        _expectedFullFights = (long)full.Count * _request.Settings.Iterations;
        var results = new List<RankedResult>();
        foreach (var entry in full)
        {
            var before = _fullFights;
            var result = await simulate(RankSims.ProfileOf(_request.Base, entry.Candidate),
                _request.Settings.SeededFor(RunPart.FullResults, build: entry.Index), new FullProgress(completed => FullFights(before + completed, progress)));
            _expectedFullFights += result.Iterations - _request.Settings.Iterations;
            FullFights(before + result.Iterations, progress);
            results.Add(new RankedResult(entry.Candidate?.Id, result));
        }
        return new RankResult(RowOf(Worn, null), rows.Select(e => RowOf(e, rows[0])).ToList(), _reports, results);
    }

    private RankStage CurrentStage => _request.Options.Stages[Stage - 1];

    private bool LowerFirst => _request.Options.Measure == RankMeasure.Ehrps;

    private Entry Worn => _entries[0];

    private void Begin(int stage, List<Entry> entries)
    {
        Stage = stage;
        _inStage = entries;
        _fights = _expectedFights = 0;
        _finished.Clear();
        _percentBase = Worn.Fights.Count > 0 ? Worn.Fights.PercentBase : null;
        foreach (var entry in entries)
        {
            entry.LastStage = stage;
            Want(entry, BlockOf(entry));
            if (entry.HasItsFights) _withTheirFights.Add(entry);
        }
        FinishOrTopUp();
    }

    private int BlockOf(Entry entry) => entry.Fights.Count > 0
        ? CurrentStage.Block(DeviationPercentOf(entry), entry.Fights.Count, ShareOf(entry))
        : entry == Worn ? CurrentStage.WornBlock(Candidates) : CurrentStage.Block();

    private RankStage.Share ShareOf(Entry entry) => entry == Worn ? CurrentStage.OfWorn(Candidates) : CurrentStage.OfCandidate(Candidates);

    private double DeviationPercentOf(Entry entry)
    {
        var deviation = Math.Sqrt(entry.Fights.Sample.Variance);
        return deviation > 0 ? deviation / _percentBase!.Value * Percentage.PerFraction : 0;
    }

    private void Want(Entry entry, int fights)
    {
        var more = fights / RankSims.ChunkFights - entry.WantedChunks;
        if (more <= 0) return;
        if (entry.NextChunk == entry.WantedChunks) _waiting.Enqueue(entry);
        entry.WantedChunks += more;
        _chunksToGive += more;
        _expectedFights += (long)more * RankSims.ChunkFights;
    }

    private List<Entry> Rows() =>
        _entries.Skip(1).GroupBy(e => e.LastStage).OrderByDescending(g => g.Key).SelectMany(Ranked).ToList();

    private IEnumerable<Entry> Ranked(IEnumerable<Entry> entries) =>
        (LowerFirst ? entries.OrderBy(MeanOf) : entries.OrderByDescending(MeanOf)).ThenBy(e => e.Index);

    private static double MeanOf(Entry entry) => entry.Fights.Sample.Mean;

    private RankRow RowOf(Entry entry, Entry? best) => new(entry.Candidate?.Id, MeanOf(entry),
        DpsMoments.MarginOf(Math.Sqrt(entry.Fights.Sample.Variance), entry.Fights.Count), entry.Fights.Count, entry.LastStage,
        best == null ? null : SampleDifference.Of(entry.Fights.Sample, Worn.Fights.Sample).Margin,
        best == null || entry == best ? null : SampleDifference.Of(entry.Fights.Sample, best.Fights.Sample).Margin,
        _request.Options.Stages[entry.LastStage - 1].Precision);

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

    private sealed class Entry(int index, RankCandidate? candidate, RankMeasure measure)
    {
        public int Index { get; } = index;
        public RankCandidate? Candidate { get; } = candidate;
        public RankFights Fights { get; } = new(measure);
        public int WantedChunks { get; set; }
        public int NextChunk { get; set; }
        public int LastStage { get; set; }

        public bool HasItsFights => Fights.Chunks == WantedChunks;
    }

    private sealed class FullProgress(Action<int> completed) : IProgress<SimProgress>
    {
        public void Report(SimProgress value) => completed(value.CompletedFights);
    }
}
