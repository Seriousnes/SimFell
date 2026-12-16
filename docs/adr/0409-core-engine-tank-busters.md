# 0409. A tank buster line for each school, and a tank healed to full before each boss mechanic

Status: Accepted. Amends [0400](0400-core-engine-tank-death-prevention.md) and
[0405](0405-engine-replay-incoming-hit-sizes-by-level.md). Amended by
[0411](0411-core-engine-lethal-tank-busters-and-missed-defensives.md): a boss mechanic's one-shot is a lethal tank buster,
rescued, and a death only with a defensive ready; and by [0413](0413-engine-replay-pattern-line-names.md): the lines
are `boss_tank_buster_physical` and `boss_tank_buster_magic`.

## Context

- `TankBusterMeasureTests` (`TANK_BUSTER_MEASURE=1`; `TANK_BUSTER_MEASURE_LOWEST` sets a lowest level,
  `TANK_BUSTER_MEASURE_GROUP` another boss group on the tank, `TANK_BUSTER_MEASURE_OUT` a file) lists each boss
  `tank_buster` hit of the pattern reader in the whole-fight files of patch 5.2.0: its ability, school and preset, hit type,
  base amount, damage after mitigation before absorbs, the tank's health and absorbs just before it, the boss's
  `begincast` of the same ability, and a death within 0.1 s. A hit's damage after mitigation before absorbs is the log's
  `amount` (`LoggedHit.HealthLostOf` + `absorbed`). Its share is that damage over `unmitigatedAmount`.
- The 36 files of ADR 0405 and `3q9Za4BWJmVLgHy1_fight16` (Eternal 40, Silken Hollow, Xavian): 11,253 boss seconds and
  144 boss tank busters, one every 78.1 boss seconds. Each cast is one hit. 133 landed and 11 met an immunity.

  | Ability | Hits | School, preset | Median base | Median share | Median warning |
  | --- | --- | --- | --- | --- | --- |
  | Breath of Al'zerac | 42 | magic, `EnemyMagicalArea` | 1131 | 0.345 | 1.50 s |
  | Glacial Slam | 27 | magic, `EnemyMagicalArea` | 1830 | 0.347 | no `begincast` |
  | Calamitous Fracture | 17 | magic, `EnemyMagicalArea` | 1671 | 0.223 | no `begincast` |
  | Abyssal Offering | 15 | magic, `EnemyMagicalDirect` | 1223 | 0.309 | 2.00 s |
  | Crush Armor | 14 | physical, `EnemyPhysicalDirect` | 1064 | 0.139 | 1.00 s |
  | Fangroot Snap | 12 | physical, `EnemyPhysicalArea` | 1427 | 0.091 | 2.00 s |
  | Fang Strike | 5 | physical, `EnemyPhysicalDirect` | 1524 | 0.125 | 2.50 s |
  | Icy Death | 4 | magic, `EnemyMagicalDirect` | 1705 | 0.261 | 2.09 s |
  | Revelation | 3 | magic, `EnemyMagicalArea` | 2020 | 0.247 | 3.01 s |
  | Creeping Death | 2 | magic, `EnemyMagicalDirect` | 1167 | 0.325 | 3.22 s |
  | Glacial Spikes | 2 | magic, `EnemyMagicalArea` | 1153 | 0.340 | no `begincast` |
  | Wicked Hook | 1 | physical, `EnemyPhysicalAutoAttack` | 1049 | 0.159 | 4.34 s |

- 112 of the 144 hits are magic and 32 physical. The shares of the landed hits, damage after mitigation before absorbs over
  unmitigated:

  | Sample | Magic | Physical | Helena | Meiko | Xavian |
  | --- | --- | --- | --- | --- | --- |
  | Every level | 0.316 (102) | 0.153 (31) | 0.313 (51) | 0.231 (40) | 0.279 (42) |
  | Levels 30 to 40 | 0.269 (46) | 0.148 (20) | 0.263 (33) | 0.165 (6) | 0.211 (27) |

- The single `tank_buster` line of ADR 0405 is magic, `EnemyMagicalArea`, the plurality of the hits. A sim gives each of its
  hits a magic hit's mitigation, and a physical tank buster in the logs takes armor and about half the share of a magic
  one.
- The tank just before a landed boss tank buster: at full health for 106 of 133, a p10 of 0.93 of max health. At the
  boss's `begincast` of the hit's ability: at full health for 68 of 93. Its absorbs (its own and the party's): a median
  of 0, a p75 of 0.25 and a p90 of 0.51 of max health. The boss's `spell` on the tank (377 hits): at full health for 271
  of 365 landed, a p10 of 0.85.
- The warning, from the boss's `begincast` of the hit's ability to the hit, for the 98 hits with one (Glacial Slam, Calamitous Fracture and Glacial Spikes have none): p10 1.00 s, median
  1.50 s, p90 2.50 s.
- A landed boss tank buster's damage after mitigation before absorbs over the logged tank's max health, scaled to the
  damage scale of Eternal 40: at least 1 for 99 of 133 hits, and for 46 of the 66 hits at levels 30 to 40. As logged it is
  at least 1 for 40 of 133, and the health lost after absorbs is at least max health for 4 of them, each with the tank's
  `death`.
- The profiles of `profiles/winter-reset`, `--dungeon Default`, Eternal 40, 250 iterations, 4 threads, before this
  decision: a tank buster's damage after mitigation before absorbs over its unmitigated damage is 0.227 for Helena, 0.168
  for Meiko and 0.295 for Xavian, its after-mitigation damage at least max health on 1.83, 1.37 and 1.64 of about 2.8
  tank busters a fight.

## Decision

- `PatternReader` gives a `tank_buster` cast its group by school (`PatternGroup.School`): a boss `tank_buster` group of
  each school, and a line of each. A boss `tank_buster` group is a line at any share of its phase's base damage
  (`PatternReading.Hosts`). A trash `tank_buster` group folds as any other group.
- `DamagePatternDefaults` has two boss tank busters, from the measure of the 36 files of ADR 0405:
  `BossPhysicalTankBuster` (physical, `EnemyPhysicalDirect`, 1231 every 395.66 s, spread 0.55, interval sigma 0.8) and
  `BossTankBuster` (magic, `EnemyMagicalArea`, 1436.5 every 98.919 s, spread 0.75, interval sigma 0.53). Together they
  have the base damage a second and the casts a second of the single line. The other 18 lines are unchanged.
- Before each hit of a boss mechanic (`ExternalHealing.IsBossMechanic`: both tank busters and the boss's `spell` on the
  tank) the tank is healed to full health, at the hit's time and before its damage (`ExternalHealing.Incoming`). The
  logged tank is at full health just before 80% of the landed boss tank busters and 74% of the boss's spells on it. The
  heal is external healing: `ExternalHealing.Prevented` has it, as it has a death-prevention heal. It goes through
  `Health.Restore`, so it raises the tank's health-changed hooks and is in no healing row.
- A party member's absorbs before a boss mechanic are not part of the sim. A boss mechanic's one-shot is the hit after
  the tank's mitigation and own absorbs, from full health.

## Consequences

- The profiles after this decision, same settings:

  | Hero | Tank busters a fight | Share before absorbs | One-shots by `tank_buster` | One-shots by `spell` | External healing required | Of damage taken |
  | --- | --- | --- | --- | --- | --- | --- |
  | Helena | 2.57 | 0.255 | 1.844 | 0.024 | 3,911 a second | 82.1% |
  | Meiko | 2.61 | 0.185 | 1.304 | 0.112 | 2,153 a second | 52.0% |
  | Xavian | 2.52 | 0.279 | 1.316 | 0.224 | 1,900 a second | 50.1% |

  Before it: Helena 1.828 and 0.004, 3,720 a second (80.0%); Meiko 1.368 and 0.028, 1,957 (48.4%); Xavian 1.636 and
  0.140, 1,802 (47.3%).
- Final, with ADRs 0410 to 0413 (lethal tank busters rescued and deaths of a missed defensive alone, ADRs 0411 and 0412),
  mean of seeds 1, 100001 and 200001:

  | Hero | Lethal tank busters a fight | Deaths a fight | External healing required | Of damage taken |
  | --- | --- | --- | --- | --- |
  | Helena | 1.163 | 0.072 | 4,011 a second | 87.6% |
  | Meiko | 1.292 | 0.028 | 1,827 a second | 49.1% |
  | Xavian | 0.557 | 0.141 | 1,345 a second | 48.4% |
- At Eternal 40 most tank busters are lethal from full health after mitigation, in the logs (99 of 133) and in the sims.
  The tank's own defensives and absorbs are what keep it alive in its own sim; its action list sets their timing.

## Code

- `src/FellowshipSim.Engine/Replay/PatternReader.cs`, `src/FellowshipSim.Engine/Replay/PatternReading.cs`,
  `src/FellowshipSim.Engine/Replay/PatternGroup.cs`: `PatternGroup.School`, the tank buster groups by school and their fold
- `src/FellowshipSim.Core/Engine/DamagePatternDefaults.cs`: `BossPhysicalTankBuster`, `BossTankBuster`
- `src/FellowshipSim.Core/Engine/ExternalHealing.cs`: `ExternalHealing.Incoming`, the heal to full health
- `tests/FellowshipSim.Tests/TankBusterMeasureTests.cs`: the measure
- `tests/FellowshipSim.Tests/ExternalHealingTests.cs`: `ExternalHealingTests`
