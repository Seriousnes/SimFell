# 0402. Helena's Toughness gains are a share of the maximum once a cast, and a block is one slot of the outcome draw

Status: Accepted

## Context

- The incoming hit outcome is one draw over one table (shipping binary, Steam build 27319798, static disassembly):
  - The damage driver 0x14508DF00 seeds the chances at 0x14508E041, fills them at 0x14508E070 and calls the roll
    0x1450BD6C0 once at 0x14508E09A.
  - 0x1450BD6C0 builds a seven-slot table: miss (0x1450BD72A), dodge (0x1450BD748), parry (0x1450BD777), glancing at 0
    (0x1450BD782), block (0x1450BD735), crit (0x1450BD759) and crushing at 0 (0x1450BD786). One subtract-and-compare loop
    (0x1450BD7A9 to 0x1450BD7B4) walks it on one uniform draw. The draw after it (0x1450BD7BF) is the damage spread.
  - 0x1450B8DE0 maps the table index to `EHitType`. A blocked hit cannot crit.
- Combat logs, 15 Helena fights of patch 5.2.0, enemy auto attacks on Helena, every build with Guarded Veteran:
  - Under Shields Up, 16,973 attempts: miss 5.1%, dodge 4.7%, parry 5.2% and block 47.2% of the attempts, 55.4% of the
    landed hits. The one draw with a block chance of 0.50 gives 50% of the attempts and 58.8% of the landed hits.
  - Outside Shields Up, 943 attempts: block 18.7% of the attempts and 21.3% of the landed hits, against 20% and 23.3%
    from the one draw at 0.20.
  - Under Shields Up, block is 0.944 of its chance per attempt and dodge 0.94; parry is 1.04. The binary zeroes dodge,
    parry and block together on a facing test (0x145093D25) and while the member casts or channels (0x145093E05).
  - The winter-reset profile's sim at Eternal 14, 200 iterations, blocks 50.4% of its auto attack attempts and 59.2%
    of the landed hits, with Shields Up up 89.6% of the time.
- Toughness readings of the same 15 fights and the 34 Helena slices of earlier patches, between two readings below the
  maximum:
  - A Shield Slam cast raises Toughness by 0.150 of the logged maximum at p25, median and p75, for casts hitting 1 to 6
    or more enemies (411 casts). A Shockwave cast raises it by 0.350 with Greater Shockwave (272 casts). A Shields Up cast
    raises it by 0.300 (628 of 982 intervals after the cast; the rest read the cast's own frame).
  - The codex records these gains as `shareOfMaximum` 0.3 (ability 984) and 0.15 (ability 977). Each is its tuning
    scaler over `MaxToughnessStrengthScaler` 7.7: 2.31, 1.155 and 1.925.
  - Of 8,767 intervals holding one blocked hit and nothing else, 8,728 read a change of 0. The 3,559 intervals after
    them read 0 in 3,497. Ability 984's tooltip ("Each time you successfully Block an attack, you generate 3% Toughness")
    and tuning `ToughnessBlockStrengthScaler` 0.24 have no gain in the logs.
- Master of War (talent 647): "Each time you Block an attack, the cooldown of Grand Melee is reduced by 0.2 seconds"
  (`CooldownReductionInSeconds` 0.2).

## Decision

- `IncomingRolls.Outcome` keeps one draw over miss, dodge, parry, block and crit, in that order. The engine has no facing
  term.
- `Helena.GainToughness` takes a share of the maximum. `ShieldSlam.ToughnessShare`, `Shockwave.ToughnessShare` and
  `ShieldsUp.ToughnessShare` are their tuning scalers over `ToughnessMaxToughnessStrengthScaler`: 0.15, 0.25 and 0.3.
  Shield Slam and Shockwave gain once a cast. This replaces the division by `ToughnessStatMultiplier` of ADR 0346.
- A block gains no Toughness.
- Master of War reduces Grand Melee's cooldown by `Constants.CooldownReductionInSeconds` on each blocked hit, in a sim and
  in a replay.
- Helena's default action list casts Iron Wall on a boss that hits her, and Grand Melee on three or more enemies that hit
  her or under Iron Wall. In the logs Iron Wall comes 0.49 times a minute and Grand Melee 0.43; the winter-reset profile's
  sim casts each 0.49 times a minute at Eternal 14 and at Eternal 47.

## Code

- `src/FellowshipSim.Core/Engine/IncomingRolls.cs`: `IncomingRolls.Outcome`
- `src/FellowshipSim.Core/Heroes/Helena/Helena.cs`: `Helena.GainToughness`
- `src/FellowshipSim.Core/Heroes/Helena/Abilities/ShieldSlam.cs`: `ShieldSlam.ToughnessShare`
- `src/FellowshipSim.Core/Heroes/Helena/Abilities/Shockwave.cs`: `Shockwave.ToughnessShare`
- `src/FellowshipSim.Core/Heroes/Helena/Abilities/ShieldsUp.cs`: `ShieldsUp.ToughnessShare`
- `src/FellowshipSim.Core/Heroes/Helena/Talents/MasterOfWar.cs`: `MasterOfWar.Bind`
- `src/FellowshipSim.Core/Heroes/Helena/ActionLists/Default.simc`
