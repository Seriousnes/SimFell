# 06. Best in bag

Branch `gear-06-best-in-bag`. Needs 03 and 05. Read the [shared page](README.md) first.

## Goal

A player picks items from the bag, and the sim finds the best gear to wear.

## Starting points

- `BagSelection` and `BagCombinations` (package 05), `RankAsync` (02).
- `ModifierValues`, `SavedRanking`, `RankingResult.razor` and `DroptimizerCard` (03).
- The Bag card (04).

## Work

1. `BestInBagRun` in `src/FellowshipSim.Engine/Ranking/`: takes the profile, settings, selection and candidate limit. It measures
   the modifier values when a candidate changes the capacity, enumerates, ranks, and returns the rows with their gear, the
   combination count, the distinct count and the simmed count. Package 07 adds the stat screen between enumerating and ranking,
   so keep that step separate. Package 11 calls the run from the command line.
   A profile's relic or weapon line with no `tempers` has no gear piece, and `WearGear` then clears that relic or weapon. Before the
   selection, the run gives the build a whole gear list with the pieces `BuildEditor.Implied` has, and the base wears it too. Move
   that logic to Core.
2. `SimExtra.BestInBag`, with a `BestInBagCard` on the Modes tab:
   - The options by slot, each with a check box, and a lock for each slot. Every item is checked at first.
   - The combination count, updated at each change. The distinct count needs the enumeration, so it is part of the job.
   - The time estimate, from the candidate limit's measured speed.
   - An empty bag has a text with a button to the Bag card.
3. The run button is off above the combination limit, and the card names the slots with the most options.
4. A job with more distinct candidates than the candidate limit ends with an error with both numbers and the slots to reduce.
5. `RankingResult` for this kind:
   - The best gear beside the gear worn, slot by slot, with the changed slots marked and the difference in stats.
   - The ties of the best row as one group, the one with the fewest changed pieces first.
   - The ranked rows with their changed pieces, gain and margin, and the counts of combinations, distinct and simmed.
6. **Load** puts a row's gear and modifiers in the Sim page.

## Done when

- On a bag of 200 combinations, the best row is the best of a full sim of every combination, or a tie of it.
- The gear worn is the base and no other row.
- A bag with nothing better says that the gear worn is the best, with its ties.
- The items unchecked and the slots locked stay so when the player goes to another tab and back.
- A build whose relics and weapon have no `tempers` keeps them in each candidate that does not change them.
- A run works in the web app, the desktop app and the browser app.
