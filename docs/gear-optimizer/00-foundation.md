# 00. Base branch and shared types

Runs on `droptimizer` itself, before every other package. Read the [shared page](README.md) first.

## Goal

`droptimizer` has the current `main`, these pages, and the types packages 01 to 11 share.

## Work

1. Rebase `droptimizer` onto `upstream/main`. It has #159, with `GearItem.Armor`, `CharacterBuild.SheetArmor()` and full gear
   in every `profiles/winter-reset` profile.
2. Commit these pages.
3. Move the gear logic of `BuildEditor.SetGear` (`src/FellowshipSim.UI/Build/BuildEditor.cs`) into Core as
   `CharacterBuild.WearGear(IEnumerable<GearPiece> gear)`: the ordered list, `SetGearStats`, `MaxHealth = 0`,
   `StatsFromOldProfile = false`, the two relic IDs, the weapon ability and the Legendary IDs. `BuildEditor.SetGear` calls it.
4. Add `CharacterBuild.Copy()`, and use it in `BuildFinders.Copy`.
5. Add the types below, one per file.

### In `FellowshipSim.Core/Customization` (namespace `FellowshipSim.Core.Customization`)

```csharp
public enum ModifierKind { StatEnchant, GemPower, Glyph, Sigil, Aspect }

public readonly record struct Modifier(ModifierKind Kind, int Id);

public readonly record struct ModifierChange(Modifier Modifier, int Count);

public sealed record BuildChange(
    IReadOnlyList<GearPiece>? Gear = null,
    IReadOnlyList<ModifierChange>? Modifiers = null,
    IReadOnlyList<int>? SocketedGemIds = null,
    IReadOnlyList<int>? ProtectiveEnchantIds = null)
{
    public CharacterBuild ApplyTo(CharacterBuild build);
}
```

- `Modifier.Id` is the stat enchant, glyph or augmentation ID, or the `GemColor` as an int.
- `ModifierChange.Count` is above 0 to add and below 0 to remove. One stat enchant is 6 rating
  (`EnchantSlots.RatingPerStatEnchant`), one gem power is 100 (`GemItem.GearBonusPower`), and the others are one rank.
- `Gear` is the whole list worn. `SocketedGemIds` and `ProtectiveEnchantIds` replace the build's lists.
- `ApplyTo` returns a changed copy. It recounts `GemPower` when gems or gem power change, as `BuildEditor` does. A build with
  `GemPower` and no sockets or bonuses keeps its power and adds the change to it.

### In `FellowshipSim.Engine/Ranking` (namespace `FellowshipSim.Engine.Ranking`)

```csharp
public enum RankMeasure { Dps, Ehrps, Hps }

public sealed record RankStage(double TargetError, int MostFights, int MostSurvivors);

public sealed record RankOptions(IReadOnlyList<RankStage> Stages, RankMeasure Measure, int FullResults);

public sealed record RankCandidate(int Id, BuildChange Change);

public sealed record RankRequest(SimcProfile Base, SimSettings Settings, IReadOnlyList<RankCandidate> Candidates, RankOptions Options);

public sealed record RankRow(int? CandidateId, double Mean, double Margin, int Fights, int LastStage);

public sealed record RankStageReport(int Candidates, int Survivors, bool SurvivorLimitReached, long Fights);

public sealed record RankedResult(int? CandidateId, SimResult Result);

public sealed record RankResult(RankRow Base, IReadOnlyList<RankRow> Rows, IReadOnlyList<RankStageReport> Stages, IReadOnlyList<RankedResult> Results);

public sealed record RankProgress(int Stage, int Stages, long FightsDone, long FightsExpected);
```

- A `null` `CandidateId` is the base build.
- `RankOptions.For(Role role, bool incomingDamage)` gives the three stages of the shared page, with survivor limits of 500
  and 40 after stages 1 and 2, `FullResults` 10, and the role's measure. A tank with incoming damage off ranks by DPS.
- A stage's `MostFights` is 10,000, 20,000 and 100,000.

## Done when

- Picking and removing gear in `BuildEditor` gives the same build as before (`GearTests`, `BuildEditorTests`).
- For each hero's Winter Reset profile, `ApplyTo` with an empty change gives an equal profile text.
- Adding a modifier and removing it again gives an equal profile text, for each `ModifierKind`.
- Every type in `Ranking` round-trips through JSON with `SimChunks.Json`.
- The full test run's failures are the same as on `upstream/main`.
