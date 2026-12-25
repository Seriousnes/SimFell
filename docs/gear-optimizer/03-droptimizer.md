# 03. Droptimizer

Branch `gear-03-droptimizer`. Needs 01 and 02. Read the [shared page](README.md) first.

## Goal

A player picks dungeons and sees how much each item they drop would gain, at item level 315 and Legendary 360. This package
also builds the ranking's result page and saved form, and packages 06 and 08 use them.

## Starting points

- `GearItem.Dungeons` (`src/FellowshipSim.Core/Import/GearItem.cs`) has each item's dungeons.
- `src/FellowshipSim.UI/Pages/`: `Sim.razor` (`StartAsync`, `Enqueue`, `Summary`), `SimPageState.cs` (`SimExtra`),
  `ModesTab.razor`, `FinderCard.razor`, `CompareCard.razor`.
- `src/FellowshipSim.UI/Jobs/`: `SavedSimView.razor`, `RunsResult.razor`, `ResultsSidebar.razor`.
- `src/FellowshipSim.UI/Services/`: `SavedSim.cs`, `SavedSimSummary.cs`, `SimResultLibrary.cs`, `SavedReports.cs`.

## Work

### Engine (`src/FellowshipSim.Engine/Ranking/`)

1. `ModifierValues.MeasureAsync(ISimEngine, SimcProfile, SimSettings, RankMeasure, ...)` returns
   `IReadOnlyDictionary<Modifier, double>`. Its candidates are the base less one of each modifier worn, and the base plus one of
   each modifier below its most ranks. It ranks them with one stage at 0.2% and at most 20,000 fights a candidate. A worn modifier's value is the loss without it, and
   another's is the gain with it. For EHRPS a fall is a gain.
2. `DropCandidates.For(CharacterBuild, IReadOnlyList<string> dungeons, int? dropTempers, int maxLegendaries, values)` returns
   `DropCandidate(int Id, GearItem Item, GearSlot Slot, GearItem? Replaced, BuildChange Change)` rows:
   - Each item of the dungeons in each slot of its kind. An item of several dungeons is one item.
   - An item already worn is a candidate in its own slot when its tempers are lower than the drop's.
   - With the Legendary limit reached, a Legendary for another slot also changes the worn Legendary's slot to the best Regal
     item of that slot from the same dungeons. With no such item it is no candidate, and the result says so.
   - `BuildModifiers.ToFit` gives the modifiers removed or added when the capacity changes.
3. `DroptimizerRun` measures the modifier values when a candidate changes the capacity, ranks the candidates, and returns the
   rows with the candidates. Package 11 calls it from the command line.

### Settings

4. The setting line `drop_tempers=max|<count>`, default `max`, as `SimSettings.DropTempers` (`int?`, `null` for `max`). A count
   above an item's maximum is that item's maximum. It is written when it differs from `max`, and the completions know it.

### Page

5. `SimExtra.Droptimizer`, with a `DroptimizerCard` on the Modes tab in the pattern of `FinderCard`: a switch, a check box for
   each dungeon with **All** and **None**, a tempers field, and the number of candidates. One mode is on at a time.
   Above `CandidateLimits.For(measure)` the card also shows the expected time of stage 1: 10 minutes times the candidates
   divided by the limit. The sim can still start.
6. A job of kind `Sim` runs `DroptimizerRun` and saves a `SavedSim` with the new optional member `Ranking`.
7. `SavedRanking` has the kind (`Droptimizer`, `BestInBag`, `Customizations`), the measure, the `RankResult`, a `SavedRankingRow`
   for each candidate (ID, label, detail, `BuildChange`, source dungeons, modifiers removed and added) and the settings used.
   A saved result holds at most 500 rows, best first, and says how many it left out. A saved report stays below
   `SavedReportLimits.MaxReportBytes`.
8. `RankingResult.razor` in `Jobs/`: tiles for the base, the best row, the gains and the ties; then the table with item icon,
   codex tooltip, slot, item replaced, gain with margin and verdict. For Droptimizer it groups by dungeon, best gain first, and
   can group by slot. It shows the tempers the drops had.
9. A row's **Load** puts the row's build in the Sim page. **View report** opens the full result of a row that has one.
10. `SavedSimView` shows `RankingResult` when `Ranking` is present. The results list and the summary show a ranking's title.

## Done when

- A ring or relic already worn is no candidate for the other slot.
- An item of two picked dungeons is simmed once and appears under each.
- With `max_legendaries=1`, no candidate wears two Legendaries.
- A Legendary in place of a Regal piece has a row with the removed modifiers, and its build fits its capacity.
- `drop_tempers=4` gives 4 tempers to a Regal drop and 0 to a Legendary.
- A `SavedSim` from before this package opens as it did, and one with a ranking round-trips.
- A tank's result ranks EHRPS lower first, and the page's gain has the right sign.
- Droptimizer for every dungeon runs in the web app and in the browser app, and its time is in the report.
