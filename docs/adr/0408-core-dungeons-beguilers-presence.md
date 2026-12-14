# 0408. Beguiler's Presence: illusions with Befuddle and Mirror Image, Warped Senses and Clear Minded

Status: Accepted

## Context

Game data, build 27271866:

- Dungeon affix 33, Beguiler's Presence: "Four Illusory Enemies appear in the level. They take the form of normal
  enemies in the area [...] These Illusions will warp the senses of heroes in combat lowering their dodge, block, parry,
  and critical strike. They will also attempt to create a Mirror Image of another enemy that offers no Kill Score.
  Killing these illusions grants [Clear Minded] players 10% of each Secondary Stat for 90sec." The affix applies effects
  3375 and 3376 and grants no ability. No creature record is the illusion.
- Effect 3376: MaxHealth `Multiplicitive` 0.5, tuning `MaxNumOfEnemies` 4.
- Effect 3375, Clear Minded: Haste, Expertise, CritChance and Spirit `Additive` 0.1 each, 90 s, 1 stack (row
  `IllusoryEnemies.PlayerBuff.Duration`).
- Ability 2392, Befuddle: 2 s cast, radius 1500, applies effect 3378 (rows `IllusoryEnemies.Ability.CastedAoePulse.*`).
- Effect 3378, Warped Senses: 15 s, `AggregateBySource`, no stack limit. DodgeChance `MultiplyCompound` 0.95, and
  BlockChance, ParryChance and CritChance `Multiplicitive` 0.95, each per stack.
- Ability 2391, Mirror Image: 4 s cast, range 1500, `MinCooldown` 4 and `MaxCooldown` 6 (rows
  `IllusoryEnemies.Ability.CastedCopyEnemy.*`), applies effect 3377 (Mirror Image, infinite, no modifier).

Abilities 2391 and 2392 reach the affix through their constants table, `IllusoryEnemies`, which is the table of effect
3375's duration row.

Logs: 10 whole-fight files of patch 5.2.0 with affix 33 in their `dungeonstart` event (NhHDGB34KbyrxZzm fight 12,
Nxz1Wynf7wFgDZYb fight 40, tXRH14pmTMJLcbdg fight 29, wVdgQmkMJq49X8Dp fight 132, 7YphBQkMd3KW4FxA fight 13,
9AgDxtjRBfrQLmh4 fight 35, KwqQ1WhLcH4FPAZ6 fight 24, wFLN9zGBX7mkCRbJ fights 10 and 13, ZyYj3NDb4pa7GhwQ fight 9), 25
illusions:

- An illusion is an actor of an ordinary creature (Vile Executioner, Bully Basher, Facestabber, Hollowed Corsair...)
  with 0.500 of that creature's maximum health in each of the 25.
- 2 or 3 illusions cast in each run: 25 of the 40 the 10 runs have. Each comes in a trash pull and casts from its
  first event.
- An illusion lives a median 14.6 s from its first cast to its death (8.1 s to 42.1 s).
- An illusion casts Mirror Image when the ability is ready and Befuddle otherwise. Mirror Image is ready 4 to 6 s after
  the illusion's first cast and after each completed Mirror Image. The next cast begins 1.0 s after a completed cast
  (1.0 s to 1.1 s in 31 of 33 gaps) and 4.0 s after an interrupt (median of 42 gaps).
- Befuddle: 61 casts begun, 24 completed, 24 interrupted a median 1.2 s after the begin, 7 stopped with no interrupt
  event, 6 cut by the illusion's death. Mirror Image: 46 begun, 10 completed, 25 interrupted a median 1.9 s after the
  begin, 11 cut by the death.
- Each completed Befuddle gives every player a stack of Warped Senses (log ID 1003378) for 15.025 s (median of 53
  removals), refreshed by the next. One illusion gives up to 4 stacks. Warped Senses covers a median 4.9% of a player's
  run (25 players).
- A completed Mirror Image adds an enemy of its target's creature at that creature's full maximum health
  (9AgDxtjRBfrQLmh4 fight 35: Lost Soul 163.4 at 192.62 s, 34 ms after the cast). The copy leaves with no death event
  at the illusion's death.
- The Environment gives Clear Minded (1003375) to every player at an illusion's death, 30 ms after it. Clear Minded
  covers a median 32.8% of a player's run (41 players).

## Decision

- `DungeonAffixGenerator` writes, for an affix with no granted ability, the abilities of the constants tables of the
  affix's effects that no creature's ability has: each ability's `<Name>AbilityId`, `<Name>CastTime`, its effects and
  its tuning values, and the tuning values of the affix's own effects. `BeguilersPresence`'s generated half has
  Befuddle, Mirror Image, Warped Senses, Clear Minded and `Constants.MaxHealthMultiplier` and `MaxNumOfEnemies`.
- `BeguilersPresence.WarpedSenses` has the four modifiers of effect 3378 with no stack limit: dodge `More`, and block,
  parry and crit `Increased`, so each stack multiplies dodge by 0.95 and takes 0.05 from the multiplier of the other
  three. `Hero.CritChance` folds the CritChance modifiers over the hero's crit chance, so a multiplier scales it.
- `BeguilersPresence.ClearMinded` adds the four secondary stats of effect 3375.
- Each of the `MaxNumOfEnemies` illusions is engaged with share `IllusionEngagedShare` (25 / 40), each in a different
  trash combat of the run, drawn uniformly. At that combat's start an illusion enters as an enemy of the name of one
  of the combat's non-boss enemies, with `Constants.MaxHealthMultiplier` of its health and that enemy's Spirit Points,
  and dies `IllusionSeconds` (14.6) later.
- The illusion casts Mirror Image when it is ready and Befuddle otherwise, `CastGapSeconds` after a completed cast and
  `StoppedRecastSeconds` after a stopped one. Mirror Image is ready `MirrorImageMinCooldown` to
  `MirrorImageMaxCooldown` seconds after the illusion enters and after each completed Mirror Image, drawn uniformly.
- The party stops a Befuddle with share `BefuddleStopShare` (31 / 55) after `BefuddleStopSeconds` (1.2), and a Mirror
  Image with share `MirrorImageStopShare` (25 / 35) after `MirrorImageStopSeconds` (1.9). The hero's interrupt stops a
  cast too.
- A completed Befuddle gives every living party member a stack of Warped Senses. A completed Mirror Image adds an enemy
  of the name and health of another non-boss enemy in combat, with 0 Spirit Points, until the illusion's death.
- An illusion's death removes its copies and gives every living party member Clear Minded. The run's end removes
  Warped Senses and Clear Minded from the party.
- `WholeFight.ToDungeonFight` leaves out the enemy contacts and deaths of each actor instance that begins or casts
  Befuddle or Mirror Image, so a dungeon imported from a whole-fight file has no logged illusion, and the affix adds its own.
- `PartyBuffs.All` has Warped Senses and Clear Minded, so a replay applies the logged 1003378 and 1003375 with their
  modifiers.

## Code

- `src/FellowshipSim.Core/Dungeons/Affixes/BeguilersPresence.cs`: `BeguilersPresence.Begin`,
  `BeguilersPresence.WarpedSenses`, `BeguilersPresence.ClearMinded`, `BeguilersPresence.Illusion`
- `src/FellowshipSim.Codex.Generators/DungeonAffixGenerator.cs`: `DungeonAffixGenerator.TabledAbilities`
- `src/FellowshipSim.Core/Domain/Hero.cs`: `Hero.CritChance`
- `src/FellowshipSim.Engine/Replay/WholeFight.cs`: `WholeFight.ToDungeonFight`
- `src/FellowshipSim.Engine/Replay/PartyBuffs.cs`: `PartyBuffs.All`
