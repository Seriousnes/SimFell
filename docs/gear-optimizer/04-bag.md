# 04. The bag in the profile

Branch `gear-04-bag`. Needs 00. Read the [shared page](README.md) first.

## Goal

A player's owned items are part of the build: entered by hand or taken from a log, saved with the profile.

## Starting points

- `src/FellowshipSim.Core/Import/SimcProfile.cs`: `Keys`, `Read`, `Worn` and `Format`.
- `src/FellowshipSim.UI/Build/`: `GearPicker.razor`, `HeroEditor.razor` (the Gear card, `RefreshFromAsync`, the `_pickerSlot`
  dialog), `BuildEditor.RemoveUnknown`.
- `src/FellowshipSim.UI/Pages/SimPageState.cs`: `UseBuild`, `HasBuildEdits`, `ImportProfile`.
- `src/FellowshipSim.Engine/Simc/SimcProfileEdits.cs`, `SimcProfileTokens.cs`.
- `src/FellowshipSim.UI/Services/ProfileStore.cs`: a saved build is its profile text.

## Work

1. `BagItem(int ItemId, int Tempers)` in `Core/Import`, and `CharacterBuild.Bag`, a list with one entry for each item ID.
2. The line `bag=<item>,id=<item id>,tempers=<count>`, once for each item. It has the checks of a gear line: the hero has the
   item, the name is the item's, and the tempers are within its maximum. A second line of one item replaces the first. A bag
   line changes no stat and no gear.
3. `SimcProfile.Format` writes the bag after the gear lines, by `GearKind` and then name. A sim's job keeps the lines, and they
   change no result.
4. Completions offer the key, the hero's items and the options. The language server and extension show no problem for the line.
5. `BuildEditor` operations: add, remove, set tempers, add every item worn, and remove all. `RemoveUnknown` drops an item the
   hero does not have and names it.
6. A **Bag** card on the Hero tab below **Gear**, in the pattern of the Gear card:
   - The items by slot kind, each with icon, codex tooltip, stats, a tempers stepper and a remove button. An item worn is marked.
   - **Add items** opens `GearPicker` in a mode that adds each item clicked and stays open, with a button for each slot kind.
     The tempers field of the picker applies to each item added.
   - **Add worn gear** and **Clear**.
   - The count of items in the card's head.
7. An import from a log adds the log's items to the bag of the new build. A refresh keeps the build's bag and adds the log's
   items, and the log's tempers replace an older entry's.
8. A saved, duplicated and renamed build keeps its bag. A share link has the worn gear alone, and the share panel says so.

## Done when

- A build with a bag of an item in every slot kind round-trips through `SimcProfile` and `ProfileStore`.
- The same sim with and without bag lines has an equal result for one seed.
- A refresh from a log keeps items the log does not have.
- A profile without a bag has the same text as before.
- Changing the bag marks the build as unsaved.
- The card works with the keyboard and at phone width.
