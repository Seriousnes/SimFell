---
name: patch-notes
description: Use when asked to write Discord patch notes, or when invoked as /patch-notes <release | tag range | commit range>. Reads the commit messages of the range and writes a Discord message for SimFell's players in the style of example.md.
argument-hint: <v0.1.0 | v0.0.14..v0.1.0 | abc1234..def5678 | GitHub compare link>
---

# Patch notes

The argument is a tag or a commit range. The result is a Discord message for SimFell's players, in the style of
`example.md` beside this file. Read `example.md` first. The skill posts nothing and commits nothing.

The commit messages of the range are the only source. Do not read diffs, code, docs, PRs, releases or workflows, and do
not build, test or sim anything.

## 1. Find the range

Run `git fetch upstream --tags`.

| Argument | Range |
| --- | --- |
| None | `<newest v* tag>..upstream/main` |
| Release or tag (`v0.1.0`, `0.1.0`, `latest`) | `<previous tag>..<tag>`, with the previous tag from `git describe --tags --abbrev=0 --match 'v*' <tag>^` |
| Tag range or commit range (`A..B`, `A...B`, or a GitHub compare link) | `A..B` |

Ask the user for a range when the argument is anything else.

## 2. Read the commit messages

Run `git log --reverse --format='%h %B' <range>`. Take every statement and number from these messages. Where several
commits change the same feature, the notes have its final state. Leave out a change that a later commit of the range
reverts.

## 3. Write the notes

The reader is an end user: someone who plays Fellowship and uses the app, the site or the command line. For each change,
ask what the user can now see or do. Leave out a change with no answer, such as a refactor, tests, CI, dependencies or
developer tools. Rewrite the commit message's technical wording in words a player knows.

Always leave out:

- known issues
- the game's version, patch or build
- any statement on whether sim results, such as DPS or HPS, changed or stayed the same

`example.md` is the style. Its content is invented: take no name, number or feature from it.

- **Title:** `# SimFell v<version>: <main change>` when the range ends at a version tag, with no main change when no
  one change leads. For any other range, `# SimFell: <main change>`.
- **Sections:** a `## ` heading, one for each area users know, with a blank line before it and its bullets directly under
  it. New heroes come first, then the biggest area. Usual names: New heroes, Dungeons, Sim results, Replays, Action
  lists, Engine, Heroes. Fixes and then General (small leftovers) are the last of them. A hero with three or more
  changes has a section of its own name; smaller ones are `<Hero>: <change>` under Heroes. A small change has one or
  two sections.
- **Bullets:** short, usually one line, and often a phrase with no verb. A bullet of one sentence or phrase has no
  full stop. Open with the name of the feature or option. Plain words come before technical ones.
- **Effect on the user:** a changed behaviour says how it was when that explains the change ("Before, ..."). A
  measured gain has both numbers (`82 MB → 25 MB`). Something the user must do again says so ("need re-importing").
- **Names:** options, profile lines and action list keys are in backticks. A new tile, tab or result can be bold.

Discord shows headings (`#`, `##`, `###`), bold, lists, links and code blocks. A title or section is always a heading,
never a bold line; bold is for names inside a bullet. Tables and images do not render. Put a bare link in `<...>`
to stop its preview.

A message has at most 2,000 characters. Shorten longer notes by cutting the smallest changes; for a release too large
for one message, write two, split at a section. Count each message's characters with `wc -m`.

## 4. Reply

Give each message in its own code block, fenced with four backticks so an inner code block copies whole. Add nothing
after it, unless a commit in the range has a message too short to tell what changed: name that commit.
