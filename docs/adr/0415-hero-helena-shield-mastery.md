# 0415. Shield Mastery reduces Shield Throw's and Shields Up's cooldowns by a share of their full cooldowns from the damage Toughness mitigates

Status: Accepted

## Context

- Shield Mastery (talent 208): "The cooldown of your Shields Up and Shield Throw abilities are reduced relative to the
  amount of damage you mitigate with Toughness."
- Blueprint and binary reads, build 27319798: `ReduceToughness(EventData, Blocked)` in
  `GA_Warmaster_ToughnessMonitor` (export ability 970), under the talent tag
  `Talents.Warmaster.Toughness.BouncyProjectileDefenceBuffCooldownReduction`, runs on each `Event.Incoming.Damage` and
  `Event.Incoming.Damage.CriticalHit`:
  - H = `-HealthChangedInfo.TotalHealthChange`, the hit's health damage plus its absorbed part after Toughness's
    reduction. A hit the absorbs take whole still sends the damage event and counts its absorbed amount. A hook's hit
    reduction (stagger, redirect) is not in H. A crit runs it once, and an effect tagged `EffectLogic.NoLogging` sends no
    event.
  - DR = `BPL_Warmaster.ToughnessToDamageReductionCalc(Toughness, MaxToughness)`: 0.05, 0.15, 0.25 and 0.35 from 0.001,
    0.25, 0.5 and 0.75 of the maximum, and 0 below 0.001. The function has no term of
    `Talents.Warmaster.Toughness.IncreasedDamageReduction` (Front Line Defender).
  - Mitigated = H × DR / (1 − DR), and Toughness drops by it.
  - ReductionFactor = Mitigated / MaxToughness × 0.1 (row
    `Warmaster.Toughness.Talent.BouncyProjectileDefensiveBuffCooldownReduction.Factor`).
  - For Shield Throw (985) and Shields Up (984): `ReduceCooldownForAbility(GetCooldownTimeForAbility(ability) ×
    ReductionFactor)`. `GetCooldownTimeForAbility` is the full cooldown with Cooldown Reduction applied.
  - No cap, no internal cooldown and no accumulator.
  - `ReduceCooldownForAbility` on an ability not on cooldown does nothing and stores nothing. On Shields Up, a reduction
    of at least the recharging charge's time left restores floor(L / D) + 1 charges for a leftover L and a recharge D;
    the next recharging charge restarts at D less the rest of the leftover, and the leftover is lost only when no charge
    is still recharging. On Shield Throw the leftover is lost.
  - Gates: a Block gives nothing, `EffectType.StaggerDamage` and `EffectType.Environmental` give nothing,
    `TotalHealthChange` is below 0, and `CustomGrantedTags.Warmaster.NoResourceLossSelfBuffActive` sets Mitigated to 0.
  - Effects 1254 (Iron Wall), 2229 (Empowered Shield Slam: Barrier) and 2475 (Shields Up's 1.1 s protection) are the
    tag's only grantors (`grantedTags`, entities.jsonl v27319798).
  - `ToughnessTalentBouncyProjectileDefensiveBuffCooldownReductionPassiveAddedBlockChance` 0.1 is no part of the talent:
    its one reader is the effect of a talent "Guarded Veteran (old)" outside the build's talent slots, and the export
    gives the row to talent 208 by mistake.
- The codex has Shield Throw's cooldown duration scaling with Cooldown Reduction and Haste, and Shields Up's with
  Cooldown Reduction alone. Haste is Shields Up's recharge rate.
- `Helena.ToughnessTierThresholds` and `Helena.ToughnessTierReductions` are Second Wind's `LowerThresholdLevel1` to `4`
  (0.001, 0.25, 0.5, 0.75) and `PhysicalDamageReductionLevel1` to `4` (0.05, 0.15, 0.25, 0.35): the function's table.
  `Helena.ToughnessReductionBonus` holds Front Line Defender's 0.05 apart from it.
- The engine's incoming hits carry no effect type. Aeona's Stagger ticks are `PartyMember.TakeSelfDamage` and raise no
  `Hero.OnDamageTaken`. Storm Surge's Lightning Strike (effect 756) is `EffectType.Harmful` and
  `EffectType.Magic.Lightning`, with no `EffectType.Environmental`.
- Three fights of `data/fights` have the talent. Their exact replays find Shield Throw or Shields Up on cooldown at 1
  logged cast with the talent and at 3 without it.

## Decision

- `Helena.HealthLossMitigated` is raised from her `OnDamageTaken` handler with H × DR / (1 − DR), where H is the hit's
  `DamageTaken.Amount` plus `DamageTaken.Absorbed` less `DamageTaken.HitReduced` (the part `PartyMember.HitReductions`
  took), and DR the base reduction of her Toughness tier at `OnIncomingHit`, before the hit. It is not raised
  for a miss, a dodge, a parry or a block, for an H of 0, below 0.001 of the maximum, or while
  `Helena.ToughnessLossProtected` holds (effects 1254, 2229 and 2475, the tag's three effects).
- Helena's Toughness drops by the same amount, H × DR / (1 − DR), with or without the talent (Blueprint and binary reads,
  build 27319798: `GA_Warmaster_ToughnessMonitor` `ReduceToughness`). A hit with an H of 0 or below drops none.
  `HelenaDefensiveTests.Toughness_Loses_The_Damage_It_Prevented_From_A_Hit_Less_Its_Hook_Reduction` checks a hit with a
  hook reduction.
- `ShieldMastery.Bind` subscribes to `Helena.HealthLossMitigated`, in a sim and in a replay. The factor is the amount over
  `Helena.ToughnessMaximum` × `Constants.ToughnessTalentBouncyProjectileDefensiveBuffCooldownReductionFactor`. Shield
  Throw's and Shields Up's cooldowns each lose the factor × `Ability.FullCooldownSeconds`, the seconds `TriggerCooldown`
  spends: the base cooldown less Cooldown Reduction, over 1 + Haste for a cooldown shortened by Haste at the cast.
- `CooldownState.Reduce` is `ReduceCooldownForAbility`: it does nothing on a cooldown with no charge recharging, and a
  reduction past the recharging charge's time left restores it and comes off the next one, until no charge recharges.
- Shield Mastery's empty `Bind` and its `SIMFELL001` pragma are gone.

## Code

- `src/FellowshipSim.Core/Domain/Ability.cs`: `Ability.FullCooldownSeconds`, `Ability.TriggerCooldown`
- `src/FellowshipSim.Core/Heroes/Helena/Helena.cs`: `Helena.HealthLossMitigated`, `Helena.BindToughness`
- `src/FellowshipSim.Core/Domain/DamageTaken.cs`: `DamageTaken.HitReduced`
- `src/FellowshipSim.Core/Engine/SimulationContext.cs`: `SimulationContext.DealDamageTo`
- `src/FellowshipSim.Core/Heroes/Helena/Talents/ShieldMastery.cs`: `ShieldMastery.Bind`
- `tests/FellowshipSim.Tests/HelenaDefensiveTests.cs`: the `Shield_Mastery_*` tests
- `tests/FellowshipSim.Tests/HelenaTalentSmokeTests.cs`: `Shield_Mastery_Throws_More_Shields_In_A_Fight_With_Incoming_Damage`
