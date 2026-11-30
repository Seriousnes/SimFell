# Sylvie replay accuracy v1

Sylvie's replays meet the targets of `docs/REPLAY_ACCURACY.md` over the fights of patch 0.5.1.0 below. The baseline
numbers are in `docs/accuracy/sylvie-accuracy-v1.baseline.txt` and `docs/accuracy/sylvie-accuracy-v1.baseline.json`.

## Fights

The final measure runs on these 26 fights:

```
ACCURACY_HERO=Sylvie ACCURACY_LABEL=final dotnet test tests/FellowshipSim.Tests -c Release --filter HeroAccuracyTests
```

| Report | Fight | Encounter | Player |
| --- | --- | --- | --- |
| 3nm4cBv9ACQw7THd | 7 | Ruins of Regath | Nika |
| 3tM2NRFDCnhkqdx6 | 7 | Silken Hollow | Keen |
| 6kgmhLZnRB73H2zP | 1 | Stormwatch | Keen |
| c17qFtng3maPxj6f | 9 | Xul, The Blood Monolith | Nika |
| Cv2g1xmVtpGnjzL3 | 13 | Crown of the Wild | Thango |
| CwmX2Tb8GA6hyc1v | 8 | Wraithtide Vault | Embolden |
| d1LvbCpBWXRM8Hcm | 14 | Empyrean Sands | Thango |
| dNCy2ah7ck61ZWAQ | 1 | Godfall Quarry | Nettle |
| GbPp3nTCNVyrzxhK | 17 | Ruins of Regath | Luoszana |
| GbPp3nTCNVyrzxhK | 26 | Scryer's Peak | Luoszana |
| gZdryvDb9th8XxqM | 5 | Scryer's Peak | Nettle |
| HrNZ6wQfFKGxybDR | 1 | Slavetrader Brull / Drazhul the Fleshbroker | Luoszana |
| J7Pxa8tqcnzAThCB | 7 | Urrak Markets | Nika |
| kYCNMwGW6cRKngr2 | 2 | Wraithtide Vault | Nettle |
| LZrvqD2WJaRwYkng | 1 | Godfall Quarry | IzzyBee♥ |
| mThk4v1f8WGbBd7Q | 1 | Wraithtide Vault | african |
| n2vwhcAxbmtB4GNK | 1 | Empyrean Sands | Nettle |
| T2qLPpmMkrAtJ9B1 | 18 | Cithrel's Fall | OneTooMany |
| TV8Bqb42jdLnF1JY | 5 | Cithrel's Fall | IzzyBee♥ |
| Tw4n2tVvRDjhzAcf | 37 | Xul, The Blood Monolith | Luoszana |
| v8rhNxVc3PwDqzBA | 4 | Godfall Quarry | Uki |
| w7khnMKAa4TxXrmC | 23 | Godfall Quarry | african |
| WPhMKdtqH8fVp236 | 1 | Godfall Quarry | IzzyBee♥ |
| XQHxvNmwRp8TcMJG | 3 | Overlord Varux | Luoszana |
| za2QymCwxMcqfH16 | 20 | Wraithtide Vault | OneTooMany |
| ZLF23DY8jh4Xb6mC | 10 | Cithrel's Fall | Xiaoxu |

## Headline targets

| Measure | Target |
| --- | --- |
| Exact replay damage / log, each fight | 99% to 101% |
| Free dice mean / log, all fights | 98% to 102% |
| Mean log percentile in free dice | 30% to 70% |
| Calibration (mean log/engine), normal and crit, each damage ID over 1% of the log's damage | 0.98 to 1.02 |
| Log hits matched | 98% or more |
| Engine-only hits, each damage ID over 1% of the log's damage | 2% of its log hits or fewer |
| Damage taken calibration, each enemy ability with 1% of the log's amount or more | 0.98 to 1.02 |
| Healing calibration, each heal ID with 1% of the log's `amount + overheal` or more | 0.98 to 1.02 |
| Absorb calibration, each absorb ID of Sylvie's with 1% of the log's applied amount or more | 0.98 to 1.02 |
| Health corrections | under 2% of Sylvie's hits taken |

## Items

### Calibration

- **A1.** Twilight Skybolt (156): normal and crit calibration 0.98 to 1.02.

### Hit counts

Each damage ID has matched hits of 98% or more of its log hits, and engine-only hits of 2% of its log hits or fewer.

- **A2.** Prickly Vine (1001440).
- **A3.** Twilight Skybolt (156).

### Resources and auras

Before each cast, the engine's value agrees with the log's within the replay's tolerance: a resource within its
`Tolerance` in `LogResources.All`, an aura with equal stacks within `ReplayOptions.AuraToleranceSeconds` (0.1 s).

- **A4.** Mana (resource type 1): within 3.0.
- **A5.** Spirit (resource type 4): within 2.0.
- **A6.** Seized Opportunity (1002111): equal stacks.
- **A7.** Fluttercall: Heal (1001445): equal stacks.
- **A8.** Seized Opportunity (1002110): equal stacks.
- **A9.** Trait : Focused Haste (1002141): equal stacks.
- **A10.** Vengeful Soul (1002163): equal stacks.
- **A11.** Martial Initiative (1002174): equal stacks.
- **A12.** Adrenaline Rush - II (1001940): equal stacks.

### Damage taken

Each enemy ability's calibration after mitigation on Sylvie is 0.98 to 1.02.

- **A13.** Storm Shield: Lightning Strike (1946).
- **A14.** Calamity Rift (1000928).
- **A15.** Blood Shards: Erupt (148).
- **A16.** Titanic Slam (1450).
- **A17.** High Tide (598).
- **A18.** Shardling Explosion (1000875).
- **A19.** Winterbane (1816).
- **A20.** Shadowgreed Eclipse (575).
- **A21.** Bloodhunt (1000933).
- **A22.** Bloodhunt: Bleed (1000932).
- **A23.** Path to Oblivion (Burst) (1000937).
- **A24.** Shadow Lord's Aura (1530).
- **A25.** Betrayer's Arrow (1000911).
- **A26.** Arcane Volley (749).

### Healing

- **A27.** Twilight Skybolt (156): healing calibration 0.98 to 1.02.

### Absorbs

- **A28.** Unyielding Bloom (1002172): absorb calibration 0.98 to 1.02.
- **A29.** Natural Protector (1002240): absorb calibration 0.98 to 1.02.

### Health

- **A30.** Health corrections are under 2% of Sylvie's hits taken.

## Evidence

Each item is met by a change whose every value names its source, by the rules of evidence in `docs/REPLAY_ACCURACY.md`:
a game data record, an asset property, a Blueprint function, a binary address, or a log pattern holding in at least two
fights with those fights named. An item the change does not meet has a line in
`src/FellowshipSim.Core/Heroes/Sylvie/NOTES.md` under "Not yet explained", with its final numbers and every source
checked. A constant chosen to make a number match meets no item.

## Checks

- `dotnet test -c Release` passes.
