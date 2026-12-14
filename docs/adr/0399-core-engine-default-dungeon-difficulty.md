# 0399. A dungeon's default difficulty is Eternal 40

Status: Accepted

## Context

- A dungeon fight's creature health and damage are times the game's scale for its Eternal level
  (`DifficultyScaling.Levels`, from the Codex export's `settings.json`). Eternal 14 has the scales 59.22 for health and
  55.31 for damage, and Eternal 40 has 263.73 and 191.16.
- The committed profiles of `profiles/winter-reset/` have the armor and health of logged players at levels 44 to 50.
  Every one of those logs is from before patch 5.2.0, and its level is a difficulty of the table before 5.2.0
  (`DifficultyScaling.g.cs` before commit 68ef536f): difficulty N + 20 was Eternal N.
- The damage scales of logged levels 44 to 50 in that table are those of Eternal 34 to 42 of 5.2.0 (ADR 0405). Level 47
  then had 175.45, and Eternal 38 of 5.2.0 has 173.77.
- The user chose Eternal 40.

## Decision

- `DungeonProfile.DefaultDifficulty` is 40. A dungeon text with no `difficulty=` line has it, the built-in dungeons
  included (`DefaultDungeons`, whose texts have no such line), so the CLI's `--dungeon Default`, the Sim page's
  dungeon and `tools/write-reports.sh`'s reports are at Eternal 40.

## Consequences

- A tank's or a healer's sim on a built-in dungeon takes about 3.5 times the damage of Eternal 14 (191.16 / 55.31), and
  every hero's enemies have about 4.5 times the health (263.73 / 59.22).

## Code

- `src/FellowshipSim.Core/Dungeons/DungeonProfile.cs`: `DungeonProfile.DefaultDifficulty`
