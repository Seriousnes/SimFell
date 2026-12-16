# 0403. `incoming_hit.<name>.in` is the time to the damage pattern's next hit of a line, from the hit's warning

Status: Accepted. Amended by [0413](0413-engine-replay-pattern-line-names.md).

## Context

- A tank or healer fight with incoming damage has the damage pattern (`Engine/DamagePatternRun`): a line for each
  `incoming_hit` line of the profile, or for each line of `DamagePatternDefaults`. Each line keeps its next hit as a
  scheduled event, and a line whose phase is not active (a boss line in a trash pull) has no scheduled event.
- A game boss's heavy hit is a cast the player sees before it lands. The default lines name the boss's heavy hits
  `boss_tank_buster_physical` and `boss_tank_buster_magic` (ADRs 0409 and 0413).
- Fellowship has no addons. A player knows of a tank buster from the boss's cast bar, another in-game alert, or prior
  knowledge of the fight. From the boss's `begincast` of the hit's ability to the hit, over the 98 boss tank busters of
  patch 5.2.0 with a `begincast` (ADR 0409): p10 1.00 s, median 1.50 s, p90 2.50 s.
- A Meiko player keeps a Stone Shield charge for a heavy hit and casts it just before the hit: a cast puts up 3 full stones
  and Resonance of Earth, and the stones lose no health for 1.1 s after it (`Heroes/Meiko/NOTES.md`).
- Before this record, an action list read past hits alone (`incoming_damage_<n>s`, `incoming_hits_<n>s`).

## Decision

- `incoming_hit` is a scope of the action-list grammar with one property, `in`. `incoming_hit.<name>.in` is the seconds to
  the earliest scheduled hit of the lines with that name from the hit's warning on, and `PropertyExpression.NeverIn`
  before the warning and with no scheduled hit.
- The warning is `DamagePatternRun.WarningSeconds`, 1.5 s before the hit: the logged median from `begincast` to hit.
- The binder resolves the name to its `TallyName` once (ADR 0395). `DamagePatternRun.NextAt` compares each line's
  `TallyName.Folded` with it, so the name's case has no effect.
- The run puts itself in `SimulationContext.DamagePattern` at construction, in a dungeon fight and a training fight. A
  replay has no run, and the value there is `NeverIn`.
- The bound value is a `BoundIncomingHitCountdown`. Before the warning it is a level, `NeverIn`, with its `Until` at the
  warning's time. From the warning it is a line falling to 0 at the hit, with its `Until` at the hit's time. A decision runs
  as the warning opens and as a comparison on it turns.
- The vocabulary's names of the scope are the default lines' names. The check marks no name of the scope, since a profile's
  `incoming_hit` lines can name any line.

## Consequences

- Meiko's `Default` action list keeps a Stone Shield charge against a boss: `variable.spare_charge` is
  `cooldown.stone_shield.charges>=2|!target.is_boss`, and the tank buster line casts it from the warning on.
- `profiles/winter-reset`, `--dungeon Default`, 250 iterations, 4 threads, Meiko's Stone Shield: 4.233 casts a minute,
  2.710 stones on average and 98.9% uptime with the countdown at any time; 4.072, 2.682 and 99.1% with the warning and the
  charge kept against a boss. Lethal tank busters a fight: 1.236 with the countdown at any time, 1.264 with the warning.
  Over 30 single fights, a Stone Shield cast lands in the 1.5 s before 48 of 80 tank busters with the countdown at any
  time, and before 33 of 71 with the warning.
- Final, with ADRs 0410 to 0413 and the tank lists of the integration (Meiko's Stone Shield in the 1.5 s warning of
  either tank buster or of `boss_spell_tank`), mean of seeds 1, 100001 and 200001: Stone Shield 4.111 casts a minute,
  2.685 stones on average and 99.0% uptime; lethal tank busters a fight 1.292 (Helena 1.163, Xavian 0.557).

## Code

- `src/FellowshipSim.Core/APL/Expressions/PropertyExpression.Names.cs`: `PropertyExpression.Scopes`,
  `PropertyExpression.ScopeDocs`, `PropertyExpression.PropertyDoc`
- `src/FellowshipSim.Core/APL/Expressions/Expressions.cs`: `PropertyExpression.IncomingHitScope`,
  `PropertyExpression.InProperty`
- `src/FellowshipSim.Core/APL/Expressions/BoundExpressions.cs`: `BoundExpression.BindProperty`
- `src/FellowshipSim.Core/APL/Expressions/BoundIncomingHitCountdown.cs`: `BoundIncomingHitCountdown`
- `src/FellowshipSim.Core/APL/AplVocabulary.cs`: `AplVocabulary.IncomingHits`, `AplVocabulary.Classify`
- `src/FellowshipSim.Core/Engine/DamagePatternRun.cs`: `DamagePatternRun.NextAt`, `DamagePatternRun.WarningSeconds`
- `src/FellowshipSim.Core/Engine/SimulationContext.cs`: `SimulationContext.DamagePattern`
- `src/FellowshipSim.UI/Apl/ConditionReference.razor`: the scope's row and its properties' section
- `tests/FellowshipSim.Tests/DamagePatternTests.cs`:
  `Incoming_Hit_In_Is_The_Seconds_To_The_Next_Hit_Of_Its_Lines_From_Its_Warning_On`
