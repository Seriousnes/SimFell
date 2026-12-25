# 07. Stat screen

Branch `gear-07-stat-screen`. Needs 06. Read the [shared page](README.md) first.

## Goal

Best in bag accepts every bag within the combination limit: a fit of DPS to stats picks which candidates to sim.

A bag with 3 items a slot has about 1,300,000 distinct candidates, and stage 1 for all of them is about 12 hours at 2,900 fights
a second. The candidate limit is `CandidateLimits.For(measure)`: 18,000 for DPS on the desktop, 760 for EHRPS and 150 for HPS.

Weapons and relic pairs never merge, so some bags keep most of their combinations: a Rime bag of 9,841,500 combinations with 40 weapon
and relic choices has 7,184,010 distinct candidates. The sample and the fit work with that many choices, and the memory of the screen
is within the browser app's. `new CombinationKeys(selection, armorCounts).Of(candidate)` gives a candidate's stats.

## Work

1. `StatScreen` in `src/FellowshipSim.Engine/Ranking/`, between the enumeration and the ranking of `BestInBagRun`. It runs when the
   distinct candidates are above the candidate limit.
2. Sample: a set of candidates that covers the range of each stat total and every combination of weapon, relics and
   Legendary, simmed with `RankAsync` in one stage of 100 fights a candidate. Its budget is in fights: at most a quarter of the fights the
   candidate limit has in stage 1. A fit takes its precision from all fights together, so a healer's sample has many candidates
   where the candidate limit is 150, or 27 in the browser app.
3. Fit: the measure as a quadratic in the stat totals, shared by every combination of weapon, relics and Legendary, with a
   constant and a linear part for each. Use a ridge term, and solve the normal equations in plain C#.
4. Check the fit on sampled candidates it did not see. Its error is the standard deviation of the difference, less the sims'
   own margin.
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

Bags small enough to sim in full, about 2,000 distinct candidates each: Rime and Mara (DPS), Helena (EHRPS) and Vigour (HPS),
each on one training dummy and on the `Default` dungeon. Rank each bag in full once, and store the ranking as a test fixture with the
profile, the seed and the engine's commit. The test compares the screen's picks with it.

## Done when

- On every check bag, with a candidate limit of a tenth of the bag, the picks have the full ranking's best candidate or a tie of
  it.
- For each check bag the report has the DPS lost against the full ranking's best, and the rank correlation of the fit.
- A bag of about 10,000,000 combinations finishes in the desktop app within its time estimate, with the time in the report.
- A bag of about 10,000,000 combinations finishes in the browser app, with its time, its longest freeze of the page and its peak
  memory in the report.
- A bag below the candidate limit has the same result as before.
