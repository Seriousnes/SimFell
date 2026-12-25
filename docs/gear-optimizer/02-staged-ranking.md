# 02. Staged ranking in the engine

Branch `gear-02-ranking`. Needs 00. Read the [shared page](README.md) first.

## Goal

One engine call sims thousands of builds in stages, drops the worst after each stage, and returns every candidate's row.

```csharp
Task<RankResult> RankAsync(RankRequest request, IProgress<RankProgress>? progress = null, CancellationToken ct = default);
```

## Starting points

- `src/FellowshipSim.Engine/ISimEngine.cs`, `LocalSimEngine.cs`, `SimChunks.cs`.
- `src/FellowshipSim.Core/Engine/MonteCarloSimulator.cs`: `RunChunk` runs the fights of one chunk by its index, so a later
  chunk continues an earlier run with new seeds.
- `src/FellowshipSim.Core/Engine/DpsMoments.cs`, `MonteCarloChunk.cs` (`ErrorMoments`, `Report.Health`).
- `src/FellowshipSim.Service/Services/RemoteSimEngine.cs`, `src/FellowshipSim.EngineServer/Controllers/SimController.cs`: a sim's
  request and its stream of `SimStreamLine`.
- `src/FellowshipSim.Web/WorkerSimEngine.cs`, `SimWorkerPool.cs`, `SimWorker.cs`, `wwwroot/sim/simPool.js`,
  `wwwroot/sim/worker.js`.
- Tests: `SimEngineContractTests`, `RemoteSimEngineTests`, `MonteCarloChunkTests`.

## Work

1. `RankRun` in `src/FellowshipSim.Engine/Ranking/` has the stage logic and runs no fight itself. It gives the next candidates
   and chunks to run, takes each candidate's moments, ends a stage, picks the survivors and builds the `RankResult`. Each
   engine drives the same class.
2. A candidate runs chunks of 100 fights in order until its margin reaches the stage's target error or its fights reach
   `MostFights`. Its next stage continues at the next chunk and adds to the same moments. Every candidate has the seeds of
   `Settings.FirstSeed`.
3. Moments by measure: DPS from the fights' DPS, EHRPS from the tank's external healing, and HPS from each fight's healing. The
   chunk has `HeroSeriesTotals.FightHps` for HPS. A measure the sim has no value for is a `SimEngineException`.
4. Survivors: the shared page's rule, then the `MostSurvivors` best. `SurvivorLimitReached` is true when the limit removed a
   candidate the rule kept. The base stays and is outside the limit. Survivors are chosen at a stage's end alone, so the
   result does not depend on the order in which candidates finish.
5. After the last stage, `Results` has a full `SimResult` for the base and the `FullResults` best rows. Each comes from
   `SimulateAsync` with the profile's own iterations, so it is the result the Sim page gives for that build.
6. `LocalSimEngine`: candidates in parallel, one thread each, within `DegreeOfParallelism`. It keeps the moments between
   stages and releases each candidate's simulator.
7. `WorkerSimEngine`: a worker takes a batch of candidates, replies with their moments, and takes the next batch. The base
   profile and the settings go to each worker once.
8. The engine server has `POST rankings` with the same stream format as `sims`, and `RemoteSimEngine` reads it. Set the request
   size limit for 20,000 candidates.
9. A candidate whose build the engine refuses is an exception with the candidate's ID in its message.
10. Measure, and give the numbers in your report: fights a second for 2,000 candidates of 100 fights on the desktop engine at 8
    threads and in the browser app from an AOT publish (`benchmarks/README.md`), with the time to build a hero apart. Use
    Rime and Helena.
11. `CandidateLimits` in `src/FellowshipSim.UI/Services/` has one value for each host and `RankMeasure`, read with
    `For(RankMeasure)`: the candidates of 10 minutes in stage 1 at the measured speed, rounded down to two significant
    digits. Rime gives the DPS values, Helena the EHRPS values and Sylvie the HPS values. Stage 1 needs about 106 fights a
    candidate for Rime, 1,400 for Helena and 10,000 for Sylvie. Each host registers its own.

## Done when

- `RankRequest`, `RankResult` and the stream round-trip through JSON (`SimEngineContractTests`).
- One request gives equal rows at 1 and 8 threads, and from the local and remote engines. The worker path has a test of
  `RankRun` with batches, and a check in the browser.
- 200 candidates of Rime with known gear differences, simmed in full, have their best one or a tie of it at the top.
- `RankRun` unit tests cover the survivor rule, the survivor limit, a lower-first measure and a candidate equal to the base.
- Cancel ends the call with `OperationCanceledException` within one batch, in each engine.
- `SimulateAsync` gives the same results as before.
