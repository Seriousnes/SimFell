# 09. Item level and rarity of a gear piece

Branch `gear-09-item-levels`. Needs 03 and 05. Read the [shared page](README.md) first.

## Goal

A worn, owned or dropped item can have any item level and rarity that drops, with the right stats, tempers and modifiers.

## Starting points

- `src/FellowshipSim.Codex.Generators/ItemGenerator.cs`: each item's stats at its top drop, from the SDK's
  `export.Stats(item, new ItemScaling { ItemLevel, Upgrades })` and `export.MaxUpgrades`. The `CODEX041` check compares an item at
  its most tempers with the temper rule.
- `GearItem`, `GearPiece`, `BagItem`, `SimcProfile`, `BuildShareLink`, `CharacterReader`, `GearPicker.razor`.
- `tools/download-codex-export.sh` and `tools/regenerate-codex.sh`.
- The game data report, sections 1 (tempers, modifier slots) and 3 (rarities by difficulty).
- Logs: `G:\source\SimFell\data\fights` has fights with each item's `itemLevel`, `quality`, `upgrades` and `attributes`.
  Downloading more fights is approved.

## Work

1. `GearRarity` in `Core/Import`: `Uncommon`, `Rare`, `Epic`, `Regal`, `Legendary`, with the export's and the log's values mapped once at
   the edge. A log's quality 5 is Regal and 6 is Legendary.
2. `GearPiece` and `BagItem` get `int ItemLevel` and `GearRarity Rarity`. A piece with neither in its text has the item's top drop.
3. The generator writes what the stats at a level need. First find the rule from the SDK: how a stat's weight, the slot, the item level
   and the rarity give its amount. Then write a compact table or the rule's inputs. A generator check compares it with
   `export.Stats` for every item, level and rarity that drops, and reports a difference as a build error. Give the size of the
   generated file before and after.
4. Generate the temper maximum by rarity and item level, and the stamina of a temper by item level. At item level 315 and
   above it is Uncommon 4, Rare 5, Epic 6, Regal 8. Legendary has 0.
5. `GearItem.StatsAt(int itemLevel, GearRarity rarity, int tempers)` and the armor at a level. Callers take a piece.
6. The options `ilvl=<level>` and `rarity=<name>` on gear and bag lines, written when they differ from the top drop. Share links get a
   new version with them, and older links still open.
7. `CharacterReader` reads level and rarity from the log.
8. `GearCapacity` counts slots by rarity: Rare 1, Epic 2, Regal 3, Uncommon and Legendary 0. A piece holds at most 2 of a kind and no more
   than its slots. Update the flow in `GearFit` for pieces with different slot counts.
9. A modifier needs its item level: gem power 75, glyph 120, sigil 210, aspect 240. A relic power needs 105 and a weapon power
   150. A stat enchant is 4 rating from item level 1, 5 from 150 and 6 from 300, and the build's total takes each piece's own.
10. The gear picker and the bag card have item level and rarity fields, with the levels that drop.
11. Two combinations merge only when their capacity is also equal: add it to the key of `BagCombinations`.

## Done when

- For at least 30 logged items below item level 315, of each rarity found, stats and tempers equal the log's attributes. The
  test has the items as data and the reports in its name or fixture.
- A log's item with no matching level or rarity in the data is reported, with its values.
- A profile without the new options has the same text, stats and sim result as before.
- A Rare, an Epic and a Regal armor piece hold 1, 2 and 3 modifiers.
- `tools/check-codex-generated.sh` passes.
