# 0398. A sim's party composition scales enemies and heroes by its role counts

Status: Accepted

## Context

- The game's dungeon modifier `HolyTrinityNerf` scales a party of 4 heroes by its role counts. Its ability is
  `GA_DungeonModifier_HolyTrinityNerf` (export ability 2260). Its values are the `partyScaling.holyTrinityNerf` rows of
  the Codex export's `settings.json`, generated as `PartyScaling`.
- `AddRoleToCount` counts each hero once by role. `ApplyAppropriateBuff` passes one count as the level (0 to 4) of each
  table:
  - enemy max health (effect 3196), by tank count, keeping each enemy's health percentage;
  - enemy Strength, Agility and Intellect (effect 3197), by DPS count;
  - the heroes' `DamageScale` (effect 3198), by healer count;
  - the heroes' `IncomingHealMultiplier`, `IncomingAbsorptionMultiplier` and `LifeSteal` (effect 3199), by healer count.
- With no tank, each hero has effect 3203: `PhysicalIncomingDamageMultiplier`, `MagicalIncomingDamageMultiplier` and
  `AoeIncomingDamageMultiplier`, each linear in the dungeon difficulty from its value at difficulty 1 to its value at
  difficulty 19 (`InterpolateBasedOnDungeonDifficulty`), and held at the end value outside that range.
- With 3 or 4 healers, each enemy has effect 3200, and on each health change effect 3201:
  `IncomingDamageMultiplier × (1 + (1 − health / max health) × amp)`, with amp the `NoDpsBonus` level of the healer count
  (0.4 at 3 healers, 1 at 4).
- 1 tank, 1 healer and 2 DPS heroes is the one party at 1.0 on every table. The group finder's indicator names it
  "Holy Trinity Composition" (`UW_HolyTrinityIndicator`).
- A party has 4 heroes. A dead hero still counts.

## Decision

- **The composition.** `PartyComposition` (Core) has a party's tank, healer and DPS counts. `FightOptions.Composition`
  is the fight's; `PartyComposition.Default` is 1/1/2, and a sim with it has no composition aura or factor.
- **The setting.** `party_composition=default` or `party_composition=<tanks>/<healers>/<dps>` is the roles of the 3
  members besides the hero (`PartyCompositionLine`), adding up to 3. `SimSettings.CompositionFor` adds the hero's role.
  A profile with `party_member` lines has the composition of their roles, and a `party_composition` line that differs
  from them is a problem of its line. A profile's `party_member` lines are exactly 3 (`PartyMemberLine.Members`), and so
  is a fight import's party.
- **The members.** With incoming damage and no `party_member` line, `StandardParty.For` fills each role's count with
  its standard heroes first (Helena; Vigour; Elarion and Mara), then the role's other hero records in game data order,
  never the simulated hero. A role with more members than heroes repeats them, named `<hero> 2`.
- **The effects.** `SimulationContext.UseComposition` runs at each fight's start:
  - every party member, the hero included, has the auras of effects 3198 and 3199 (the hero's damage, the healing and
    absorbs each member takes), and with no tank the aura of effect 3203 at the fight's difficulty (the dungeon's, or
    `enemy_difficulty` on training dummies);
  - each dungeon enemy's max health is times the tank count's level;
  - each damage pattern hit is times the DPS count's enemy primary stat level, since an enemy hit's damage is its
    coefficient times its primary stat;
  - the hero's damage to an enemy is times `PartyComposition.EnemyDamageTakenFactor` with the healer count's amp.
- **The Sim page.** The **Party composition** card on the **Modes** tab, for every hero, has **Default** and **Custom**,
  and Custom has a number of tanks, healers and DPS heroes besides the hero. With `party_member` lines the card shows
  their composition. The **Party** card has 3 member rows.

## Consequences

- A DPS sim on training dummies changes with the composition: the hero's damage by healer count, and the amp with 3 or
  4 healers on dummies whose health follows time.
- Effect 3203's area multiplier applies to every damage pattern hit with the area flag.
- A replay reads its party's damage, healing and enemy health from the log, so a replay adds no composition effect.
