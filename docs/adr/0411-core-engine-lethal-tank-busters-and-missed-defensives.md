# 0411. A lethal tank buster is rescued and counted, and a tank's death is a missed defensive from the game data

Status: Accepted. Amends [0400](0400-core-engine-tank-death-prevention.md). Amended by [0412](0412-core-engine-castable-defensives.md).

## Context

- The user's rule: a boss mechanic's hit that would kill the tank is rescued as any other lethal hit (the tank lands at
  30% to 70% of its health, and the heal is external healing), and the fight counts it as a lethal tank buster. A death
  is a one-shot from a missed defensive alone: a lethal boss mechanic hit while one of the tank's own defensive
  cooldowns was ready and off, with that defensive's damage reduction enough for the tank to survive the hit. The
  defensives come from the game data.
- Before this record every boss mechanic hit at least the tank's max health after its mitigation and own absorbs was a
  death (ADR 0400). `profiles/winter-reset`, `--dungeon Default`, Eternal 40, 250 iterations, 4 threads: deaths a fight
  Helena 1.868, Meiko 1.416, Xavian 1.540.
- The game data's effect records name the ability that applies them (`appliedBy`) or that they belong to (`partOf`),
  their tags (`EffectType.Beneficial`, `EffectType.Absorption`, `EffectLogic.System`) and their modifiers. The ability
  records have their cooldown and category.

## Decision

- **The defensives.** `DefensiveGenerator` writes `GameDefensives.ByAbility` (`Generated/Codex/Defensive`): an
  `AbilityDefense` for each ability record with a cooldown or a resource cost (ADR 0412), a hero and a category other than `Relic`, with at least one
  effect record linked to it by `appliedBy` or `partOf`, tagged `EffectType.Beneficial` and not `EffectLogic.System`, that
  either has a modifier of `IncomingDamageMultiplier`, `PhysicalIncomingDamageMultiplier`,
  `MagicalIncomingDamageMultiplier` or `DamageMitigationScale` with a value under 1 (`MultiplyCompound`, `Multiplicitive`
  or `Override`) or has the tag `EffectType.Absorption`. The record's multipliers are the products of those modifiers,
  `Absorbs` is the absorption tag, and `Effects` are the linked effects. The tanks' defensives: Helena's Shield Slam
  (absorb, Empowered Shield Slam: Barrier) and Grand Melee (magic x 0.8), Meiko's Stone Shield (x 0.65), Xavian's Solar
  Shield (absorb) and Shining Halo (x 0.8), and each weapon ability of the table in a build with that weapon.
- **The judgment.** `ExternalHealing` takes the defensives among its hero's abilities at construction. `DealDamageTo`
  gives it each hit's damage before absorbs, its absorbed part and its damage after absorbs (`ExternalHealing.Judge`). A
  boss mechanic hit (ADR 0400) with damage after absorbs at least the tank's health is lethal. With deaths on, for each
  defensive the tank can cast (`Ability.CanCast`, ADR 0412) and none of whose effects is an aura on the tank, the hit's
  damage with the defensive is the damage before absorbs times the defensive's multiplier for the hit's school, less the
  hit's absorbed part, then under the defensive's own effect where it has one (`IDefensiveEffect`, ADR 0412). The
  first defensive under which that damage is less than the tank's health makes the hit a death (ADR 0400's one-shot), and
  the death counts with the defensive. Otherwise `Health.Lose` rescues the hit (`ExternalHealing.Rescue`) and
  `ExternalHealing.LethalBossMechanic` counts it.
- **The counts.** `HealthTally` keeps the lethal tank busters and the missed defensives by name. `TankReport` has
  `LethalTankBusters` (rescued lethal hits a fight), `LethalTankBustersByAbility` (by the hit's ability) and
  `MissedDefensives` (deaths a fight by the defensive ready at them). `DeathsReport.ByAbility` has the deaths by the hit's
  ability. A lethal tank buster and a death are separate counts: their sum is every lethal boss mechanic hit.
- **The views.** `TankSection.vue` has a Lethal tank busters tile (a fight, and the deaths with a defensive ready) and a
  Boss mechanic table: each hit's lethal hits and deaths a fight, then each missed defensive's deaths. The command line's
  text has the lethal tank busters a fight and by ability, the deaths by ability and the deaths by defensive ready.

## Consequences

- `profiles/winter-reset`, `--dungeon Default`, Eternal 40, 250 iterations, 4 threads, with the warning of ADR 0403:

  | Hero | Lethal tank busters a fight | Deaths a fight | Deaths by defensive ready | DTPS | Mitigated % | EHRPS |
  | --- | --- | --- | --- | --- | --- | --- |
  | Helena | 1.812 (`tank_buster` 1.800, `spell` 0.012) | 0.036 (`tank_buster`) | Grand Melee 0.036 | 5,995 | 89.23% | 4,145 |
  | Meiko | 1.264 (`tank_buster` 1.252, `spell` 0.012) | 0.016 (`spell`) | Stone Shield 0.016 | 4,454 | 88.11% | 2,025 |
  | Xavian | 1.464 (`tank_buster` 1.352, `spell` 0.112) | 0.024 (`spell` 0.016, `tank_buster` 0.008) | Solar Shield 0.024 | 7,969 | 81.23% | 2,007 |
- Final, with ADRs 0410 to 0413 (the castable defensives of ADR 0412 and a line name each), mean of seeds 1, 100001 and
  200001:

  | Hero | Lethal tank busters a fight | Deaths a fight | Deaths by defensive ready | DTPS | Mitigated % | EHRPS |
  | --- | --- | --- | --- | --- | --- | --- |
  | Helena | 1.163 (`boss_tank_buster_magic` 1.159) | 0.072 (`boss_tank_buster_magic` 0.057, `boss_spell_tank` 0.015) | Shield Slam 0.052, Grand Melee 0.013, Siegebreaker 0.007 | 5,931 | 89.42% | 4,075 |
  | Meiko | 1.292 (`boss_tank_buster_magic` 1.283) | 0.028 (`boss_tank_buster_magic` 0.020, `boss_spell_tank` 0.007) | Twin Souls: Bulwark 0.021, Stone Shield 0.007 | 4,408 | 88.15% | 1,878 |
  | Xavian | 0.557 (`boss_tank_buster_magic` 0.475, `boss_spell_tank` 0.055) | 0.141 (`boss_spell_tank` 0.123, `boss_tank_buster_magic` 0.016) | Decree of the Sun 0.097, Solar Shield 0.041 | 6,866 | 83.52% | 1,388 |

## Code

- `src/FellowshipSim.Codex.Generators/DefensiveGenerator.cs`, `src/FellowshipSim.Core/Generated/Codex/Defensive/GameDefensives.g.cs`
- `src/FellowshipSim.Core/Domain/AbilityDefense.cs`, `src/FellowshipSim.Core/Domain/IDefensiveEffect.cs`
- `src/FellowshipSim.Core/Heroes/Xavian/Abilities/SolarShield.cs`: `SolarShield.DamageUnder`
- `src/FellowshipSim.Core/Engine/ExternalHealing.cs`: `ExternalHealing.Judge`, `ExternalHealing.Rescue`,
  `ExternalHealing.LethalBossMechanic`, `ExternalHealing.MissedDefensive`
- `src/FellowshipSim.Core/Engine/SimulationContext.cs`: `SimulationContext.DealDamageTo`
- `src/FellowshipSim.Core/Domain/Health.cs`: `Health.Lose`
- `src/FellowshipSim.Core/Engine/HealthRecorder.cs`, `src/FellowshipSim.Core/Engine/HealthTally.cs`,
  `src/FellowshipSim.Core/Engine/MonteCarloChunk.cs`, `src/FellowshipSim.Core/Engine/TankReport.cs`
- `src/FellowshipSim.Reports/client/src/TankSection.vue`, `src/FellowshipSim.Reports/client/src/simReport.ts`,
  `src/FellowshipSim.Cli/TextSummary.cs`
- `tests/FellowshipSim.Tests/ExternalHealingTests.cs`, `src/FellowshipSim.Reports/client/src/tank.test.ts`
