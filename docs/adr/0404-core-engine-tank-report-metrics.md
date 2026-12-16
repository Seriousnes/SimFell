# 0404. A sim's damage taken has one unmitigated base, its healing is split by target, and a tank's report has a tank section

Status: Accepted. Amended by [0407](0407-core-engine-fellowshiplogs-damage-taken.md): the external healing required leaves the tank section for EHRPS.

## Context

- An avoided hit (miss, dodge or parry) was a hit of 0, and an enemy's `DamageScale` debuff was in the hit's amount
  before `SimulationContext.DealDamageTo`. A tank with more avoidance or with enemy debuffs had a smaller unmitigated
  damage, so the mitigation shares of two tanks had different bases.
- `MeanRawHps` added each absorb's pool applied to heals and overhealing. An absorb's pool loses a hit's share times its
  consumption scaler, and the damage the absorb took counts the whole share, so the pool and the damage absorbed are in
  different units.
- `OverhealShare` was overhealing over heals and overhealing, with no absorbs, and the sim report's own overheal share
  was a second definition over the healing rows.
- In a sim of a hero other than a healer, the other members take no damage (`PartyMember.TakesDamage`). Every heal on
  them was overhealing, and it was in the hero's HPS and overheal share.
- The damage taken table counted blocks among the avoided hits. A blocked hit lands.

## Decision

- **One base.** `IncomingHit.EnemyDamageScale` is the enemy's damage scale in the hit's amount (`DamagePatternRun`).
  `DealDamageTo` takes a scale under 1 as a debuff: the hit's unmitigated amount is its amount over the scale, and the
  difference is `DamageTaken.Debuffed`. A scale over 1 is part of the hit. An avoided hit has its amount over the scale
  in `DamageTaken.Avoided`. `DamageTaken.Unmitigated` and `Mitigated` keep the landed hit's amounts, so the replay's
  comparisons with the log are as before.
- **Mitigation by kind.** Each step of `DealDamageTo` takes its part in the order the steps run: armor
  (`DamageTaken.Armor`), the Avoidance stat (`Avoidance`), the incoming multipliers, the tank share, the school pair, the
  AoE multiplier and `DamageMitigationScale` (`DamageReduction`), and the block (`Blocked`). The parts sum to `Mitigated`
  of the landed hit; another order gives other parts of the same sum. Absorbs are the hit's absorbed part: the hero's
  absorbs, external absorbs and hit reductions.
- **The tally.** `HealthTally.TakenTally` adds `Avoided` and `Debuffed` to its unmitigated and mitigated amounts in the
  hero's damage taken rows and `MeanUnmitigatedDtps`. Every row keeps unmitigated = mitigated + absorbed + amount. The
  party's rows (`PartyDamageTakenReport`) and the target error moments keep the landed base: a log gives an avoided hit
  no unmitigated amount, and the healer sim tests compare the party's rows with the logs.
- **HPS.** `MeanHps` is heals and the damage absorbs took a second. `MeanRawHps` adds the overhealing, and
  `OverhealShare` is overhealing over `MeanRawHps`'s amount. Every term is damage. `HealingByTarget` has the effective
  heals, overhealing and absorbs consumed on the hero and on the other members, each a second, the overheal share of
  each, and the absorb pool applied a second apart. The sim report reads the overheal share from the result alone.
- **Members who take no damage.** A heal, an absorb applied and an absorb consumed on a member with
  `TakesDamage` false is out of `MeanHps`, `MeanRawHps`, `OverhealShare`, the HPS series and the healing rows' amounts.
  The healing rows and `HealingByTarget` show it apart (`Undamaged...`).
- **The tank section.** `TankReport` is in the result of a hero with role tank that took a hit:
  - The self-sustain share: the hero's effective heals on itself and the damage its own absorbs on itself took, over its
    damage taken and absorbed. ADR 0065's sustain share is what is left of a tank's damage taken and absorbed after
    every heal and absorb from players other than the healer, so it compares with 1 less this share: 0.376 for Helena,
    0.239 for Meiko and 0.572 for Xavian over the logs of ADR 0065. Those include other damage dealers' heals. The
    hero's absorbed damage includes external absorbs and hit reductions, and the numerator has the hero's own absorbs
    alone.
  - The mitigation by kind, a second: avoided hits, armor, Avoidance, block, damage reduction, enemy debuffs, absorbs and
    the damage taken, which sum to the unmitigated damage.
  - The effective self-healing a second and its overhealing.
  - The external healing required a second, as `MeanExternalHealingRequired` has it, and over the DTPS.
- The sim report's tank section (`TankSection.vue`) shows it for a result with a `TankReport`. The damage taken table
  has a Blocks column, and its Avoided column counts misses, dodges and parries.
- `SimResult.MarginPercent` floors the external healing required at a share of `MeanUnmitigatedDtps`, so the floor
  includes avoided hits and enemy debuffs.

## Code

- `src/FellowshipSim.Core/Engine/SimulationContext.cs`: `SimulationContext.DealDamageTo`
- `src/FellowshipSim.Core/Domain/DamageTaken.cs`, `src/FellowshipSim.Core/Domain/IncomingHit.cs`
- `src/FellowshipSim.Core/Engine/HealthTally.cs`, `src/FellowshipSim.Core/Engine/HealthRecorder.cs`
- `src/FellowshipSim.Core/Engine/HealingByTarget.cs`, `src/FellowshipSim.Core/Engine/TankReport.cs`,
  `src/FellowshipSim.Core/Engine/MitigationReport.cs`
- `src/FellowshipSim.Reports/client/src/TankSection.vue`, `src/FellowshipSim.Reports/client/src/TakenTable.vue`
- `src/FellowshipSim.Cli/TextSummary.cs`
