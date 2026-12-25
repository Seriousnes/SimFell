# 08. Customization optimizer

Branch `gear-08-customizations`. Needs 03 and 13. Read the [shared page](README.md) first.

## Goal

For the gear worn, find better gems, stat enchants, gem power bonuses, glyphs, sigils, aspects and protective enchants.

## Starting points

- `BuildModifiers`, `GearFit`, `GearCapacity` (package 01), `BuildChange` (00), `ModifierValues`, `SavedRanking` and
  `RankingResult.razor` (03).
- `GemItem` and `Gem` (`src/FellowshipSim.Core/Customization/Gems/`): the sockets, tiers and power thresholds.
- `ProtectiveEnchant.MaxPerBuild`, and the nodes of the weapon and necklace trees in the game data report, "Attunement trees".
- `src/FellowshipSim.UI/Build/BuildFinders.cs`: the Finder's single changes, for a build with free slots.

## Work

1. `CustomizationRun` in `src/FellowshipSim.Engine/Ranking/`. Its options are the kinds to change, the gem tier of each socket, the most
   rounds (20) and the most candidates in a round.
2. A round's single changes, each within `GearFit`:
   - one modifier for another, of the same kind or another
   - one more modifier, where one fits
   - one socketed gem to another color at its own tier
   - one protective enchant for another
3. A full build has several hundred modifier swaps. Each round measures `ModifierValues`, estimates a swap as the added one's
   value less the removed one's, and ranks the 60 highest estimates and every gem and protective enchant change with the
   stages.
4. A gem power change can cross a threshold only in pairs. Add candidates that move 2 to 4 gem power bonuses to one color at once,
   when that reaches the color's next threshold.
5. The round applies its best change when its gain is above the pair's combined margin. The run ends when no change is, or at
   the most rounds.
6. After the last round, sim the first and last build at 0.05% and report the whole gain from that sim.
7. Costs, as public constants from the game data report: a chosen modifier is 1,000 gold and 1 Eternal currency of its type
   (Souldust for stat enchants and glyphs, Godstone for sigils and aspects, Aether for gem power). A gem's chosen color is 100 gold
   and 1 Eternal Aether.
8. A change is a **tree reroll** when the gear's own slots cannot hold the new totals without the weapon tree's, and for every
   protective enchant. Its row says that the reroll is random and has no cost total.
9. `SimExtra.Customizations`, with a `CustomizationCard`: a check box for each kind, the gem tiers and the round limit.
10. `RankingResult` for this kind: the changes in order, each with its gain and cost, the totals, the build before and after, and
    **Load** for the result.

## Done when

- A build with every slot filled has candidates of every kind picked.
- Every build of every round fits its capacity, and no modifier is above its most ranks.
- A Rime build whose stat enchants are all replaced by its worst one gets back to within the margins of the original.
- From two different allocations of one build, the report has the difference of the two results, with both builds. For Rime they tie
  with stat enchants alone, and are 0.63% ± 0.07% apart with every kind: a result is the best build that single changes with a gain
  reach from its start.
- Kinds left unchecked stay as they were.
- The time of a full run for Rime and Helena is in the report.
