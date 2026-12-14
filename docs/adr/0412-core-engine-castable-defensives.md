# 0412. A missed defensive is one the tank can cast, and a defensive states its own effect on a hit

Status: Accepted. Amends [0411](0411-core-engine-lethal-tank-busters-and-missed-defensives.md).

## Context

- ADR 0411 judges a lethal boss mechanic hit against the tank's defensives from `GameDefensives`: the ability records
  with a cooldown, and a defensive whose cooldown is ready.
- Helena's Siegebreaker (ability 1515) and Xavian's Decree of the Sun (ability 1853) have no cooldown. Each costs 100
  Spirit. Siegebreaker's effect 2224 is `IncomingDamageMultiplier` 0.75; Decree of the Sun's effect 2557 is
  `DamageMitigationScale` Override 0 and its effect 2558 `IncomingDamageMultiplier` 0.5. Each effect is Beneficial and
  not System.
- Two defensives have an effect on a hit that their effects' modifiers do not have. Meiko's Twin Souls: Bulwark puts up the
  Sibling of Earth, and the Sibling takes each hit on her (`Heroes/Meiko/NOTES.md`). Helena's Shield Slam puts up the
  Empowered Shield Slam barrier (effect 2229) only with an Empowered Shield Slam stack (effect 2435) up
  (`Heroes/Helena/NOTES.md`).

## Decision

- **The defensives.** `DefensiveGenerator` takes each ability record with a cooldown or a resource cost (`cost` above 0).
  The table gains Siegebreaker (x 0.75), Decree of the Sun (x 0) and Aeona's Oblivion (ability 1970, an absorb).
- **Castable.** A defensive at a lethal hit is one the tank can cast (`Ability.CanCast`): its cooldown has a charge, and
  the tank has its resource cost (Spirit, Mana).
- **A defensive's own effect.** `IDefensiveEffect` has a defensive's effect on a hit, in the hero's code:
  `DefensiveUp` (the defensive is in effect, so it is no missed defensive) and `DamageUnder` (the hit's damage after
  absorbs under the defensive, from the damage under the table's multiplier). `ExternalHealing` takes each ability with a
  row of `GameDefensives` or with `IDefensiveEffect`.
  - Xavian's Solar Shield: up with its buff (effect 2551); the damage less its cast absorb.
  - Helena's Shield Slam: up with the barrier; with an Empowered Shield Slam stack up, the damage less the barrier's
    absorb (`HoldTheLine.BarrierDamage`: 17.43 × Strength × (1 + Expertise) over the barrier's consumption scaler),
    otherwise the damage.
  - Meiko's Twin Souls: Bulwark: up while the Sibling of Earth stands; the damage under it is 0.

## Consequences

- Helena and Xavian at full Spirit have a castable defensive at every lethal boss mechanic hit: Decree of the Sun takes
  the whole hit, and Siegebreaker a quarter of it. Their deaths a fight rise with the time they hold 100 Spirit.
- `profiles/winter-reset`, `--dungeon Default`, Eternal 40, 250 iterations, 4 threads, mean of seeds 1, 100001 and
  200001, with the names of ADR 0413: deaths a fight Helena 0.072 (Shield Slam 0.052, Grand Melee 0.013, Siegebreaker
  0.007), Meiko 0.028 (Twin Souls: Bulwark 0.021, Stone Shield 0.007), Xavian 0.141 (Decree of the Sun 0.097, Solar
  Shield 0.041, Shining Halo 0.003). Xavian's list meets `boss_spell_tank` with Decree of the Sun below 40% health alone,
  so 0.123 of his deaths are that spell's. ADR 0411's table has the rest.

## Code

- `src/FellowshipSim.Codex.Generators/DefensiveGenerator.cs`, `src/FellowshipSim.Core/Generated/Codex/Defensive/GameDefensives.g.cs`
- `src/FellowshipSim.Core/Domain/IDefensiveEffect.cs`
- `src/FellowshipSim.Core/Engine/ExternalHealing.cs`: `ExternalHealing.MissedBy`, `ExternalHealing.IsActive`
- `src/FellowshipSim.Core/Heroes/Xavian/Abilities/SolarShield.cs`, `src/FellowshipSim.Core/Heroes/Helena/Abilities/ShieldSlam.cs`,
  `src/FellowshipSim.Core/Heroes/Helena/Abilities/HoldTheLine.cs`, `src/FellowshipSim.Core/Heroes/Meiko/Abilities/TwinSoulsBulwark.cs`
- `tests/FellowshipSim.Tests/ExternalHealingTests.cs`
