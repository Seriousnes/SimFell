# 13. Time and precision of a ranking

Branch `gear-13-ranking-speed`. Needs 03. Read the [shared page](README.md) first.

## Goal

A ranking uses every thread until its end, a tank's or a healer's ranking ends in minutes, and Droptimizer gives each item that
could be a gain a precise number.

## Measures of package 03

13 dungeons, 133 candidates, 8 threads:

| Ranking | Time |
| --- | --- |
| Rime, web app | 142 s, of which stage 3 is 90 s with 2 of 8 workers in use |
| Rime, browser app | 753 s, of which stage 3 is 509 s |
| Helena, web app | modifier values 9.4 min, stage 1 3 min, stage 2 25 min, stage 3 up to 43 min |

Rime's one survivor and the base ran in stages 2 and 3. Every other row kept its 1% error, so most of the rows near the base are
"Too close to call".

## Work

1. A candidate's chunks run on several workers when a stage has fewer candidates with fights to run than workers. `RankRun` merges
   the chunks in their order and ends the candidate at the first chunk that reaches the target error or the most fights. A chunk
   after that one is dropped, so a row is equal at any thread count.
2. `RankStage` has the row that a survivor must reach: the leader or the base. With the base, a candidate stays when its mean plus
   its margin reaches the base's mean minus the base's margin. The most-survivors limit applies to both.
3. Droptimizer's stage 1 keeps the candidates that reach the base, and its stage 2 keeps the ones that reach the leader. Best in bag
   and the customization optimizer keep the ones that reach the leader in every stage.
4. `RankOptions.For` gives stages by measure. DPS keeps 1%, 0.2% and 0.05%. EHRPS and HPS have stages whose errors and most fights
   end Droptimizer for every dungeon in about 10 minutes for Helena on the desktop engine at 8 threads. Choose them from
   measures, and give the smallest difference each can tell apart.
5. `ModifierValues.Stage` is by measure too. The values choose the modifiers to remove or add, so their error is near the
   difference between two modifiers.
6. The card's expected time covers the modifier values and every stage.
7. The tile of the better rows says how sure a row is: a margin has 95% confidence, so 1 in 20 rows equal to the base is
   outside it by chance.

## Done when

- One request gives equal rows at 1, 2 and 8 threads, and from the local, remote and browser engines, with 1 candidate and with 200.
- With one candidate left, a stage uses every worker. The report has the fights a second of that stage.
- `RankRun` unit tests cover a dropped chunk, a survivor by the base and a survivor by the leader.
- The rows of Rime's Droptimizer that reach the base after stage 1 have a margin near 0.2%.
- The report has the times of Droptimizer for every dungeon: Rime, Helena and Sylvie in the web app, Rime and Helena in the browser app.
- `CandidateLimits` equals new measures when a change of stage 1 moves them.

## Second part: the expected time by hero

Branch `gear-13b-expected-time`. Runs after package 09, by the worker of the first part.

1. `ExpectedFights` takes a hero's own standard deviation in place of one for each measure. Measured for DPS: Rime and Ardeos 4.7 to
   5.0%, Gunde 5.8%, Tariq 7.0%, Elarion 7.4%, Mara 7.7%. Measured for EHRPS: Helena 22%, Xavian 61%. The fights grow with its square,
   so Mara needs up to 2.4 times Rime's. Take it from the base's first 100 fights where the card can run them, and from a
   measured value for each hero otherwise.
2. The DPS limit of the browser app equals its new speed: the card says 12 minutes for a Rime ranking of 6.
3. The test of the expected fights has the measures of the app's settings: 332,901 for Rime.
4. `benchmarks/README.md` has 808 and 3,054 fights a second for Helena on the efficiency and the performance cores.
5. The report has a measured time for Sylvie's Droptimizer in the web app.
