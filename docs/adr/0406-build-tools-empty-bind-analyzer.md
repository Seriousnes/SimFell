# 0406. An empty Bind is a build error, and `#pragma warning disable` keeps an intentional one

Status: Accepted

## Context

- A talent, augmentation (aspect, sigil, protective enchant), glyph, legendary and relic passive has its mechanic in
  `Bind(Hero)`: the abstract `Bind` of `Talent`, `Augmentation`, `Glyph`, `Legendary` and `RelicPassive`. A class with an
  empty `Bind` compiles and does nothing in a sim.
- `ProtectiveEnchant` had `public override void Bind(Hero hero) { }`, so a protective enchant with no `Bind` of its own
  compiled. The Stag declared its auras and did nothing in a sim (ADR 0401). Helena's Master of War had an empty `Bind`
  (ADR 0402).
- `FellowshipSim.Core.Generators` is an analyzer of every `FellowshipSim.Core` build. `FellowshipSim.Codex.Generators`
  is one only in a build with `RegenerateCodex=true` (ADR 0265), and its `CODEX` IDs are the Codex generators'.

## Decision

- **The analyzer.** `EmptyBindAnalyzer` in `FellowshipSim.Core.Generators` has two errors, the first IDs of the series
  `SIMFELL`, category `Content`, in its `AnalyzerReleases.Unshipped.md`. A Bind hook is an instance method named `Bind`
  that is abstract, virtual or an override, or implements an interface's `Bind`. The analyzer reads the hook by its
  declaration alone, so a new game-content type with a `Bind` hook has the rules with no list to change.
  - `SIMFELL001`: a Bind hook with a body is empty. An empty body is a block of empty statements and bare `return`
    statements, or an expression body assigning an identifier or a literal to the discard `_`. The error is at the
    method's name.
  - `SIMFELL002`: a non-abstract class declares no Bind hook, and the nearest Bind hook of its base classes has an empty
    body. The error is at the class's name. A base class's empty `Bind` with `SIMFELL001` disabled still gives each class
    deriving from it this error.
- **An intentional empty Bind.** `#pragma warning disable SIMFELL001` and `#pragma warning restore SIMFELL001` around the
  method keep it. The reason is in the hero's `NOTES.md`, under "Talents with an empty Bind", or in this ADR for a class
  of no hero.
- **`ProtectiveEnchant`** declares no `Bind`. `Augmentation.Bind` is abstract for every protective enchant, so a
  protective enchant with no `Bind` is error CS0534.
- **Covetous Greed** keeps an empty `Bind`. Its mechanic is `RelicPassive.GemPowerMultiplier`, which `HeroImporter` reads
  for the gear's gem power (ADR 0106).
- **The empty Binds of talents** are each in their hero's `NOTES.md`: Shield Mastery (Helena), Debilitating Vortex and
  Slipstream (Meiko), Rowdy Rootsap (Sylvie) and Imposing Presence (Xavian). Slipstream's mechanic is enemy movement
  speed, and the engine has no enemy movement. The other four reduce an enemy's attack speed or a cooldown, and the
  engine has no enemy attack speed and no formula for Shield Mastery's cooldown reduction.
- **Tests.** `EmptyBindAnalyzerTests` compiles source with the analyzer: an empty override, an empty override in an
  abstract base class, an empty virtual `Bind`, an empty interface `Bind` and a discard expression body are
  `SIMFELL001`; a class inheriting an empty `Bind` is `SIMFELL002`; a `Bind` with a
  statement, an abstract `Bind`, a non-virtual `Bind` and a `Bind` inside `#pragma warning disable SIMFELL001` are no
  error.
