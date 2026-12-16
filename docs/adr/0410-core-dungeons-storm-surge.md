# 0410. Storm Surge: a lightning storm, Static Charge and Lightning Strike

Status: Accepted

## Context

Game data, build 27271866:

- Dungeon affix 34, Storm Surge: "Once every 60 seconds, trigger a lightning storm which causes lightning to strike
  within a 800 radius of each player for 4 seconds. Spawns every .25sec, and strikes after 2sec. Players gain 5 stacks
  of [Static Charge] over the duration of this effect. [...] Being struck by lightning removes [Static Charge] and
  deals high damage. [Static Charge] causes players to randomly Chain Lightning enemies in combat within melee range
  [...] The buff has a 6sec duration and drops 1 stack each time." The affix applies effects 756 and 3374 and grants
  ability 2389.
- Ability 2389, Lightning Strike: duration 4 (row `StormSurge.Duration`), `ActivationMinTimer` 50, `ActivationMaxTimer`
  70, `SpawnPeriod` 0.25, `Lightning.ActivationDelay` 2, `Buff.MaxStacks` 5, `Buff.Duration` 6. It grants ability 2390,
  the owner of its `Buff.*` rows.
- Ability 2390, Static Charge: `DamageCoefficient` 1.5, `StackDamageBonusCoefficient` 0.1, `MaxTargetsPerTick` 5,
  `TargetScalingThreshold` 3, `DamageRadius` 500, scaling off `PrimaryAttribute` and Expertise.
- Effect 3374, Static Charge: 6 s, period 2 s, 5 stacks, `RemoveSingleStackAndRefreshDuration`,
  `ResetOnSuccessfulApplication` for its period. It grants ability 2390. Effect 3373 has the same name and is the damage
  of ability 2390.
- Effect 756 is the damage of Warlord Brogg's Charged Bolt: `IntellectCoefficient` 4.41, spread 0.2, preset
  `EnemyMagicalFiller` (no avoidance, no crit). Warlord Brogg has `INTELLECT` 120. The game data names no Intellect of
  the Environment actor.

Logs: 8 whole-fight files of patch 5.2.0 with affix 34 in their `dungeonstart` event (3q9Za4BWJmVLgHy1 fight 13,
9AgDxtjRBfrQLmh4 fight 48, gpTJ8RD14XyaQ2Hk fight 19, zyVWqf3r9h2PXFZw fight 15, dTv63fPMLYhm4n8J fight 8 as players 1
and 86, gaLC2c3qKvhAxBtp fight 2, hxZfy4mp81XrqGQY fight 1), levels 5 to 39, 71 storms and 161 member-storms:

- The Environment (actor -1) applies Static Charge (1003374) to every player. Storms are 50.5 s to 70 s apart in 54
  of 63 gaps. The two players of dTv63fPMLYhm4n8J fight 8 count that fight's storms twice. The gaps measured in combat time go down to 40.5 s, so the timer runs out of combat too. 10 of the 71
  storms come in boss combat, and the gaps before them are 67 s to 94 s.
- A storm gives a stack every 0.802 s (265 steps, 0.796 s to 0.806 s), 5 stacks.
- Static Charge loses one stack 6.010 s after its last change (463 losses, 6.004 s to 6.020 s). Its first damage
  comes 2.000 s after the last stack gained, then every 2.003 s, 3 ticks for each stack: a storm with no strike has 15
  ticks.
- A tick damages up to 5 enemies (636 of 1,336 ticks hit 5). Its damage is logged under ability 2390.
- In exact replay, on ticks of 3 enemies or fewer, a hit's amount over the engine's base of coefficient 1.5 is 1.08,
  1.14, 1.22, 1.27 and 1.32 at 1 to 5 stacks (Meiko, hxZfy4mp81XrqGQY fight 1). (1.5 + 0.1 × stacks) / 1.5 is 1.07,
  1.13, 1.20, 1.27 and 1.33. The medians of Meiko and Gunde in dTv63fPMLYhm4n8J fight 8 and Gunde in gaLC2c3qKvhAxBtp
  fight 2 are within 0.08 of it. A multiplier of 1 + 0.1 × stacks is 1.5 at 5 stacks.
- The amounts of ticks of 4 and 5 enemies fit a falloff of sqrt(3 / N), with N the enemies near the player.
- Lightning Strike (2389) hits players from the Environment. A hit's unmitigated amount over the level's damage
  multiplier is 476.5 to 580.2 (89 hits): 4.41 × 120 = 529.2, ±10%. The logs have hit types 1 and 10 (immune) alone.
- A strike removes all of the player's Static Charge. Later stacks of the same storm apply again from 1.
- Strikes come 1.23 s to 5.21 s after the first stack, 0.25 s apart: 17 spawns, each striking 2 s after it. 51 of 161
  member-storms have a strike. The first strike is at the first spawn in 22 of them, at a later spawn in 29 of 1,933
  later spawns, and a member already struck is struck again at 38 of 643 later spawns.

## Decision

- `DungeonAffixGenerator` writes, for an affix with one granted ability, that ability's `AffixAbilityDuration`, and for
  each ability the granted ability grants and names as the owner of a tuning row: its `<Name>AbilityId`, its tuning
  values under `<Name>`, and the `<Name>EffectId`, `<Name>Duration`, `<Name>Period` and `<Name>MaxStacks` of the affix
  effect granting it. `StormSurge`'s generated half has Static Charge's ability 2390 and effect 3374. No other generated
  file changes.
- A `ModifierTimer` with no pause starts a storm every `ActivationMinTimer` to `ActivationMaxTimer` seconds of the run,
  with the timer's boss window (ADR 0127).
- A storm gives every living party member a stack of `StormSurge.StaticCharge` every `StackSeconds`
  (`AffixAbilityDuration / BuffMaxStacks`), `BuffMaxStacks` stacks. The aura lasts `StaticChargeDuration` and loses one
  stack each time it runs out (`ExpiryRemovesOneStack`).
- `ApplyToHero` binds the hero's Static Charge: each stack gained starts the period again, and every
  `StaticChargePeriod` seconds of the aura the hero's hit, logged as 2390, strikes up to `StaticChargeMaxTargetsPerTick`
  enemies in combat. Its coefficient is `StaticChargeDamageCoefficient` plus `StaticChargeStackDamageBonusCoefficient`
  per stack, and its damage is multiplied by sqrt(`StaticChargeTargetScalingThreshold` / N) for N above the threshold.
  N is the enemies hit when fewer than the maximum are hit, and every enemy in combat otherwise. `Begin` binds
  it for one fight and the run's end unbinds it, since a worker's hero fights every iteration. The replay binds it
  through `ApplyToHero` with the logged affixes.
- Each of the `LightningSpawns` spawns, `SpawnPeriod` apart, strikes `LightningActivationDelay` seconds later. It strikes
  a member with share `FirstSpawnStrikeShare` (22 / 161) at the first spawn, `LaterSpawnStrikeShare` (29 / 1,933) at a
  later one, and `RepeatStrikeShare` (38 / 643) once the member is struck in the storm. A strike removes the member's
  Static Charge.
- In a fight with incoming damage, a strike is a hit from an Environment enemy: effect 756's coefficient on Warlord
  Brogg's `INTELLECT`, with the level's damage multiplier, the party's enemy primary stat and the hit's spread, of
  ability 2389 and preset `EnemyMagicalFiller`. The Environment is no enemy of the fight.
- The run's end removes Static Charge from the party.
- `PartyBuffs.All` has Static Charge, so a replay applies the logged 1003374 stacks and the hero's Static Charge hits
  in the replay. In exact replay Static Charge matches all 674 logged hits of Meiko's two fights at 96.8% of the logged
  damage, and all 698 of Gunde's two at 94.9%. A replay counts every enemy in combat in the falloff's N, and the
  log's N is the enemies near the player; no measure here separates that from the rest of the gap.
- `PatternReader` reads incoming hits of creatures alone, so the default damage pattern has no Lightning Strike, and
  `WholeFight.ToDungeonFight` has no Storm Surge actor to leave out.

## Code

- `src/FellowshipSim.Core/Dungeons/Affixes/StormSurge.cs`: `StormSurge.Begin`, `StormSurge.ApplyToHero`,
  `StormSurge.StaticCharge`, `StormSurge.Strike`, `StormSurge.StaticChargeTicks`, `StormSurge.Discharge`
- `src/FellowshipSim.Codex.Generators/DungeonAffixGenerator.cs`: `DungeonAffixGenerator.OwnedAbilities`
- `src/FellowshipSim.Engine/Replay/PartyBuffs.cs`: `PartyBuffs.All`
