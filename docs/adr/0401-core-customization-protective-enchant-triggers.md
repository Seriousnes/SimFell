# 0401. A protective enchant's trigger ability for each hero comes from its description in the game data

Status: Accepted

## Context

- A protective enchant record has one description for each hero (`descriptionsByHero`). Each description names the
  hero's trigger ability in an `<rt.absorb>` tag: "Your `<rt.absorb>`Solar Shield`</>` grants you +130% movement speed
  and +12% damage reduction for 8 seconds." No other field of the export has the trigger.
- The triggers of one hero differ by enchant. Xavian's The Stag trigger is Solar Shield (ability 1848), and his The
  Dragon and The Viper trigger is Shining Halo (1859). Sylvie's The Viper trigger is Life Petal, and her The Dragon
  trigger is Hidden Trail.
- An ability name can have several records of one hero: Stone Shield is 1121 and 1122. The record with a `category` is
  the cast.
- The Stag has effect 2862 for a tank (IncomingDamageMultiplier 0.88 MultiplyCompound, 8 s) and effect 2863 for the
  other heroes (0.8, no duration). The descriptions name the tank's form "for 8 seconds" and the other form "while X is
  active". Helena's 1002862 events match her Shields Up casts with `duration` 8000 (JQ31WV9rwXykTxRh fight 8, player 2:
  24 `applybuff` and 169 `refreshbuff` at 193 casts), and Xavian's match his Solar Shield casts (3q9Za4BWJmVLgHy1
  fight 9, player 1: 402 events at 402 casts).
- The Wolf's and The Dune's buffs were only `LoggedSituationalAuras`, so a sim never applied them (ADR 0115 for The
  Dune). The Dune's effect 2855 has `valueByHero` 0.4 for Rime, Ardeos, Gunde and Tariq, the
  `AddditionalMagicReduction` row of Elarion and Mara, and `TheDune.MultiplierOf` had no row for them.
- The Tower's descriptions add 4 s to Frost Ward and Reckless Abandon as to Shadow Ward.

## Decision

- **The table.** `AugmentationGenerator` reads each protective enchant's `descriptionsByHero`, takes the first
  `<rt.absorb>` name of each description, and resolves it to the ability record of that hero with that name, the record
  with a `category` first, then the lowest ID. The enchant's generated half has `TriggerAbilityIdOf(int heroId)`, the
  hero's trigger ability ID, `null` for a hero with no description. A name with no ability record of its hero is warning
  CODEX059 (The Dune's "Sweeping Strike: Blood Rally" for Helena).
- **The Stag.** For a hero whose record's role is Tank, each completed cast of the trigger applies `TheStag.TankBuff`
  (effect 2862, 8 s). For another hero, `TriggerAuraWatch` applies `TheStag.Buff` (effect 2863) while an aura declared
  on the trigger's ability class is on the hero or on a party member, and removes it when the last one goes.
- **The Dragon and The Viper** take their trigger from the table in place of `Hero.PerkRow`, so they work for every
  hero. The Dragon's share of maximum health is ability 2074's tuning: `Tanks.MaxHealthPercentage` 0.06 for Helena and
  Meiko, `Lisa.MaxHealthPercentage` 0.06 for 8 s for Aeona, `VigorMosse.MaxHealthPercentage` 0.1 for Vigour and Sylvie,
  and `DPS.MaxHealthPercentage` 0.1 for the others, Xavian among them.
- **The Wolf.** Each completed cast of the trigger heals the hero for the tier's share of maximum health (effect 2856:
  0.3, 0.25, 0.2 or 0.15) and applies the Wolf's Guile (effect 2857, 12 s).
- **The Dune** applies its buff through `TriggerAuraWatch` where the trigger's class declares an aura, in place of ADR
  0115's log-only aura. For a hero whose trigger has no such class, the buff stays a `LoggedSituationalAuras` entry. Rime,
  Ardeos, Gunde and Tariq have the 0.6 row.
- **The Tower** adds `TheTower.IncreasedDurationInSeconds` (4) to `FrostWard.BonusDurationSeconds` and
  `RecklessAbandon.BonusDurationSeconds`, as to Shadow Ward's.
- `TriggerAuraWatch` follows the party members' auras from the trigger's first cast of a fight, since a sim makes the
  party after `Hero.BeginFight`.
- Each buff is a static or registered `AuraDef`, so exact replay keeps it in `ModeledAuras` and syncs it to the log.
