using FellowshipSim.Core.APL;
using FellowshipSim.Core.Import;
using Superpower;

namespace FellowshipSim.Engine.Ranking;

public sealed class RankSims
{
    public const int ChunkFights = DpsMoments.TargetErrorMinimumFights;

    private const int ChunkRunFights = int.MaxValue;

    private const double ChunkRunTargetError = 1;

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
        batch.Select(work => new RankWorkResult(work.Index, Run(work, ct))).ToList();

    private TargetErrorMoments Run(RankWork work, CancellationToken ct)
    {
        var (simulator, fight) = SimOf(work.Candidate);
        var stage = _options.Stages[work.Stage - 1];
        var moments = work.Moments;
        for (var chunk = 0; chunk < work.MostChunks && !stage.Ends(moments); chunk++)
        {
            var fights = simulator.RunChunk((int)(moments.Fights.Count / ChunkFights), SimTime.FromSeconds(_settings.DurationSeconds),
                ChunkRunFights, _settings.TargetCount, _settings.FirstSeed, cancellationToken: ct, fight: fight, targetError: ChunkRunTargetError);
            moments = moments.Merge(MomentsOf(fights, _options.Measure));
        }
        return moments;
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

    public static TargetErrorMoments MomentsOf(MonteCarloChunk chunk, RankMeasure measure) => measure switch
    {
        RankMeasure.Dps => new DpsMoments(chunk.Count, chunk.Mean, chunk.SquaredDeviations),
        RankMeasure.Ehrps when chunk.Report.Health is { ExternalHealing: not null } => chunk.ErrorMoments,
        RankMeasure.Hps when chunk.Report.Health is { Series: { } series, Healing.Count: > 0 } =>
            series.FightHps.Aggregate(new DpsMoments(), (moments, hps) => moments.Merge(new DpsMoments(1, hps, 0))),
        _ => throw new SimEngineException($"The sim has no {measure.ToString().ToUpperInvariant()} to rank by."),
    };
}
