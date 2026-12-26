using FellowshipSim.Core.APL;
using FellowshipSim.Core.Import;
using Superpower;

namespace FellowshipSim.Engine.Ranking;

public sealed class RankSims
{
    public const int ChunkFights = DpsMoments.TargetErrorMinimumFights;

    private readonly record struct CandidateSim(MonteCarloSimulator Simulator, FightOptions Fight);

    private readonly SimcProfile _base;
    private readonly SimSettings _settings;
    private readonly RankOptions _options;
    private readonly AplActionLists _actions;

    public RankSims(SimcProfile baseProfile, SimSettings settings, RankOptions options)
    {
        SimChunks.CheckDungeon(settings);
        try
        {
            _actions = AplParser.ParseScript(baseProfile.ActionList);
        }
        catch (ParseException exception)
        {
            throw new SimEngineException(exception.Message, exception);
        }
        _base = baseProfile;
        _settings = settings;
        _options = options;
    }

    public IReadOnlyList<RankWorkResult> Run(IReadOnlyList<RankWork> batch, CancellationToken ct = default) =>
        batch.Select(work => new RankWorkResult(work.Index, work.FirstChunk, Run(work, ct))).ToList();

    private IReadOnlyList<RankChunk> Run(RankWork work, CancellationToken ct)
    {
        var (simulator, fight) = SimOf(work.Candidate);
        var chunks = new List<RankChunk>(work.Chunks);
        for (var chunk = work.FirstChunk; chunk < work.FirstChunk + work.Chunks; chunk++)
        {
            chunks.Add(ChunkOf(simulator.RunMeasures(chunk * ChunkFights, ChunkFights, SimTime.FromSeconds(_settings.DurationSeconds),
                _settings.TargetCount, _settings.FirstSeed, ct, fight), _options.Measure));
        }
        return chunks;
    }

    private CandidateSim SimOf(RankCandidate? candidate)
    {
        try
        {
            var profile = ProfileOf(_base, candidate);
            return new CandidateSim(new MonteCarloSimulator(profile.Build, _actions), _settings.FightFor(profile));
        }
        catch (Exception exception) when (exception is ParseException or InvalidOperationException)
        {
            throw new SimEngineException(candidate == null ? exception.Message : $"Candidate {candidate.Id}: {exception.Message}", exception);
        }
    }

    public static SimcProfile ProfileOf(SimcProfile baseProfile, RankCandidate? candidate) =>
        candidate == null ? baseProfile : baseProfile with { Build = candidate.Change.ApplyTo(baseProfile.Build) };

    private static RankChunk ChunkOf(FightMeasures fights, RankMeasure measure) => measure switch
    {
        RankMeasure.Dps => new RankChunk(fights.Dps),
        RankMeasure.Ehrps when fights.Ehrps is { } ehrps => new RankChunk(ehrps, fights.UnmitigatedDamage, fights.Seconds),
        RankMeasure.Hps when fights.Hps is { } hps => new RankChunk(hps),
        _ => throw new SimEngineException($"The sim has no {measure.ToString().ToUpperInvariant()} to rank by."),
    };
}
