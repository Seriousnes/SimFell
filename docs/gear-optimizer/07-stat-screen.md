# 07. Stat screen

Branch `gear-07-stat-screen`. Needs 06. Read the [shared page](README.md) first.

## Goal

Best in bag accepts every bag within the combination limit: a fit of DPS to stats picks which candidates to sim.

A bag with 3 items a slot has about 1,300,000 distinct candidates, and stage 1 for all of them is about 12 hours at 2,900 fights
a second. The candidate limit is `CandidateLimits.For(measure)`: 18,000 for DPS on the desktop, 1,180 for
EHRPS and 1,660 for HPS.

Weapons and relic pairs never merge, so some bags keep most of their combinations: a Rime bag of 9,841,500 combinations with 40 weapon
and relic choices has 7,184,010 distinct candidates. The sample and the fit work with that many choices, and the memory of the screen
is within the browser app's. `new CombinationKeys(selection, armorCounts).Of(candidate)` gives a candidate's stats.

## Work

1. `StatScreen` in `src/FellowshipSim.Engine/Ranking/`, between the enumeration and the ranking of `BestInBagRun`. It runs when the
   distinct candidates are above the candidate limit.
2. Sample: a set of candidates that covers the range of each stat total and every combination of weapon, relics and
   Legendary, simmed with `RankAsync` in one stage of 100 fights a candidate. Its budget is in fights: at most a quarter of the fights the
   candidate limit has in stage 1, from the hero's `MeasuredFights`. A fit takes its precision from all fights together.
3. Fit: the measure as a quadratic in the stat totals, shared by every combination of weapon, relics and Legendary, with a
   constant and a linear part for each. Use a ridge term, and solve the normal equations in plain C#.
4. Check the fit on sampled candidates it did not see. Its error is the standard deviation of the difference, less the sims'
   own margin, and at least the sims' noise in the fit.
5. Pick: every candidate whose fit plus twice the error reaches the best fit less twice the error, best first, up to the rest of
   the limit. When the limit cuts that list, the result says so.
6. Add a second round when the picked candidates' sims disagree with the fit by more than its error: fit again with them, and
   pick again within the limit.
7. The result shows the combinations, the distinct candidates, the sample, the picked candidates and the fit's error.
8. In the browser app the enumeration, the fit and the pick run on a worker, and the page stays responsive. Package 06 froze it for
   1.9 s with a bag of 1,440,000 combinations. Progress has a step for the enumeration and one for the sample, and cancel ends
   each.
9. Compare at least one simpler and one richer fit than the quadratic on the check bags, and keep the one with the best
   evidence. The report has the numbers of each.

## Check bags

Each check bag has 12 choices of weapon, relics and Legendary. Its ranking is a test fixture in `Fixtures/check-bags` with the profile, the
seed and the engine's commit, and `StatScreenTests` compares the screen's picks with it.

| Bag | Fight | Candidates | Ranking |
| --- | --- | --- | --- |
| Rime (DPS) | training dummy | 2,016 | 500 fights each, then stages of up to 40,000 for the best 80 |
| Mara (DPS) | training dummy | 1,944 | 500 fights each, in 5 samples of 100 |
| Rime (DPS) | `Default` dungeon | 503 | stages of up to 40,000 fights |
| Helena (EHRPS) | training dummy | 575 | stages of up to 40,000 fights |
| Vigour (HPS) | training dummy | 575 | stages of up to 15,000 fights |

A limit of a tenth of the Rime dungeon bag is 50 candidates, so its sample is 12. In 90 trials with other samples of that size, 32 lost the best
candidate and its ties. With a limit of a quarter of the bag, 126 candidates, all 90 had it. The smallest sample in the app is 450 candidates, for
Vigour in the browser app.

## Done when

- On every check bag, with a candidate limit of a tenth of the bag, the picks have the full ranking's best candidate or a tie of
  it.
- For each check bag the report has the DPS lost against the full ranking's best, and the rank correlation of the fit.
- A bag of about 10,000,000 combinations finishes in the desktop app within its time estimate, with the time in the report.
- A bag of about 10,000,000 combinations finishes in the browser app, with its time, its longest freeze of the page and its peak
  memory in the report.
- A bag below the candidate limit has the same result as before.
