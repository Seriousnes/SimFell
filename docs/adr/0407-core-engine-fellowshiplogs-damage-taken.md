# 0407. A sim's damage taken has FellowshipLogs' figures: DTPS, Mitigated %, EHRPS and Active %

Status: Accepted. Amends [0404](0404-core-engine-tank-report-metrics.md).

## Context

- A tank sim's headline figure was the death-prevention healing a second (ADR 0400), and its DTPS was the health the
  hero lost a second. FellowshipLogs (FL) has neither figure. A tank's sim and a tank's log were not comparable.
- FL's Damage Taken pane and its EHR view are reproduced to the unit for the four players of report
  `3q9Za4BWJmVLgHy1` fight 16 (814.703 s) from the fight's events and FL's GraphQL `table` of data type `DamageTaken`
  (view option 130 for EHR). The definitions:
  - Normal (`totalReduced`) is the sum of `amount` over every damage event to the player, its own damage among it.
  - Blocked or Staggered (`blocked`) is the sum of the `absorbed` events of Aura of Deferred Fate (1002739) and Aura of
    Solace (1002666) joined to a hit.
  - The total is the sum of `amount` and the `absorbed` field, less Blocked or Staggered. Absorbed is the total less
    Normal. DTPS is the total over the fight's seconds.
  - The mitigated amount M is the sum of the `mitigated` field over damage from others, and Blocked or Staggered, less
    the `amount` and `absorbed` of the player's own damage. A missed, dodged or parried hit has `mitigated` 0. Mitigated
    % is M over M and the view's total.
  - EHR is, per hit, its `amount` and the absorbs of other players joined to it, staggered shares out, less the
    deduction. EHRPS is EHR over the fight's seconds, and its Mitigated % is M over M and EHR.
  - The deduction has a pool of unhealed damage. Each hit's `amount` adds to the pool, the player's own damage among
    it; absorbed damage adds nothing. Each heal on the player, from any source, uses the smaller of its effective amount
    and the pool, and the pool loses that use. The use of a heal from the player itself is the deduction. A heal event
    that leaves the player at full health empties the pool, an overheal alone among them, and so do a death and a
    resurrection. An absorb takes nothing from the pool. This rule gives FL's deduction exactly for 16 players over 4
    fights; for Wasort in fight 16 it is 137,504 of his 195,314 effective heals on himself. FL's EHR by ability takes
    each heal's use from the newest unhealed hits first.
  - Active time is the sum of the gaps of 10 seconds or less between the distinct timestamps of damage events to the
    player. Every threshold from 9.80 s to 10.30 s fits all eight players' figures.

## Decision

- **The tallies.** `DamageTaken` has `Staggered`, Deferred Fate's share of the hit, and `OthersAbsorbed`, the damage
  that absorbs of a caster other than the member and external absorbs took. Each is part of `Absorbed`, so
  unmitigated = mitigated + absorbed + amount holds as before. Deferred Fate records its share on the member as its
  `HitReductions` handler runs, so the handlers' order is as before. A Deferred Fate tick is the member's own damage
  (`PartyMember.SelfDamageTaken`): its absorbed part and the health it takes. The hero's tally has these, and the
  seconds of active time over the hero's hits, avoided hits and own damage.
- **The figures.** `SimResult.Dtps` is a `DtpsReport` from `DtpsReport.Of`: DTPS, Normal, Absorbed (the staggered share
  out), Blocked or Staggered, M, Mitigated %, EHRPS, EHRPS's Mitigated %, Active %, others' absorbs and the deduction
  (`SelfHealingDeducted`), each a second, and the standard deviation of the fights' EHRPS. `UnhealedDamagePool` is the
  deduction's pool. `HealthRecorder` adds each hit's and each Deferred Fate tick's health lost to it, pays it with each
  heal on the hero and each death-prevention heal, and empties it at full health, at a death and at a revive. Normal is the health lost
  to hits and to the hero's own damage; M is the landed hits' mitigated amount and the staggered share, less the hero's
  own damage. Avoided hits and enemy debuffs are outside M, as FL has them.
- **Names.** `MeanDtps` keeps its value, the health lost to hits, and the report, the command line and the app show it
  as Normal. `MeanExternalHealingRequired` keeps its value, the death-prevention healing a second, and they show it
  under that name. EHRPS takes the place of external healing required in every view of a tank: the summary's main
  tile, the run comparison's column, the saved sims' list and the command line.
- **EHRPS and the death-prevention heals.** A tank sim has no other player's absorb. The hero's missing health is never
  more than the pool: the pool holds every health loss since the hero was last at full health or dead, less the heals
  since. Each own effective heal is therefore deducted whole, and a fight's EHR is its health lost less the tank's own
  effective heals. The three tank profiles' EHRPS is the same to the unit under the pool rule as under the
  deduction of every own heal. Its health over the fight changes by its own heals, the death-prevention heals
  and the refills to full health after a counted death, less the health lost. A killing hit's amount counts whole, so
  the hit's overkill is in the health lost. A fight's EHR is therefore its death-prevention heals, its refills after a
  counted death, the overkill of the hits that caused those deaths, and the health it ended the fight below its start
  (`FellowshipLogsDtpsTests` checks a fight with death-prevention heals and no death). The three tank profiles at 200 fights have EHRPS 4,149 (Helena), 2,246 (Meiko) and 2,128
  (Xavian) against death-prevention healing of 3,707, 1,945 and 1,804 a second.
- **The margin.** A tank's `target_error`, `SimResult.MarginPercent` and the report's margin read EHRPS: 1.96 standard
  errors of the fights' EHRPS over the larger of its mean and 1% of `MeanUnmitigatedDtps` (`TargetErrorMoments`). This
  amends ADR 0400's target error.
- **The multi-profile report.** A tank's row has DTPS, Mitigated % and EHRPS (`SimProfileReportRow`), as columns of the
  page's table and the command line's table. The DTPS bars are FL's DTPS, and a bar's tooltip has its split.
- **The tank section.** `TankSection.vue` has DTPS with Normal, Absorbed and Blocked or Staggered, Mitigated %, EHRPS
  with its Mitigated %, and Active %, then the incoming damage as shares of M and DTPS: prevented (M), absorbed by the
  hero's own absorbs and hit reductions, self-healed and EHR. The four sum to M and DTPS.
- **Aura of Solace.** Codex ability 1917 transfers 10% of the damage nearby allies take to Xavian (effect 2666, role
  `TransferedDamage`).
- **The check.** `FellowshipLogsDtpsTests` gives `DtpsReport.Of` Wasort's totals in that fight and checks FL's DTPS
  9,651.9, Absorbed 5,751,657, Mitigated % 83.56%, EHRPS 4,789.8 with the deduction 137,504, its Mitigated % 91.10%
  and Active % 89.44%. A synthetic sequence checks the pool: a heal's use up to the pool, a heal from another source,
  the empty pool at full health and after a death.

## Code

- `src/FellowshipSim.Core/Engine/DtpsReport.cs`, `src/FellowshipSim.Core/Engine/DtpsTotals.cs`,
  `src/FellowshipSim.Core/Engine/UnhealedDamagePool.cs`
- `src/FellowshipSim.Core/Engine/HealthTally.cs`, `src/FellowshipSim.Core/Engine/HealthRecorder.cs`
- `src/FellowshipSim.Core/Domain/DamageTaken.cs`, `src/FellowshipSim.Core/Domain/PartyMember.cs`,
  `src/FellowshipSim.Core/Engine/SimulationContext.cs`: `SimulationContext.DealDamageTo`
- `src/FellowshipSim.Core/Heroes/Aeona/DeferredFate.cs`
- `src/FellowshipSim.Engine/SimResult.cs`, `src/FellowshipSim.Engine/SimProfileReportRow.cs`
- `src/FellowshipSim.Reports/SimProfileReportWriter.cs`, `src/FellowshipSim.Reports/SimReportData.cs`,
  `src/FellowshipSim.Reports/client/src/TankSection.vue`, `src/FellowshipSim.Reports/client/src/SummaryTiles.vue`
- `src/FellowshipSim.Cli/TextSummary.cs`, `src/FellowshipSim.UI/Jobs/RunsResult.razor`,
  `src/FellowshipSim.UI/Services/SavedSimSummary.cs`
