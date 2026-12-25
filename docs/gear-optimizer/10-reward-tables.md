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
- `ExtraGearRolls` is 1, 2, 3 and 4 from Eternal 21, 30, 40 and 50, and 1, 2 and 3 for Pinnacle.
- An Eternal run drops its dungeon's items. Pinnacle and Casual drop from every dungeon.
- A type starts to drop at an item level: Neck, Wrist and Ring 45, Relic 105, Weapon 150.
- The curves are in `loot-and-cost-curves.json`.

These come from another session's report. The item selection is on the game's server, and the use of these tables in place of the
older ones is an inference from the game's configuration.

## Work

1. The codex export needs the three tables in `settings.json`. That is a change in `Fellowship_Data_Extractor` with its own pull
   request, and a deployment of the codex. Prepare it in a worktree of that repository, and report it to the orchestrator. The user
   deploys it.
2. A generator writes `Generated/Codex/GameSettings/RunRewards.g.cs` from the export: rarity weights, item levels, extra rolls and
   the start levels of the types. It has no hand-written copy of a value.
3. `RunReward.For(League, int difficulty)` in Core gives the item levels, rarity weights and extra rolls, linear between keys.
4. The Droptimizer card has a league and a difficulty in place of the fixed drop, with Eternal 7 as the default. Pinnacle and
   Casual need no dungeon choice.
5. A candidate is an item at a rarity the run can drop. Between the low and high item level it has the high one, and the page says so.
6. Casual's rarity is the player's choice, with Epic as the default, and the page says that the game data has no rarity for it.
7. **Expected gain** of one drop: over the rarities by weight, the mean of the items' gains, with 0 for an item that is no gain.
   Items of one rarity have equal weight. A ring or relic counts once, with its better slot.
8. **Chance of a gain** in one drop, by the same weights. A gain within the margins counts as none.
9. The dungeon rows have both numbers and sort by expected gain. A note has the assumption of equal item weights, and that a run's
   base number of drops is not in the game data. The extra rolls at the difficulty are beside it.

## Done when

- Tests have the item levels, weights and extra rolls as numbers at Eternal 1, 5, 7, 21 and 50 and at each Pinnacle
  difficulty.
- At Eternal 7 and above, a dungeon's rows equal package 03's.
- A test with three items of known gain has the expected gain and the chance worked out by hand.
- `tools/check-codex-generated.sh` passes against the deployed export. The branch merges after that deployment.
