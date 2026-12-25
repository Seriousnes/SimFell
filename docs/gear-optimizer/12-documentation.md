# 12. User documentation

Branch `gear-12-docs`. Needs 11. Read the [shared page](README.md) first, and use the `google-style-docs` skill.

## Goal

A player can use the three rankings, and a contributor can find their code.

## Work

1. `docs/SIMULATING.md`:
   - The `bag` line and its options, `ilvl` and `rarity` on gear lines, and the settings `max_legendaries` and `drop_tempers`.
   - A section for each ranking: what it changes, its options, its result and its limits.
   - How to read a gain, a margin and a tie, the stages, and the stat screen with its error.
   - The assumption behind a dungeon's expected gain.
   - An action list is tuned to a build. A ranking shows the best gear for the list it ran, and a large change of stats or
     Legendary can need another list.
   - The command line options.
2. `docs/ARCHITECTURE.md`: `RankAsync`, the `Ranking/` folder, how each host runs it, and `GearCapacity` in Core.
3. `docs/ADDING_A_HERO.md`: any new step a hero, glyph, aspect, sigil or weapon needs for the rankings.
4. `README.md` of the repository: the three rankings in its list of features.
5. Remove `docs/gear-optimizer/`. Its rules are then in the pages above, and its plan is done.

## Done when

- Every option and line in the text is in the code, with the same name and default.
- Each command in the text was run, and its output matches.
- The pages have no reference to `docs/gear-optimizer/`.
