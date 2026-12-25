# Gear optimizer

Three sims rank changes to a hero's gear, on the fight and action list of the Sim page:

- **Droptimizer** ranks the items a dungeon run can drop.
- **Best in bag** ranks the combinations of the items a player owns.
- **Customization optimizer** ranks changes of gems, stat enchants, gem power bonuses, glyphs, sigils, aspects and
  protective enchants.

This page has the rules every work package shares, the plan and the worker's steps. Each package's page has its own work.

## Rules

### Gear

- A build has 14 gear slots (`GearSlot`). Its two rings are different items, and so are its two relics.
- A build wears at most `max_legendaries` Legendaries (1).
- An item's secondary stats are fixed. Its item level, rarity and tempers set their amounts.
- An item has modifiers by rarity: Rare 1, Epic 2, Regal 3, Legendary 0, and at most 2 of one type.
- Head, Shoulders, Back, Chest, Hands, Legs and Feet take stat enchants, gem power bonuses, glyphs, sigils and aspects.
  Neck, Wrist, Ring, Relic and Weapon take stat enchants and gem power bonuses.
- The weapon tree adds 2 sigils, 2 stat enchants and 1 aspect. The necklace tree has 3 protective enchants.
- The 4 gem sockets are on Neck, Wrist and the two rings.
- A player picks a modifier or a gem directly. A tree choice comes from a random reroll of its whole category.

Internal rarity `Heroic` is printed Regal, and internal `Champion` is printed Heroic. The app shows the printed names.

### Customizations

Gems, modifiers and tree choices are totals of the character. A change of item keeps them.

The gear worn sets how many modifiers fit. A Legendary in place of a Regal armor piece takes 3 modifier slots away, and
the reverse change adds 3. The optimizer removes the modifiers with the lowest measured value until the rest fit, or adds
the ones with the highest measured value. Each result row names the modifiers it removed or added.

### Limits

- **Combination limit: 10,000,000.** It limits the combinations a bag can have.
- **Candidate limit.** It limits the candidates simmed in one job, by host and measure (`CandidateLimits.For`): the candidates
  of 10 minutes in stage 1 at the host's measured speed.
- Combinations with the same stat totals, weapon, relics and Legendary are one candidate.

### Stages

Target error, and the fights a candidate has at that error:

| Stage | DPS (Rime) | EHRPS (Helena) | HPS (Sylvie) |
| --- | --- | --- | --- |
| Modifier values | 0.2%, 2,000 | 0.7%, 3,600 | 1.5%, 6,300 |
| 1 | 1%, 106 | 1.5%, 790 | 4%, 880 |
| 2 | 0.2%, 2,000 | 0.7%, 3,600 | 2%, 3,500 |
| 3 | 0.05%, 30,000 | 0.4%, 11,000 | 1%, 14,000 |

Two rows of stage 3 are told apart from a difference of 0.07% DPS, 0.57% EHRPS and 1.4% HPS.

- After each stage a candidate stays when its mean plus its margin reaches the leader's mean minus the leader's margin.
  Each stage has a most-survivors limit. Droptimizer's stage 1 takes the base in place of the leader.
- The base build is in every stage.
- Two rows are a tie when their difference is at most the root of the sum of their squared margins
  (`RunsResult.DifferenceMargin`).
- A DPS hero ranks by DPS, a tank by EHRPS (lower first) and a healer by HPS.

## Plan

| Package | Subject | Branch | Needs | Wave |
| --- | --- | --- | --- | --- |
| [00](00-foundation.md) | Base branch and shared types | `droptimizer` | | 0 |
| [01](01-modifier-capacity.md) | Modifier capacity and `max_legendaries` | `gear-01-capacity` | 00 | 1 |
| [02](02-staged-ranking.md) | Staged ranking in the engine | `gear-02-ranking` | 00 | 1 |
| [04](04-bag.md) | The bag in the profile | `gear-04-bag` | 00 | 1 |
| [03](03-droptimizer.md) | Droptimizer | `gear-03-droptimizer` | 01, 02 | 2 |
| [05](05-bag-combinations.md) | Combinations of the bag | `gear-05-combinations` | 01, 04 | 2 |
| [13](13-ranking-speed.md) | Time and precision of a ranking | `gear-13-ranking-speed` | 03 | 3 |
| [06](06-best-in-bag.md) | Best in bag | `gear-06-best-in-bag` | 03, 05 | 3 |
| [08](08-customization-optimizer.md) | Customization optimizer | `gear-08-customizations` | 03, 13 | 4 |
| [09](09-item-levels.md) | Item level and rarity of a gear piece | `gear-09-item-levels` | 03, 05 | 3 |
| [07](07-stat-screen.md) | Stat screen | `gear-07-stat-screen` | 06 | 4 |
| [10](10-reward-tables.md) | Reward tables and expected gain | `gear-10-rewards` | 03, 09 | 4 |
| [11](11-command-line.md) | Command line | `gear-11-cli` | 07, 08, 10 | 5 |
| [12](12-documentation.md) | User documentation | `gear-12-docs` | 11 | 6 |

Packages of one wave run at the same time, each in its own worktree. Package 00 runs on `droptimizer` itself, because every
other package starts from it. A package starts when every package it needs is merged, even when its wave has others running.

### Orchestrator

1. Create the worktree from `droptimizer`, whose default base would otherwise be `main`:
   `wt switch --create <branch> --base droptimizer --no-cd`. Its folder is `../SimFell.<branch>`.
2. Start one subagent for the package. Its prompt has the worktree's absolute path, this page, the package's page and the
   user's limits.
3. When the worker reports, read its diff against the package's **Done when** list, and send back what is missing.
4. Merge one package at a time, from its worktree: `wt merge droptimizer`. It squashes the branch, rebases it onto
   `droptimizer`, fast-forwards `droptimizer` and removes the worktree.
5. On a rebase conflict, the package's worker resolves it, runs the checks again and reports again.
6. After each merge, run the build and the checks on `droptimizer`. Fix a failure before the next merge.
7. Each package already running merges `droptimizer` into its branch before its final checks.

`droptimizer` has a clean working tree at each merge. Nothing is pushed until the user asks.

### Files more than one package changes

| File | Packages |
| --- | --- |
| `Engine/SimProfile.cs`, `Engine/SimSettings.cs` | 01 (`max_legendaries`), 03 (`drop_tempers`) |
| `Core/Import/SimcProfile.cs`, `Core/Import/CharacterBuild.cs` | 00, 04, 09 |
| `UI/Build/BuildEditor.cs`, `UI/Build/HeroEditor.razor` | 00, 01, 04, 09 |
| `UI/Pages/Sim.razor`, `UI/Pages/SimPageState.cs`, `UI/Pages/ModesTab.razor` | 01, 03, 06, 08, 10 |

The `engine-overrides` session also changes `SimProfile.cs`, `SimcProfile.cs`, `HeroImporter.cs` and the `.simc` language.

## Worker's steps

1. Work only in the worktree of your prompt, with absolute paths. Read `CLAUDE.md`, `docs/CONVENTIONS.md`, this page and
   your package's page first.
2. Build the types with the names on the pages. Other packages use them.
3. Keep commits on your branch, without attribution lines. Leave merging and pushing to the orchestrator.
4. Write tests in `tests/FellowshipSim.Tests`, named as sentences like the tests beside them. Give each **Done when** line
   a test, or say how you checked it.
5. While you work, run your own tests with `--filter`. Before you report, run:

   ```
   dotnet build -c Release
   dotnet test tests/FellowshipSim.Tests -c Release
   dotnet run tools/comments.cs -- check
   dotnet run tools/conventions.cs -- check
   ```

   One full test run goes at a time on this machine, and sims use at most 8 threads.
6. For a UI package, use the `building-ui-to-spec` skill, open the page in a browser, and check it at desktop and phone
   width.
7. Report: what you built, each **Done when** line with its evidence, the test counts with every failure, and any change to
   a shared type.

Stop and report when a rule here disagrees with the code or the game data. Do not choose a different rule.

## Sources

- Game data: `G:\source\SimFell.droptimizer\data\gear-optimizer\fellowship-gear-and-drops-27468066.md`, with its
  JSON files beside it. The folder is local and not committed.
- Speed: Rime, one training dummy, 300 s, 8 threads, about 2,900 fights a second.
- Random bags of Rime's items, combinations and distinct candidates: 9,216 and about 9,000 with 2 items a slot;
  2,125,764 and about 1,300,000 with 3; 26,214,400 and about 3,900,000 with 4.
