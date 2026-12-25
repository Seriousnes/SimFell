# 01. Modifier capacity and `max_legendaries`

Branch `gear-01-capacity`. Needs 00. Read the [shared page](README.md) first.

## Goal

The number of modifiers a build holds comes from the gear it wears, in Core, and a build keeps to `max_legendaries`.

## Starting points

- `src/FellowshipSim.UI/Build/GearFit.cs`: a maximum flow over the kinds of modifier and the pieces that take them. Its armor
  pieces are the constant `EnchantSlots.ArmorPieces = 6`.
- `src/FellowshipSim.UI/Build/EnchantSlot.cs`: `EnchantSlot`, `EnchantSlots` and the limits per build.
- `src/FellowshipSim.UI/Build/BuildEditor.cs`: `Used`, `Distinct`, `Room`, `FitsGear`, `Limit`, `TotalLimit`, `Wear`.
- `src/FellowshipSim.UI/Build/HeroEditor.razor`: the counts, limits and tooltips of each card, from line 240 and line 688.
- `src/FellowshipSim.Engine/SimProfile.cs`: `SettingNames`, `Parse`, `Format` and `AllKeys` for a setting line.
- `tests/FellowshipSim.Tests/Services/EnchantSlotsTests.cs`.

## Work

1. Move `EnchantSlot`, `EnchantSlots` and `GearFit` to `src/FellowshipSim.Core/Customization/`, one type per file.
2. Add `GearCapacity(int ArmorPieces, int OtherPieces, bool Weapon)`, a `readonly record struct` in the same folder.
   `GearCapacity.Of(CharacterBuild)`:
   - The armor pieces are 7 less the Legendaries worn. An empty slot counts as a Regal piece.
   - A build with no gear lines has 6 armor pieces.
   - The other pieces are 7: Neck, Wrist, Ring 1, Ring 2, Relic 1, Relic 2 and Weapon.
3. `GearFit` and `EnchantSlots` take a `GearCapacity` in place of the `weapon` argument and the piece constants. The limits per
   build come from it: 2 of a kind on each piece that takes the kind.
4. Add `BuildModifiers` in the same folder, over a `CharacterBuild`:
   - `Used(EnchantSlot)` and `Distinct(EnchantSlot)`, moved from `BuildEditor`.
   - `All()`: each `Modifier` worn with its count.
   - `Options(string hero)`: every `Modifier` the hero can have, with its most ranks (`GameIcons.AugmentationMaxRanks`,
     `GameIcons.GlyphMaxRanks`).
   - `IReadOnlyList<ModifierChange> ToFit(GearCapacity, IReadOnlyDictionary<Modifier, double> values, bool fill)`: removes one of
     the lowest value at a time until the build fits, then, with `fill`, adds one of the highest positive value while one fits.
     Equal values go by kind and ID, so one input has one output.
5. Add the setting line `max_legendaries=<count>`, default 1, as `SimSettings.MaxLegendaries`. It is written when it differs
   from 1. A profile with more Legendaries is a problem, and the message has the count and the limit.
6. `SimPageState` keeps the setting, with a number field on the Advanced tab. `BuildEditor.Wear` with one Legendary too many
   takes off the Legendary worn first in slot order, and the slot is then empty.
7. The `.simc` completions and the VS Code extension know the line (`src/FellowshipSim.Engine/Simc/SimcProfileEdits.cs`).

## Done when

- Builds with gear and 0, 1, 2 and 3 Legendaries have 7, 6, 5 and 4 armor pieces.
- With no Legendary, a build with gear holds 14 aspect ranks, and 15 with a weapon.
- Every Winter Reset profile fits its own capacity.
- `ToFit` returns no change for a build that fits, with `fill` off, and a fitting build for each Winter Reset profile after
  one Legendary goes on in place of a Regal piece.
- The hero panel's counts, limits and tooltips use the same capacity.
- `max_legendaries=2` round-trips through `SimProfile`, and a build with two Legendaries is a problem at the default.
