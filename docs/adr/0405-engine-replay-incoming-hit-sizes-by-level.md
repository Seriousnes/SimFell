# 0405. The default damage pattern is patch 5.2.0's measure, a hit's base amount has no level, and a logged level before 5.2.0 is another table's

Status: Accepted. Supersedes the measure of [0008](0008-core-engine-damage-pattern-defaults.md). Amended by
[0409](0409-core-engine-tank-busters.md): a boss tank buster line for each school.

## Context

- `DamagePatternRun.Hit` deals a damage pattern hit of `IncomingHitKind.Amount` × `DifficultyLevel.Damage` ×
  `DamagePattern.Scale` × the enemy's `DamageScale` × `PartyComposition.EnemyPrimaryStat` × the spread roll.
  `DungeonProfile.Level` is `DifficultyScaling.At(Difficulty)`, the row of that Eternal level. In the table of patch
  5.2.0 each row's Eternal level and difficulty are the same number.
- Before patch 5.2.0 the game had another table (`DifficultyScaling.g.cs` before commit 68ef536f): difficulty 1 was
  "Base" and difficulty N + 20 was Eternal N. A log's `difficultyLevel` is the difficulty. Its damage scales:

  | Logged level | Damage scale before 5.2.0 | Damage scale of 5.2.0 | Level of 5.2.0 with the nearest damage scale |
  | --- | --- | --- | --- |
  | 44 | 144.43 | 231.35 | 34 (143.59) |
  | 47 | 175.45 | 266.94 | 38 (173.77) |
  | 50 | 213.13 | 308 | 42 (210.3) |

  Eternal 47 of 5.2.0 has 1.52 times the damage scale of a logged level 47 before 5.2.0. Every tank fight of
  data/fights at levels 44 to 50 (62 files) is from before 5.2.0.
- The logged tanks at levels 19 to 38 of patch 5.2.0 have the max health of the tanks at levels 44 to 50 before it:
  41,769 to 56,471. A logged tank has about 94 health a point of Stamina, and each hero's tanks are in two groups by
  Stamina: about 480 (Meiko 45,307 to 45,665, Helena 43,434 to 44,450, Xavian 41,447 to 43,519) and about 600 (Meiko
  56,471 to 57,364, Helena 53,590 to 59,741, Xavian 51,106 to 53,295). The profiles in `profiles/winter-reset` are in
  the 480 group: Meiko's in-fight max health is 45,307, a logged value.
- `PatternReader`'s mean landed hit without crits over the damage scale, of the lines on the tank. "Before 5.2.0" is
  65 files at levels 41 to 50, read with the earlier table. The 5.2.0 files are the 18 of data/fights and 18 party
  downloads of Helena, Meiko and Xavian fights (`tools/fetch-fights.cs --party`, 2026-12-14), at levels 1 to 38:

  | Line | 0.5.1.0 (ADR 0008) | Before 5.2.0, 41 to 50 | 5.2.0, 1 to 9 | 5.2.0, 10 to 19 | 5.2.0, 20 to 38 |
  | --- | --- | --- | --- | --- | --- |
  | boss `auto_attack` | 285.3 | 313.6 | 378.2 | 296.6 | 331.0 |
  | boss `tank_buster` | 1218.8 | 1607.1 (10 hits) | 1376.5 | 1326.3 | 1392.6 |
  | boss `physical_hit` | 323.8 | 369.8 | 199.8 | 260.1 | 278.1 |
  | boss `spell` | 315.7 | 430.1 | 439.0 | 250.5 | 318.7 |
  | boss `aoe` | 121.6 | 134.1 | 198.2 | 113.2 | 130.2 |
  | trash `auto_attack` | 173.2 | 171.6 | 155.7 | 166.2 | 170.8 |
  | trash `physical_hit` | 253.6 | 249.7 | 221.8 | 229.4 | 250.7 |
  | trash `spell` | 124.3 | 182.4 | 351.2 | 302.6 | 295.1 |
  | trash `aoe` | 115.1 | 120.1 | 212.7 | 160.5 | 124.8 |

  The median trash auto attack on the tank is 134.4, 139.1 and 140.3 in the three 5.2.0 bands, and 157.2 before 5.2.0.
  A line's base amount has no trend with level in either table. The 5.2.0 trash `spell` on the tank is 2.4 times the
  0.5.1.0 line, and its tank busters come every 88.6 boss seconds against 130.1 (79.1 in the measure without the enemy damage debuffs).
- A logged `unmitigatedAmount` has the enemy damage debuffs on its source in it. In Z1KpFzgALDNTjrGx fights 7 and 15,
  the median unmitigated amount of an enemy ability's landed hits on Meiko with Enfeebled (effect 2487, 0.9) on its
  source over that without is 0.906 over 8 abilities, and 1,661 of Enfeebled's 1,762 applications in KXvaNWGpZqRVwQ6g
  fight 13 are refreshes. A sim applies its hero's own debuffs to the pattern's hits (`EnemyTarget.DamageScale`), so a
  base amount with a debuff in it counts the debuff twice. `PatternFidelityTests` (`PATTERN_FIDELITY=1`, the 11 Meiko
  slices of 5.2.0) has the tank hero's level 1, sim over log, at a median of 0.883 with the debuffs in the base amounts
  and 0.965 without.
- The 5.2.0 measure over the 36 files (`tools/measure-damage-pattern.cs`), each hit's base amount without the enemy
  damage debuffs, has 19 lines: 11,079 boss seconds, 19,512 trash seconds, and 487.64 base damage a second, equal to the
  logs'.
- Each logged party's `EnemyPrimaryStat` multiplies its enemies' hits (ADR 0398). PCyzqnLDHxkdfwFB fights 14 and 15 are
  of 2 tanks, 1 healer and 1 DPS hero: 1.1.
- The tank busters Breath of Al'zerac, Glacial Slam, Calamitous Fracture, Abyssal Offering, Creeping Death and Fang
  Strike on the tank alone, landed. The log's `amount` has the absorbed part in it (docs/SIMULATING.md, Levels):

  | Sample | Hits | `amount` over max health | Hits with `amount` over max health | `amount` − `absorbed` over max health | Hits with it over max health | `amount` over `unmitigatedAmount` |
  | --- | --- | --- | --- | --- | --- | --- |
  | Before 5.2.0, 44 to 50 | 121 | 0.88 | 51 | 0.17 | 0 | 0.210 |
  | 5.2.0, 30 to 38 | 39 | 1.12 | 28 | 0.34 | 3 | 0.257 |

  The absorbs on the tank (its own and the party's) take the part of a tank buster above max health. Each of the 3 hits
  above max health after its absorbs has the tank's `death` event within 0.1 s.
- In a sim of the profiles at Eternal 38 with the 0.5.1.0 `BossTankBuster` every 4 s and the default action lists, a
  tank buster's damage after mitigation over its unmitigated damage is 0.180 to 0.556 for Helena, 0.136 to 0.900 for
  Meiko and 0.154 to 0.900 for Xavian (0 on a hit Meiko's or Xavian's immunity takes). At the amount of the 5.2.0 line with
  the enemy damage debuffs in its base amounts, 1376.6 (1395.4 without them), the lowest and highest of those shares give
  a tank buster after mitigation of this share of max health:

  | Hero | Eternal 38, lowest | Eternal 38, highest | Eternal 40, lowest | Eternal 40, highest |
  | --- | --- | --- | --- | --- |
  | Helena | 0.94 | 2.91 | 1.03 | 3.20 |
  | Meiko | 0.72 | 4.75 | 0.79 | 5.23 |
  | Xavian | 0.88 | 5.14 | 0.97 | 5.65 |

- `DefaultListFitTests` with this list over the 36 files: the p95 of each member's 5 s base damage over max health, sim
  over log, has a median of 0.838 for tank members (boss 1.182, trash 0.820) and a p99 of 0.845.
- The 5 s windows of damage on the tank before absorbs, over max health a second, p90 and p99: in the logs before
  5.2.0 at levels 44 to 50 (ADR 0400, the damage scales of levels 34 to 42 of 5.2.0), in the logs of 5.2.0 at levels
  30 to 38 (`tools/measure-external-heals.cs`, 4 Helena, 2 Meiko and 6 Xavian fights, a mean level of 33), and in the
  typical fight of a sim of each profile, `--dungeon Default`, 200 iterations, with the list of base amounts with the enemy
  damage debuffs in them (470.48 base damage a second). A typical fight is one
  fight of 490 s, so its p99 is of 5 windows:

  | Hero | Logs, 5.2.0, 30 to 38 | Logs before 5.2.0, 44 to 50 | Sim, Eternal 38 | Sim, Eternal 47 |
  | --- | --- | --- | --- | --- |
  | Helena | 37.1 % / 60.1 % | 39 % / 61 % | 37.5 % / 79.0 % | 57.2 % / 102.3 % |
  | Meiko | 27.2 % / 40.9 % | 33 % / 52 % | 21.4 % / 49.6 % | 46.6 % / 81.7 % |
  | Xavian | 44.2 % / 76.2 % | 42 % / 71 % | 38.0 % / 83.0 % | 77.2 % / 127.8 % |

## Decision

- `DamagePatternDefaults` is the pattern reader's measure of the 36 whole-fight files of patch 5.2.0, its 20 lines in
  the measure's order. `DefaultPatternFights` (tests) names the 36 files by report and fight. `PatternReaderTests` and
  `DefaultListFitTests` read those files alone and check the list against their measure. With whole-fight files in
  `data/fights`, a missing file of the 36 fails them.
- `DamagePatternRun.Hit` keeps its factors: a line's amount is the base amount of one hit at any level, and
  `DifficultyLevel.Damage` is the level's whole scaling.
- `PatternReader` divides each logged hit's `unmitigatedAmount` by the level's damage scale times the logged party's
  `EnemyPrimaryStat` (`PatternReader.CompositionOf`). A line read from a fight of a party other than 1 tank, 1 healer
  and 2 DPS heroes has the base amount of a 1/1/2 party, and a sim of that fight's party multiplies it back.
  `LoggedHit.Unmitigated` is the base amount times the same product, the log's own number.
- `PatternReader` divides each logged hit's `unmitigatedAmount` by the damage scale of the enemy damage debuffs on its
  source at its time too: each debuff of `EnemyDamageDebuffs` (Meiko's Enfeebled and Sylvie's Enfeebling Rootsap, their
  `DamageScale` modifiers from their `AuraDef`s) from its `applydebuff` or `refreshdebuff` to its `removedebuff`.
  `LoggedHit.Unmitigated` and `LoggedHit.Counted` multiply the debuffs back in.
- A log from before 5.2.0 has no level of the 5.2.0 table (ADR 0388). Its levels 44 to 50 have the damage scales of
  levels 34 to 42 of 5.2.0, and its level 47 that of level 38.

## Code

- `src/FellowshipSim.Core/Engine/DamagePatternDefaults.cs`: `DamagePatternDefaults`, `DamagePatternDefaults.Hits`
- `src/FellowshipSim.Engine/Replay/PatternReader.cs`: `PatternReader.CompositionOf`, `PatternReader.Read`
- `src/FellowshipSim.Engine/Replay/EnemyDamageDebuffs.cs`: `EnemyDamageDebuffs`
- `tests/FellowshipSim.Tests/PatternReaderTests.cs`: `PatternReaderTests`
- `tests/FellowshipSim.Tests/DefaultPatternFights.cs`: `DefaultPatternFights.Fights`
- `tests/FellowshipSim.Tests/DefaultListFitTests.cs`: `DefaultListFitTests`
- `tests/FellowshipSim.Tests/DamagePatternTests.cs`: `DamagePatternTests`
