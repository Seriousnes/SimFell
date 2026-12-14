# 0413. Each line of a pattern reading and of the default list has a name of its own

Status: Accepted. Amends [0403](0403-core-apl-incoming-hit-countdown.md) and [0409](0409-core-engine-tank-busters.md).

## Context

- `incoming_hit.<name>.in` (ADR 0403) is the time to the earliest hit of the lines with that name. The pattern reader named
  a line by its kind alone (`PatternReader.KindNames`), so the default list had six names over 20 lines: both tank
  buster lines (ADR 0409) were `tank_buster`, and `spell` was the boss's spell on the tank, the boss's spell on the
  others and the trash spell on the tank.
- Helena's Grand Melee takes 20% off magic damage alone. Meiko's Stone Shield and Xavian's Decree of the Sun meet the
  boss's spell on the tank, not the spells on the others.
- A reader group is one kind, target, count, phase and tank buster school (`PatternReading.GroupKey`).

## Decision

- **The name.** `PatternReader.LineName` names a line from its group: the phase (`boss`, `trash`; none for `any`), the
  kind, the school of a `tank_buster` (`physical`, `magic`), the target (`tank`, `not_tank`, `all`, `random`) and a count
  above 1, joined by `_`. A `tank_buster` on the tank and an `aoe` on all have no target in the name, since the kind has
  that target. `PatternReading.Kinds` names each line by it (`PatternReading.LineNameOf`), so a fight's import and the
  default list's measure write it. The words are the profile line's words (`IncomingHitLine.WordOf`).
- **The default list.** `DamagePatternDefaults` has the names: `boss_auto_attack_tank`, `boss_auto_attack_not_tank`,
  `boss_tank_buster_physical`, `boss_tank_buster_magic`, `boss_physical_hit_tank`, `boss_physical_hit_not_tank`,
  `boss_spell_tank`, `boss_spell_not_tank`, `boss_aoe`, `boss_dot_tank`, `boss_dot_all`, `boss_dot_not_tank`,
  `trash_auto_attack_tank`, `trash_auto_attack_not_tank`, `trash_physical_hit_tank`, `trash_physical_hit_random_2`,
  `trash_physical_hit_not_tank`, `trash_spell_tank`, `trash_aoe` and `trash_dot_all`. The action-list vocabulary of the
  `incoming_hit` scope is these names (`AplVocabulary.IncomingHits`).
- **The groups keep their kind.** `PatternGroup.Name` is the kind: the folding of small groups (`PatternReading.Hosts`)
  and the measure tests select groups by it.
- **The tank lists.** A condition on both tank busters names both lines. Helena's Siegebreaker waits for either tank
  buster, and her Grand Melee for `boss_tank_buster_magic`. Meiko's Stone Shield and Xavian's Decree of the Sun wait for
  either tank buster or `boss_spell_tank`.
- **The tallies.** A hit's `TallyName` is its line's name, so the damage taken, lethal tank busters and deaths by
  ability have a row for each line.

## Consequences

- A profile's own `incoming_hit` lines keep their names: a name is any text, and `incoming_hit.<name>.in` reads the
  profile's lines with that name.
- Re-sim of `profiles/winter-reset`, `--dungeon Default`, Eternal 40, 250 iterations, 4 threads, the mean of seeds 1,
  100001 and 200001, with ADR 0412's defensives:

  | Hero | DPS | Boss fight DPS | DTPS | Mitigated % | EHRPS | Lethal tank busters a fight | Deaths a fight | Mean health |
  | --- | --- | --- | --- | --- | --- | --- | --- | --- |
  | Helena | 9,296 | 5,684 | 5,931 | 89.42% | 4,075 | 1.163 | 0.072 | 35.6% |
  | Meiko | 10,441 | 6,546 | 4,408 | 88.15% | 1,878 | 1.292 | 0.028 | 59.5% |
  | Xavian | 9,930 | 6,630 | 6,866 | 83.52% | 1,388 | 0.557 | 0.141 | 76.0% |

  The deaths by ability and by defensive ready are in ADR 0411's table. Mean health is the mean of the health timeline,
  a share of max health.

## Code

- `src/FellowshipSim.Engine/Replay/PatternReader.cs`: `PatternReader.LineName`
- `src/FellowshipSim.Engine/Replay/PatternReading.cs`: `PatternReading.LineNameOf`, `PatternReading.CountOf`
- `src/FellowshipSim.Engine/IncomingHitLine.cs`: `IncomingHitLine.WordOf`
- `src/FellowshipSim.Core/Engine/DamagePatternDefaults.cs`
- `src/FellowshipSim.Core/Heroes/Helena/ActionLists/Default.simc`, `src/FellowshipSim.Core/Heroes/Meiko/ActionLists/Default.simc`,
  `src/FellowshipSim.Core/Heroes/Xavian/ActionLists/Default.simc`
- `tests/FellowshipSim.Tests/DamagePatternTests.cs`, `tests/FellowshipSim.Tests/PatternReaderTests.cs`,
  `tests/FellowshipSim.Tests/DefaultListFitTests.cs`, `tests/FellowshipSim.Tests/ExternalHealingTests.cs`
