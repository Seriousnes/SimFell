# 05. Combinations of the bag

Branch `gear-05-combinations`. Needs 01 and 04. Read the [shared page](README.md) first.

## Goal

From a bag to a count of its combinations, and to the distinct candidates to sim.

## Starting points

- `CharacterBuild.Gear` and `Bag`, `GearItem.StatsAt`, `GearItem.Armor`, `GearSlots`, `GearCapacity`.
- `HeroImporter.Import` (`src/FellowshipSim.Core/Import/HeroImporter.cs`): everything the engine reads from gear is the stat
  totals, the armor, the weapon ability, the two relics and the Legendary IDs.
- `G:\source\SimFell.droptimizer\data\gear-optimizer\unique-combinations.js`: the measure behind the shared page's numbers.

## Work

In `src/FellowshipSim.Engine/Ranking/`:

1. `BagSelection(IReadOnlyDictionary<GearSlot, IReadOnlyList<GearPiece>> Options, int MaxLegendaries)`, with
   `BagSelection.For(CharacterBuild build, IReadOnlySet<int> leftOut, IReadOnlySet<GearSlot> locked, int maxLegendaries)`:
   - A slot's options are the item worn and the bag's items of its kind. An item in both is one option, with the higher
     tempers.
   - A locked slot has the item worn alone. A slot with no option stays as it is.
2. `long BagCombinations.Count(BagSelection)`, with no enumeration: the product over the kinds, an unordered pair of different
   items for rings and for relics, and only combinations within `MaxLegendaries`. The count stops at `long.MaxValue`.
   With both ring slots unlocked, one pair is one combination whatever its order. With one locked, the pairs have its item.
3. `BagCombinations.Distinct(BagSelection, bool armorCounts, CancellationToken)` returns the distinct candidates:
   - It goes kind by kind and merges equal partial totals, so its memory follows the distinct totals.
   - The key is a `readonly record struct` of the six stat totals, the weapon ability, the two relic IDs in order, the
     Legendary IDs, and the armor when `armorCounts`. A tank and a healer count armor, and so does a DPS hero whose sim has
     incoming damage.
   - A candidate keeps one combination as option indices in one `ulong`, 4 bits a slot, and the number of combinations it
     stands for. A slot has at most 16 options, and more are an error with the slot's name.
   - The combination it keeps has the fewest pieces different from the gear worn.
4. `BagCandidate.ToChange(BagSelection, CharacterBuild, values)` gives the `BuildChange`, with `BuildModifiers.ToFit` when the
   capacity changes.
5. `BagCombinations.CombinationLimit = 10_000_000`. `Distinct` refuses a selection above it.

## Done when

- `Count` equals a direct enumeration in the test for 50 random bags of up to 3 items a slot, with locks and Legendaries.
- The sum of the combinations the candidates stand for equals `Count`.
- Every combination of a small bag has a candidate with the same stats, armor, weapon, relics and Legendary.
- Two combinations with one key give equal sim results for one seed.
- A bag of about 10,000,000 combinations enumerates at 8 threads or fewer, and in the browser app. The report has the time and
  the peak memory of each.
