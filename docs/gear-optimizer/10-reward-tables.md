# 10. Reward tables and expected gain

Branch `gear-10-rewards`. Needs 03 and 09. Read the [shared page](README.md) first.

## Goal

Droptimizer answers "which dungeon, at my difficulty, is worth running": drops have the run's item levels and rarities, and each
dungeon has an expected gain.

## Game data

- Eternal is `CT_EternalRunRewards`, linear between its keys. From difficulty 7: item level 315, Regal weight 97, Legendary weight 3
  at item level 360. Below 7, item level has a low and a high value, and the rarities are Uncommon to Regal.
- Pinnacle is `CT_PinnacleRunRewards`: item level 315 and Legendary 360, Legendary weight 5, 7.5 and 10 at difficulty 14, 19 and 27.
- Casual is `CT_CasualRunRewards`. It raises the item level of the slot with the lowest one: 15 to 30, 30 to 45, and 45, up to 300, 300
  and 315. It has no rarity rows.
- A run has Low and High gear rolls. An Eternal or Pinnacle run in a dungeon of `levelType` `Dungeon` has 2 of each, and in an
  `Adventure` 1 of each. A Casual run has 1 of each. `ExtraGearRolls` adds Low rolls: 1, 2, 3 and 4 from Eternal 21, 30, 40 and
  50, and 1, 2 and 3 for Pinnacle. Eternal 50 has 8 rolls in a `Dungeon` and 6 in an `Adventure`.
- The game offers each dungeon at its own Eternal difficulties (`leagueDifficulties`). The card picks the dungeons offered at the chosen
  difficulty, and the result has the offered dungeons first.
- An Eternal run drops its dungeon's items. Pinnacle and Casual drop from every dungeon.
- A type starts to drop at an item level: Neck, Wrist and Ring 45, Relic 105, Weapon 150.
- The base rolls come from the client binary (`UCRContractSuccessDroptableGenerator::CreateHeroItemGroups`). The export has them
  beside the curves.

These come from another session's report. The item selection is on the game's server, and the use of these tables in place of the
older ones is an inference from the game's configuration. A Low roll's use of the low item level, and a High roll's of the high
one, is an inference from the names the generator passes.

## Work

1. The export has the tables from https://github.com/Seriousnes/Fellowship_Data_Extractor/pull/89: `settings.runRewards`,
   `settings.items.itemTypeStartsDropAtItemLevel` and `item.uniqueEquipped`. Its `docs/run-rewards.md` has the shape. The user merges
   it and deploys the codex. Update `Fellowship.SDK` to the package version of that merge.
   - Casual is one entry with three leagues, at difficulties 1, 2 and 3. `settings.leagues` lists difficulty 1 for all three.
   - A `runRewards` entry has its base rolls: `gearRolls` with `low` and `high`, and `gearRollsByLevelType` (`Dungeon` 2 and 2).
   - An absent curve is an absent field.
   - The deployed export has each constant on the entity that binds it, since extractor commit d76e430b4. `Rend`'s duration and
     period are on effect 3231 and absent from ability 2286. About 20 abilities each have duration, period, radius, range, cast time
     or coefficients elsewhere. Change the generators to read each from its new entity, in a commit of its own before this
     package's. Every generated value stays equal, and the replay tests pass.
   - The export has a weapon `armorType` for Helena alone, so the SDK gives her weapons 303, 256 and 245 armor at item levels 315, 255
     and 240, and the others none. The generated armor then replaces package 09's hero member for weapon armor, and its test stays.
     The game's exe has the rule (build 27468066, routine at 5645830 from the image base): plate for a Weapon of Helena, cloth for
     every Back, none for a Neck, Ring, Relic or any other Weapon, and the hero's own type for the rest. The commit message has it.
   - The export's reward tables give the lowest item level of a Legendary, in place of package 09's constant 150.
2. A generator writes `Generated/Codex/GameSettings/RunRewards.g.cs` from the export: rarity weights, item levels, extra rolls, base rolls and
   the start levels of the types. It has no hand-written copy of a value the export has.
3. `RunReward.For(League, int difficulty)` in Core gives the item levels, rarity weights and rolls of a dungeon's
   `levelType`, linear between keys.
4. The Droptimizer card has a league and a difficulty in place of the fixed drop, with Eternal 7 as the default. Pinnacle and
   Casual need no dungeon choice.
5. A candidate is an item at a rarity the run can drop. Where the low and high item levels differ, it is a
   candidate at each.
6. Casual's rarity is the player's choice, with Epic as the default, and the page says that the game data has no rarity for it.
7. **Expected gain** of one drop: over the Low and High rolls by their number and the rarities by weight, the mean of the items' gains, with 0 for an item that is no gain.
   Items of one rarity have equal weight. A ring or relic counts once, with its better slot.
8. **Chance of a gain** in one run, `1 - (1 - p)^n` for a drop's chance `p` and the run's `n` rolls, worked out for the Low and High
   rolls apart. A gain within the margins counts as none.
9. The dungeon rows have both numbers and sort by expected gain. The number of rolls is beside them. A note
   has the assumptions: equal item weights, independent rolls, and no repeat protection.

## Done when

- Tests have the item levels, weights and rolls as numbers at Eternal 1, 5, 7, 21 and 50 and at each Pinnacle
  difficulty.
- At Eternal 7 and above, a dungeon's rows equal package 03's.
- A test with three items of known gain has the expected gain and the chance worked out by hand.
- `tools/check-codex-generated.sh` passes against the deployed export. The branch merges after that deployment.
