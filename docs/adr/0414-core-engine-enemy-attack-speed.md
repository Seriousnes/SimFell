# 0414. An enemy has an attack speed, and an auto-attack line's interval is over it

Status: Accepted. Amends [0405](0405-engine-replay-incoming-hit-sizes-by-level.md): the default list's four auto-attack
intervals are the reader's measure with the logged Rowdy Rootsap taken out.

## Context

Blueprint and binary reads, build 27319798:

- A creature's auto attack is on the AI slot timer. Its rate is Haste + AttackSpeed − 1, and AttackSpeed at base Haste.
  An `AbilityType.AutoAttack` slot's timer is Cooldown / clamp(rate, 0.001, 999). The timer is set at the ability's end,
  so a debuff applied mid-swing changes the next swing.
- The cooldowns of the other AI slots have no AttackSpeed term. A tank buster keeps its cadence.
- AttackSpeed is the stock GAS aggregate: ((Base + ΣAdd) × (1 + Σ(m − 1)) / (1 + Σ(d − 1)) × Πcompound) + ΣAddFinal,
  with no floor. One source's debuff refreshes and has one stack.
- Debilitating Vortex (Meiko) is effect 1511, MultiplyCompound 0.8, 5 s, on each enemy a Spirited Vortex damage event
  hits. Its tag `EffectType.CrowdControl` keeps it off a creature with effect 142 (GE_CCImmune) or effect 120
  (GE_Shared_Immunity_AllCC). Effect 142 grants effect 120. 33 of the 36 Boss-rank creatures have effect 142 or 120
  among their passives: 31 have 142, and 318 and 321 have 120. 79, 140 and 270 have neither. 62 other creatures have
  one.
- Imposing Presence (Xavian) is effect 2657 with child 3114, MultiplyCompound 0.8, on each enemy in Shining Halo while the
  halo lasts. Rowdy Rootsap (Sylvie) is effect 2309 with child 3129, Division 2, on each enemy within 700 of Enfeebling
  Rootsap's target while the target has the Rootsap debuff. Neither child is crowd control.
- Combat logs have effect 2309 (log ID 1002309, in 57 files of `data/fights` and 7 of the 36 of ADR 0405). Effects 1511,
  2657 and 3114 have no log events (`logsEffectEvents` is absent from the codex records), and no file has their log IDs,
  though 27 files have Debilitating Vortex and 11 Imposing Presence.

## Decision

- **Attack speed.** `StatType.AttackSpeed` and `ModifierOp.Division` (`StatModifier.Divided`). `ModifierFold` adds each
  divisor's d − 1 to the denominator. `EnemyTarget.AttackSpeed(now)` folds the enemy's auras from 1, and
  `EnemyTarget.SwingRate(now)` clamps it to `LeastAttackSpeed` 0.001 and `MostAttackSpeed` 999.
- **Crowd control immunity.** `EnemyTarget.CrowdControlImmune` is `CrowdControlImmunity.Of(creature, boss)`: true for a
  creature with effect 142 or 120 among its generated passives. An enemy group with no creature of the game data is
  immune when it is a boss, so the generic boss and a boss training dummy are immune and generic trash is not.
  `EnemyTarget.ApplyDebuff` applies a debuff with `AuraDef.CrowdControl` to an enemy without the immunity alone.
- **Auto-attack lines.** `IncomingHitKind.AutoAttack` marks a line, and a profile line has it as `auto_attack=true`.
  `PatternReading.Kinds` sets it on the reader's `auto_attack` groups (the creature's `AutoAttack` slot), and
  `DamagePatternDefaults` has it on its four auto-attack lines. `boss_physical_hit_tank` and
  `trash_physical_hit_tank` have the auto-attack preset and no mark.
- **The interval.** `DamagePatternRun` divides a marked line's rolled interval by the swing rate when it rolls the wait,
  so a debuff changes the next swing. A boss line's rate is its phase enemy's. Any other marked line is a pack of enemies
  summed into one line: its rate is the mean swing rate of the active enemies, so the share of the pack under a debuff
  scales the line. Every other line keeps its interval.
- **The talents.** `DebilitatingVortex.Debuff` goes on each enemy a Spirited Vortex hit damages. `ImposingPresence.Debuff`
  goes on every active enemy at the halo's placing and each pulse, and comes off every enemy at the halo's end
  (`ShiningHalo.Ended`). `RowdyRootsap.Debuff` goes on every active enemy at each Enfeebling Rootsap for the Rootsap
  debuff's 10 s, and comes off when the Rootsap target dies with no other enemy under the Rootsap debuff. The engine has
  no positions: a trash pack is stacked inside the halo and inside 700 of the Rootsap target.
- **The reader.** A logged swing is 1 / AttackSpeed swings at full speed. `PatternReader` keeps the attack-speed
  debuffs of `EnemyAttackSpeedDebuffs` on each enemy instance and gives each hit a `SwingWeight` of 1 / the swing rate
  of its source's debuffs. `PatternGroup.RateAmount` counts an `auto_attack` group's hit at its base amount × that weight,
  and `PatternReading.BaseRate` is `RateAmount` over the phase seconds. `BaseAmount` and the hits' amounts are the log's.
  A swing under Rowdy Rootsap counts twice in its line's rate.
- **The default list.** The reader over the 36 files of ADR 0405 gives `boss_auto_attack_tank` 1.114 s (was 1.131),
  `boss_auto_attack_not_tank` 20.718 s (20.736), `trash_auto_attack_tank` 0.469 s (0.475) and
  `trash_auto_attack_not_tank` 5.277 s (5.29). The other 16 lines are the same. The list's base damage a second at four
  members is 492.28 (was 487.64).

## Consequences

- Harsh Winds (1511) and Imposing Presence (2657) have no log events, so a logged auto-attack rate under them stays in
  the measure and the sim with those talents counts their slow a second time.
- The halo's debuff comes off at the first pulse time past the halo's end, up to 1.5 s late.
- Re-sim of `profiles/winter-reset`, `--dungeon Default`, 1,000 iterations, 4 threads, the mean of seeds 1, 1001 and
  2001. The talent rows are each profile with the talent in its row (Debilitating Vortex in place of Guardian's Fluidity,
  Imposing Presence and Rowdy Rootsap added):

  | Profile | DTPS before | DTPS after | EHRPS before | EHRPS after | HPS before | HPS after |
  | --- | --- | --- | --- | --- | --- | --- |
  | Meiko | 4,423.7 | 4,458.4 | 1,891.1 | 1,912.3 | | |
  | Meiko, Debilitating Vortex | 4,666.3 | 4,495.9 | 2,156.1 | 2,085.4 | | |
  | Xavian | 6,847.4 | 6,936.5 | 1,366.9 | 1,404.9 | | |
  | Xavian, Imposing Presence | 6,847.4 | 5,913.0 | 1,366.9 | 939.2 | | |
  | Sylvie | | | | | 6,539.0 | 6,587.0 |
  | Sylvie, Rowdy Rootsap | | | | | 6,539.0 | 6,303.7 |

  The profiles without the talents take more damage by the default list's shorter auto-attack intervals. Debilitating
  Vortex slows the Default dungeon's Coldbrine Fiends, Eldrin Chronomancers and Ice Shardlings alone: its bosses
  Ancient Koros and Cithrel and its Glacial Colossus have effect 142.

## Code

- `src/FellowshipSim.Core/Engine/StatBlock.cs`: `StatType.AttackSpeed`, `ModifierOp.Division`, `ModifierFold`
- `src/FellowshipSim.Core/Domain/EnemyTarget.cs`: `AttackSpeed`, `SwingRate`, `CrowdControlImmune`, `ApplyDebuff`
- `src/FellowshipSim.Core/Domain/CrowdControlImmunity.cs`
- `src/FellowshipSim.Core/Engine/IncomingHitKind.cs`, `src/FellowshipSim.Core/Engine/DamagePatternRun.cs`,
  `src/FellowshipSim.Core/Engine/DamagePatternDefaults.cs`, `src/FellowshipSim.Core/Engine/DungeonFight.cs`
- `src/FellowshipSim.Core/Heroes/Meiko/Talents/DebilitatingVortex.cs`,
  `src/FellowshipSim.Core/Heroes/Xavian/Talents/ImposingPresence.cs`,
  `src/FellowshipSim.Core/Heroes/Sylvie/Talents/RowdyRootsap.cs`
- `src/FellowshipSim.Engine/IncomingHitLine.cs`, `src/FellowshipSim.Engine/Replay/EnemyAttackSpeedDebuffs.cs`,
  `src/FellowshipSim.Engine/Replay/PatternReader.cs`, `src/FellowshipSim.Engine/Replay/PatternReading.cs`
- `tests/FellowshipSim.Tests/EnemyAttackSpeedTests.cs`, `tests/FellowshipSim.Tests/DamagePatternTests.cs`,
  `tests/FellowshipSim.Tests/PatternReaderTests.cs`
