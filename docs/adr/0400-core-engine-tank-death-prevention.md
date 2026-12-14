# 0400. A tank in its own sim gets external healing only to prevent its death

Status: Accepted. Supersedes ADR 0015. Amended by [0407](0407-core-engine-fellowshiplogs-damage-taken.md): `target_error` reads EHRPS; by [0409](0409-core-engine-tank-busters.md); and by [0411](0411-core-engine-lethal-tank-busters-and-missed-defensives.md): a lethal tank buster is rescued, and a death is a missed defensive.

## Context

- A tank's own sim has the tank as its player, and no party member heals it.
- The user's rule: a tank does not die in its own sim. A hit that would kill it is met by enough incoming healing to
  leave it at a random 30% to 70% of its health. A one-shot from a known boss mechanic, a missed defensive, is a death.
  After the death the tank comes back at full health for the rest of the fight. The tank gets no other external
  healing.
- A damage pattern's kinds have a phase (`IncomingHitPhase`), a target (`IncomingHitTarget`) and a calculation preset.
  The auto-attack preset `EnemyPhysicalAutoAttack` has `EffectCalculationFlags.Dodge`; the magical presets have no
  Dodge.
- `tools/measure-external-heals.cs --levels 44-50` measures other players' heals and absorbs on Helena, Meiko and Xavian
  in the whole-fight files of `data/fights`, with the tanks' deaths: 4 in 62 fights at levels 44 to 50.
- The profiles of `profiles/winter-reset` at Eternal 40, `--dungeon Default`, 250 iterations, with the default list of
  ADR 0405 have these one-shots a fight: Helena 1.828 by `tank_buster` and 0.004 by `spell`, Meiko 1.368 and 0.028,
  Xavian 1.636 and 0.140. A fight has about 2.8 tank busters and 7.4 boss spells on the tank.
- The boss's `spell` on the tank in the logs of patch 5.2.0 at levels 30 to 38: the boss's magic hits on the tank alone
  under a base amount of 1,000, 105 landed. Their base amount has a mean of 386.8, a p90 of 584.7 and a highest of
  985.5; the line's is 308 with a spread of 1.63, a highest of 559. Their damage after mitigation before absorbs (the
  absorbed part with a pool left after the hit, else `amount`) over the logged tank's max health, scaled to the damage
  scale of Eternal 40, is at least 1 for 4 of the 105 hits (3.8%). In the sims above 0.05% to 1.9% of the line's hits
  are one-shots after the tank's own absorbs. The line's size, spread and rate are the logs'.

## Decision

- `ExternalHealing` exists in a sim with `incoming_damage=true` of a hero with role tank. A loss of health of at least
  the tank's health (`Health.Lose`) lands the tank at a share of its max health that
  `IOutcomeSource.RollDeathPrevention` rolls, uniform from `LowestLandingShare` (0.30) to `HighestLandingShare` (0.70).
  The heal is that health less the health the hit would have left (the landing health plus the hit's excess).
- A boss mechanic is a kind of the damage pattern with phase Boss, target Tank, no period and no Dodge flag
  (`ExternalHealing.IsBossMechanic`). In the default pattern these are the two `tank_buster` lines, physical and magic
  (ADR 0409), and the boss's `spell` on the tank. Before each hit of a boss mechanic the tank is healed to full health,
  and that heal is external healing (ADR 0409).
  Each pattern hit has its kind (`IncomingHit.Kind`).
- A hit of a boss mechanic whose damage after the tank's mitigation and own absorbs is at least its health is a lethal
  tank buster (ADR 0411). It lands the tank at the rolled share as any other lethal hit, the heal is external healing,
  and the fight counts it by the hit's ability.
- A lethal tank buster is a death when one of the tank's own defensives (ADR 0411) is ready and off at the hit, and the
  hit with that defensive's reduction would have left the tank alive: a one-shot from a missed defensive. The engine's
  death handling runs (the tank's cast stops, its absorbs and its auras other than passive and situational ones end),
  and the death counts with its time, the hit's ability and the defensive. At the same time the tank returns at full
  health (`SimulationContext.Revive` at 1.0), so the rest of the fight still measures it. The return is no heal: it is
  in no healing row, no HPS and no external healing.
- The tank's own effects that keep it from death (`PartyMember.BeforeDeath`) come first. With `deaths=false` every hit
  that would kill the tank, a boss mechanic's one-shot too, lands it at the rolled share.
- External healing required is the death-prevention healing and the heal to full health before each boss mechanic: `MeanExternalHealingRequired` a second and
  `MeanExternalHealingRequiredShare` as a share of the fight's damage taken after mitigation and the tank's own absorbs.
- The tank has no `external_healing_interval` setting.

## Code

- `src/FellowshipSim.Core/Engine/ExternalHealing.cs`: the landing shares, `IsBossMechanic`, the one-shot test, the
  return at full health and the `Prevented` event
- `src/FellowshipSim.Core/Engine/SimulationContext.cs`: `DealDamageTo` gives `ExternalHealing` each hit's kind
- `src/FellowshipSim.Core/Domain/Health.cs`: `Health.Lose`
- `src/FellowshipSim.Core/Engine/Outcomes.cs`: `IOutcomeSource.RollDeathPrevention`
- `src/FellowshipSim.Core/Domain/IncomingHit.cs`, `src/FellowshipSim.Core/Engine/DamagePatternRun.cs`: `IncomingHit.Kind`
- `src/FellowshipSim.Core/Engine/HealthRecorder.cs`, `src/FellowshipSim.Core/Engine/HealthTally.cs`: the external
  healing of a fight
- `tools/measure-external-heals.cs`: the logs' heals, absorbs and deaths on tanks
