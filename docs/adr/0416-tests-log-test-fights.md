# 0416. Log tests of Helena, Meiko and Xavian read named slices of patch 5.2.0

Status: Accepted

## Context

- `AbsorbedPairingTests`, `AbsorbCritReadingTests`, `HitsFromPlayersLogTests`, `HelenaToughnessTierLogTests`,
  `BlueysGambitLogTests` and `NaturalSelectionLogTests` count events over player slices of patch 5.2.0. Each download
  of a slice into data/fights changes their counts.
- On 2026-12-15 data/fights has 15 Helena, 32 Meiko and 5 Xavian slices of patch 5.2.0:
  - Helena: byNz9dfL2THQJmqG fight 14, CTxb1K6ZHQMpXhAV fights 33 and 35, JQ31WV9rwXykTxRh fight 8, jwLJdt3kXK2qPRcx
    fight 1, Nxz1Wynf7wFgDZYb fights 40 and 45, p97ZFWxhXqV24twC fights 4 and 5, pPCq7aHWXzgQtw4r fight 6,
    rDRtgqawPMzAQ1BW fight 22, tXRH14pmTMJLcbdg fight 36, tYaFAZ2vhJL9HWCc fight 7, vQLCZpFyKATw1nb2 fight 10 and
    wVdgQmkMJq49X8Dp fight 87.
  - Meiko: 2Fbw4JtZLcQzGyAP fight 13, 2tFmjpRHqVLYQxy9 fight 3, 6MzG2Ffjq1Hb7ZcL fights 6 and 7, 8N9xTJktWgZXKmwq fight 1,
    BDpJTdPRAw49b6mz fight 1, Cw8HD24kKX9v1GJd fight 16, dQH1AJv4PcWDwZtB fight 4, dTv63fPMLYhm4n8J fight 8,
    fcVP7CbmjNDaLKd3 fights 11 and 12, gaLC2c3qKvhAxBtp fight 1, GFyKjHMPfd3khmL2 fight 2, HMmdAvYRP4fTXnk8 fight 18,
    hxZfy4mp81XrqGQY fight 1, KXvaNWGpZqRVwQ6g fights 13, 14 and 15, PCyzqnLDHxkdfwFB fights 14 and 15,
    pfGADFc7ybBPdKz3 fight 2, pQXJCLTNDdKRGwPy fight 12, Qg8Tc7whZCKmLatj fight 8, r4MQ9G1FvAjBJnTc fight 7,
    t6YbMNdGx3FzpcgH fights 2 and 6, VTm4J8HgBbfxXCvw fight 5, vWrBDCMPXmdGykft fight 5, yzdbZxVCGqJk3fQc fight 7,
    Z1KpFzgALDNTjrGx fights 7 and 15, and ZX3zLJKp4fYc6yHF fight 27.
  - Xavian: 3q9Za4BWJmVLgHy1 fight 9, gpTJ8RD14XyaQ2Hk fight 21, NhHDGB34KbyrxZzm fight 12, and ZyYj3NDb4pa7GhwQ fights 4
    and 7.
- None of the 15 Helena slices has an Aeona in the party. Stagger ticks (1002696) are the ticks of Aeona's Aura of
  Deferred Fate, so the Helena slices have none. Each slice with an Aeona has them: the Xavian slices with an Aeona 185
  to 383, and the Helena slices before patch 5.2.0 with an Aeona 182 to 289.
- `AbsorbCritReadingTests`: the engine's absorb crit is the log's at 264 of Xavian's 276 compared hits in four of the
  slices, and at 402 of 623 in ZyYj3NDb4pa7GhwQ fight 4. 185 of that fight's 221 others are between 700 s and 900 s, in
  bursts of several hits on Xavian in one millisecond.

## Decision

- `LogTestFights` names each hero's slices above by report, fight and player: `LogTestFights.Helena`,
  `LogTestFights.Meiko` and `LogTestFights.Xavian`. The six tests read those slices alone through `LogTestFights.Of`.
  With no slice in data/fights the tests do nothing, and with slices in data/fights a missing named slice fails them.
- The tests' counts are the counts of those slices.

## Code

- `tests/FellowshipSim.Tests/LogTestFights.cs`: `LogTestFights.Helena`, `LogTestFights.Meiko`, `LogTestFights.Xavian`,
  `LogTestFights.Of`
- `tests/FellowshipSim.Tests/AbsorbedPairingTests.cs`: `AbsorbedPairingTests`
- `tests/FellowshipSim.Tests/AbsorbCritReadingTests.cs`: `AbsorbCritReadingTests`
- `tests/FellowshipSim.Tests/HitsFromPlayersLogTests.cs`: `HitsFromPlayersLogTests`
- `tests/FellowshipSim.Tests/HelenaToughnessTierLogTests.cs`: `HelenaToughnessTierLogTests`
- `tests/FellowshipSim.Tests/BlueysGambitLogTests.cs`: `BlueysGambitLogTests`
- `tests/FellowshipSim.Tests/NaturalSelectionLogTests.cs`: `NaturalSelectionLogTests`
