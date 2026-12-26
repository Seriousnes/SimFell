# Architecture

## Projects

| Project | Contents |
| --- | --- |
| `FellowshipSim.Core` | the simulation, heroes, gear, dungeons, action lists (`APL/`) and `.simc` characters (`Import/`). No reference to logs or replays |
| `FellowshipSim.Core.Generators` | build-time source generator of `Catalog`'s class lists, and analyzers |
| `FellowshipSim.Codex.Generators` | generators of the committed game data classes ([Adding a hero](ADDING_A_HERO.md#where-game-values-come-from)) |
| `FellowshipSim.Logs` | the FellowshipLogs client, and the data folder's fights and reviews. No reference to the engine |
| `FellowshipSim.Engine` | `ISimEngine` and `LocalSimEngine`, `SimProfile`, the gear rankings (`Ranking/`), exact replay and free dice (`Replay/`), the job queue (`Jobs/`) and the `.simc` language (`Simc/`) |
| `FellowshipSim.EngineServer` | `LocalSimEngine` over HTTP, for FellowshipSim.Service alone (bearer `EngineKey`) |
| `FellowshipSim.UI` | every page, component, style and app service |
| `FellowshipSim.Service` | the web app (Interactive Server); `RemoteSimEngine` calls the engine server |
| `FellowshipSim.AppHost` | Aspire: runs the engine server and the web app |
| `FellowshipSim.Desktop` | the .NET MAUI app, engine in-process |
| `FellowshipSim.Web` | the browser app (WebAssembly), sims and replays on web workers |
| `FellowshipSim.Cli` | `simfell` |
| `FellowshipSim.Reports` | the HTML report page: C# and a Vue client in `client/` |
| `FellowshipSim.ReportsService`, `FellowshipSim.ReportContracts` | the saved reports' Lambda functions (Native AOT), and the types they share with the UI |
| `FellowshipSim.LanguageServer`, `FellowshipSim.VsCode` | the `.simc` language server and its VS Code extension |

## Simulation

- `Engine/SimulationKernel` is the event queue, `SimulationContext` the state of one run, `MonteCarloSimulator` the
  iterations.
- Every random outcome, each hit's damage and each logged periodic tick's time go through `IOutcomeSource`:
  `RandomOutcomeSource` (dice), `LogOutcomeSource` (exact replay) and `FreeDiceOutcomeSource` (free dice).
- `Catalog` has every hero, talent and piece of content from class lists written at build time. A new class with its ID
  constant and a public parameterless constructor needs no registration.
- Talents attach to the hero in `Bind`. Abilities never check for talents.
- An action list is parsed with Superpower. A traced program (`AplProgram.BindTraced`) keeps each decision for the APL
  Debugger, and its fight has the same casts as an untraced one.

## Engine boundary

- `ISimEngine` is every call a frontend makes. Every argument and result round-trips through JSON
  (`SimEngineContractTests`).
- A sim's job is its profile text alone. The Sim page writes every option into it, and the CLI adds lines at its end.
- Everything a replay needs to read a log is in `Replay/`, and none of it is in Core.
- Hosts that run fights in-process copy the engine server's runtime options (`CallCountingDelayMs=0`, server GC, no
  concurrent GC). Without them fights take about 2.5 times as long.

## Gear rankings

`Ranking/` in FellowshipSim.Engine has the three rankings of [Sim a profile](SIMULATING.md#gear-rankings). Each run
takes an `ISimEngine`, a profile and its settings, and has no UI type. The Sim page and the CLI call the same run:

| Run | Candidates |
| --- | --- |
| `DroptimizerRun` | `DropCandidates`: the drops of a `DungeonRun` (a league and a difficulty), from `RunDrops` and Core's `RunReward` |
| `BestInBagRun` | `BagCombinations.Distinct` of a `BagSelection`, or the picks of `StatScreen` for a bag above the candidate limit |
| `CustomizationRun` | `CustomizationCandidates` of each round |

A candidate is a `BuildChange` in Core, applied to a copy of the build. Every run starts from
`CharacterBuild.WearingWholeGear()`, because a relic, weapon or Legendary line with no gear piece is lost when a
candidate changes the gear.

`RankedBuild` has a run's `SavedRanking`, and `RankingView` its lines, groups, verdicts and texts. The Sim page's
result, the CLI's text and the HTML page (`RankingReportWriter`) read them there, so their numbers and wording are
equal.

### Stages

`ISimEngine.RankAsync` ranks the candidates of one `RankRequest`. `RankRun` has the stage logic for every engine, and
`RankSims` runs its batches of 50-fight chunks. `RankPlan` makes the stages of all three rankings.

**Paired fights.** Fight N has equal dice for every candidate, and a gain is the mean of the differences fight by fight.

- `PairedOutcomeSource` rolls separate dice for each proc, each ability's hits, each heal and the enemies' damage. With
  one stream of dice the first roll more or less would shift every later one.
- A proc comes when the sum of its rolls' chances passes an exponential draw. Its chance at each roll is unchanged, and a
  build that rolls more often has its procs at nearly the same times.
- `PairedDifference` has a gain's mean and margin over the fights both builds have. Its variance has one more fight, one
  deviation of the worn gear apart, so a change that shows in few fights has a margin above 0.
- A full report and every ordinary sim have `RandomOutcomeSource`'s dice. The means of both agree within their errors.

The correlation of fight N between the worn gear and a changed build, in 300-second fights:

| Change | Rime, DPS | Helena, EHRPS | Sylvie, HPS |
| --- | --- | --- | --- |
| Stats | 0.92 | 0.96 | 0.86 |
| Gem | 0.91 | 0.93 | 0.76 |
| Weapon | 0.95 | 0.91 | 0.72 |
| Legendary | 0.87 | 0.95 | 0.72 |
| Stats, with one stream of dice | 0.07 | 0.28 | 0.08 |

**Three stages.** A ranking has at most three stages, and each has one precision for its measure: the 95% margin of a
candidate's gain against the worn gear. `RankPrecisions` has the one table of them. The precisions are equal for every hero,
number of candidates and fight length:

| Stage | Name | DPS | EHRPS | HPS |
| --- | --- | --- | --- | --- |
| 1 | Low precision | 5% | 5% | 5% |
| 2 | Medium precision | 0.2% | 0.7% | 0.5% |
| 3 | High precision | 0.05% | 0.4% | 0.25% |

**Start.** The number of candidates sets the first stage. `RankPlan` compares the three plans, from Low, from Medium and from
High, and takes the one with the fewest expected fights: those of the candidates expected to stay, 0.3 times as
many again for the top-ups of a first stage above the least block, and 800 fights for the workers that wait at a stage's end.
Its inputs are the ranking, the measure, the number of candidates, and the deviation of a paired gain for the hero and the
fight's length (`MeasuredFights`). A combination of several pieces has 1.5 times the deviation of one drop, and a
customization 0.75 times. A stage keeps its number and name when an earlier one is skipped.

| Candidates of Droptimizer, 300-second fights | Rime | Helena | Sylvie |
| --- | --- | --- | --- |
| 1 to 3 | Low | Medium | Low |
| 4 and more | Low | Low | Low |

A handful starts at High where the deviation of an EHRPS gain is at most 3.4%. Each hero's measured one is higher.

- **Fights.** A candidate has one block of fights in a stage, sized for the precision from its own deviation in the last
  stage, or from the hero's in the first (`RankStage.Block`). When its margin is still above the precision, it has one top-up
  (`RankStage.WithTopUp`), with room for the error of the measured deviation. A block has at least 50 fights
  (`RankPrecisions.LeastFights`). A candidate has at most 300,000 fights.
- **Survivors.** A candidate leaves at a stage's end when it is clearly behind the leader. In Droptimizer it stays until
  Medium precision unless it is clearly behind the worn gear (`RankReach.Base`), since a dungeon's expected gain reads each
  possible gain. At most 500 candidates go on from Low and at most 40 from Medium, or 5 in a round of the customization
  optimizer. The base is in every stage.
- **Clearly behind.** The difference is above `RankRun.ClearErrors` standard errors: 4.3 for 60 candidates and 3 stages, and
  4.7 after 50 fights, because the deviation of few fights has an error of its own (Student's t). The bound is a 1% chance for
  a whole ranking that a candidate leaves by chance, over its candidates and stages.
- **End.** High precision runs for each candidate that reaches it, one alone included, so the first row has its margin. The
  stages end early when no candidate is left.
- **Equal rows.** A top-up depends on the candidate's own fights and as many of the worn gear, never on their order of
  arrival. A row is therefore equal in every engine and at any thread count.
- **Ties.** `RankComparison` has the one rule: a row ties another when their difference is within its margin. `RankRow` has the
  margin of the gain and the margin of the difference from the best row. Older saved rankings have the root of the sum of the
  squared margins.

### Hosts

| Engine | Batches run on | Hosts |
| --- | --- | --- |
| `LocalSimEngine` | threads | the desktop app, the local app, the CLI, the engine server |
| `RemoteSimEngine` | the engine server (`POST rankings`, a stream of `RankStreamLine`) | the web app |
| `WorkerSimEngine` | web workers | the browser app |

- `CandidateLimits` has each host's most candidates by measure: the candidates of 5 minutes at Low precision, of 50 fights
  each, at 8 threads or workers, for Rime (DPS), Helena (EHRPS) and Sylvie (HPS). The
  [benchmarks](../benchmarks/README.md#rankings) measure them.
- `ExpectedFights` has the plan's fights, the modifier values and the full results, and `CandidateLimits.Minutes` their time
  on a card. `MeasuredFights` has each hero's standard deviation by fight length, the share of it in a paired gain, and its
  fights a second, against one enemy.
- `RankingProgress` has a run's step, the stages of the ranking, the current one with its share done, and its finished and
  total candidates. The values, the sample and the full results are steps of their own. `RankRow.Precision` is the stage a
  row ended in, and `RankStageReport.Precision` a stage's name. Older saved rankings have the stage's number alone.
- A ranking's fights record their measure alone (`MeasureRecorder`). The 10 best rows and the worn gear have full reports.

### Modifiers

- `GearCapacity` in Core (`Customization/`) has the modifier slots of the worn gear, by slot kind, rarity and item
  level, and the weapon and necklace attunement trees. An empty gear slot counts as a Regal piece at item level 315. A
  build with no gear lines has 6 armor pieces, as with one Legendary worn. `GearFit` checks a set of modifiers against
  it, and `BuildModifiers` has a build's modifiers and `ToFit`. The hero panel's limits read the same types.
- `ModifierValues` measures the build less one of each modifier worn, and the build plus one of each other modifier, in
  one stage at Medium precision, a step before the ranking's stages. The errors are near the difference between two
  modifiers. It runs when a candidate changes the capacity, and in each round of `CustomizationRun`.
- `ModifierValueLibrary` keeps the values of the latest 40 measures in `modifier-values.json` of the visitor's data
  folder. The key is a hash of the build, the action list, the fight's settings, the measure and the engine's version
  (`ModifierValueKey`), so a change of any of them is measured again. The CLI measures each time.
- A change of capacity adds at most the slots it gains, so a row has no gain from slots the player left empty.

### Droptimizer's rewards

`RunRewards.g.cs` has the game's reward tables: item levels, rarity weights, gear rolls and the difficulties of each
dungeon. `ExpectedGains` works out a dungeon's two numbers over the Low and the High rolls:

- The expected gain is the mean of the items' gains, by the rolls' number and the rarities' weight. A ring or a relic
  counts once, with its better slot. A gain within its margin is 0, since the positive half of the noise would otherwise
  be a gain.
- The chance of a gain in a run is `1 - (1 - low)^lowRolls * (1 - high)^highRolls`.

### Best in bag

- `CombinationKey` merges combinations with equal stats, capacity, weapon, relics, Legendary and, where a sim reads it,
  armor. `BagCombinations` goes kind by kind and merges the partial totals, so its memory follows the distinct totals. A
  candidate is 16 bytes: 4 bits for the option of each slot, and the number of its combinations.
- `StatScreen` sims as many candidates as the limit, its sample included. A quarter of them at most is a sample of 100
  fights each, with the lowest and highest of each stat and every combination of weapon, relics and Legendary. Each
  combination of weapon, relics and Legendary has at most 50 of its candidates in it.
- `StatFit` is a quadratic in the stat totals, with a constant and a linear part for each combination of weapon, relics
  and Legendary. Its ridge is the one with the lowest held-out error. Its error is that held-out deviation less the
  sims' noise, and at least the noise in the fit.
- The picks are the candidates within 4 errors of the best fit, best first, up to the rest of the fights. Up to half as
  many picks as the sample has are simmed as checks. When they differ from the fit by more than its error, a second fit
  has them too.
- `ScreenedBag` enumerates, samples and picks, one call each. In the browser app each call runs on a web worker of its
  own, which ends with the call and frees its memory.
- `StatScreenTests` compares the picks with the full rankings in `Fixtures/check-bags`: they have the best candidate or
  a tie of it at a limit of a tenth of each bag. `CheckBagWriter` writes a fixture:
  `SIMFELL_WRITE_CHECK_BAG=rime-dungeon dotnet test tests/FellowshipSim.Tests -c Release --filter CheckBagWriter`.

### Customization optimizer

- A round ranks the 60 modifier swaps with the highest estimates, the best swap of each kind they lack, the moves of 1
  to 4 gem power bonuses that reach a color's next threshold, and every gem and protective enchant change. A swap's
  estimate is the added modifier's value less the removed one's.
- At most 5 candidates go on from Medium precision, because many changes tie near the end.
- Every round has equal seeds. The whole gain is from a sim with other seeds, without the chance that picked the changes.
- `TreeRerolls` marks a change as a weapon tree reroll when no choice of the tree's modifiers, kept through the change,
  leaves the others within the gear's slots of both builds.

## UI

- Pages run in Interactive Server, BlazorWebView and WebAssembly, so no component uses `HttpContext` or static server
  rendering.
- Every link inside the app goes through `IAppViews`, since the desktop app has no router.
- Every job has an owner. Components reach the queue only through `VisitorJobs`. A job's work outlives its circuit, so it
  captures singletons and values only.
- A web visitor is one browser (a cookie) with its files under `visitors/<id>/` in the `IBlobStore`. The desktop and
  browser apps have one visitor, `Visitor.DataFolderOwner`, with its files directly in the data folder.
- Page state is scoped to the circuit or window, so a page keeps its input while another shows.
- Tooltips are the app's own: `data-tooltip` for text, `Shared/Tooltip` for markup, and `Build/CodexTooltips` for the
  codex's card of a game entity. No element has a `title` (`TooltipTests`).
- A component's styles are in `X.razor.css`; `wwwroot/css/app.css` has colours, fonts and element defaults, and
  `wwwroot/css/design-system.css` the classes several components share.
- FellowshipLogs access is the host's API client (environment, `simfell` user secrets or `settings.json`), or a user's
  own sign-in (OAuth with PKCE, `LogsSignIn`), which goes first and spends that user's points.

## Browser app

- `WorkerSimEngine` spreads a sim's chunks over web workers, each a .NET runtime of its own, and the result is the same as
  `LocalSimEngine`'s.
- A replay downloads and reads its fight on a worker, so the page never holds one. A runtime's memory never shrinks, so
  that worker stops when its calls are done.
- The data folder is in memory with a copy in IndexedDB (`BrowserDataFolder`).
- The site has the runtime's files as one hashed bundle (`tools/bundle-browser-app.cs`), which `wwwroot/bundle.js`
  downloads and checks. `wwwroot/splash.js` starts Blazor and explains a failed start.
- A signed-in user's sims are also saved to the reports service (`SavedReports`, `deploy/aws`) and open for anyone at
  `/report/{id}`.

## Reports

- After a change to `SimReportData`'s records, run `SimReportTypesTests` with `SIMFELL_WRITE_REPORT_TYPES=1`: it writes
  `client/src/simReport.ts`. `npm test` in `client/` runs the client's tests.
- `tools/write-reports.sh <patch>` writes a patch's reports, and `tools/reports-index.cs` the GitHub Pages site. The
  Reports and Release workflows run in `SimFellDev/SimFell` alone.

## Folders

| Folder | Contents |
| --- | --- |
| `data/` | local, not committed: `fights/`, `scripts/` (replay scripts), `reviews/`, `results/` (finished sims), `modifier-values.json` (measured modifier values), `apls/`, `dungeons/`, `profiles/`, `accuracy/`; for the web app `visitors/` and `keys/` (cookie keys) |
| `profiles/<patch>/` | committed: a profile of every hero for a patch, the character's lines alone |
| `reports/` | git-ignored: the reports of `profiles/` |
