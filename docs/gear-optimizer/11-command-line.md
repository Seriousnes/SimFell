# 11. Command line

Branch `gear-11-cli`. Needs 07, 08 and 10. Read the [shared page](README.md) first.

## Goal

`simfell` runs the three rankings on a profile.

## Starting points

- `src/FellowshipSim.Cli/`: `SimfellCommand.cs`, `CliOptions.cs`, `Program.cs`, `TextSummary.cs`, `ProgressLine.cs`.
- `src/FellowshipSim.Reports/`: the HTML page and its Vue client. `SimReportTypesTests` writes `client/src/simReport.ts`.
- `DroptimizerRun`, `BestInBagRun` and `CustomizationRun` in `src/FellowshipSim.Engine/Ranking/`.
- Tests: `CliOptionsTests`, `CliProgramTests`.

## Work

1. `--rank <droptimizer|best-in-bag|customizations>`, for one `--profile`.
2. Options, each an error without the ranking it belongs to:
   - Droptimizer: `--from <dungeon>` (repeatable, by default the dungeons the game offers at the difficulty, as `DungeonRun.Offers` has them),
     `--league <name>`, `--difficulty <n or name>` (Eternal 7 by default), `--drop-rarity <name>` for a Casual run (Epic by default),
     `--drop-tempers <max|n>`
   - Best in bag: `--leave-out <item id>` and `--lock <slot>` (repeatable), `--candidates <n>`, the candidate limit
   - Customizations: `--kinds <list>`, `--rounds <n>`
   - Each: `--max-legendaries <n>`

   Droptimizer writes the page's expected time to stderr as a warning above `CandidateLimits.For(measure)`, and runs.
3. `--drop-tempers` and `--max-legendaries` add their setting lines at the end of the profile, as the other setting options do.
4. Text output: the base, then the ranked rows with label, gain, margin and verdict, the ties and the counts of each stage. Droptimizer
   has the dungeons first, in the order of the page: expected gain, chance of a gain, rolls, and a mark on a dungeon not offered at the
   difficulty.
5. JSON output: the `SavedRanking`. HTML output: a page with the same table, in the design of the present report page.
6. Progress on stderr has the stage, the candidates left and the time so far. The exit codes stay as documented.

## Done when

- One profile, seed and set of options give the same rows as the page.
- Each option has a test, and each option without its ranking exits with 2 and a message.
- `--help` describes every option.
- `npm test` in `src/FellowshipSim.Reports/client` passes.
