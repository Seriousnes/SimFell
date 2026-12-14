# 0398. Game entities have the codex's tooltip card, with the build's stats, talents and legendary

Status: Accepted

## Context

- codex.fellowshipanalyzer.com has a self-contained HTML tooltip card for each entity at
  `api/<type>/<id>/tooltip`. The card's request is the body of a `QUERY`, as JSON, and each entity type has its own
  request record in `FellowshipAnalyzer.Codex.SDK` (`Fellowship.SDK.Client`, `<Type>TooltipRequest`).
- An ability's and an effect's request has `Hero` and `Stats`. The codex computes each "% of <attribute>" coefficient
  of the card from the stats: Amend Fate's "787.5% of Intellect" is "35,437 - 43,312" at 5,000 Intellect.
- An ability's request has `ChangedBy`, a list of `ChangeSource`s (an entity type and an id). The codex applies each
  talent's and legendary power's changes aimed at the ability to the card: Bursting Ice is "448 - 547" at 1,000
  Intellect, and "582 - 712" with talent 193. A change with a held effect in `While` applies with that effect alone. A
  source the codex has no record of is a 400.
- The codex answers a `QUERY` from any origin (`Access-Control-Allow-Origin: *`).
- Every tooltip of the app is in `wwwroot/tooltip`'s bubble, in each frame's `Shared/TooltipLayer` (`TooltipTests`).

## Decision

- **The anchor.** An element with a card has `data-codex-tooltip`, the card's address, and `data-codex-request`, its
  request's JSON (`Shared/CodexTooltip`, `CodexTooltip.Attributes`). The address is `CodexAddresses.Tooltip` of the
  request record's entity type (`TooltipRequestTypes.TypeOf`) under `CodexAddresses.Origin`.
- **The request.** `Shared/CodexTooltipJson` is a source-generated JSON context of the request records, with the web
  defaults and no null property, so the browser app's trimmed AOT build has each record's serializer.
  `Build/CodexTooltips` writes each type's request:
  - an ability: the hero, and the build's totals in `Stats` as ratings (`BuildEditor.TotalMainStat` under the hero's
    main stat, `TotalStamina`, and `TotalRating` of Critical Strike, Haste, Expertise and Spirit), each rounded to a
    whole number, and the build's change sources in `ChangedBy` (`CodexTooltips.ChangedBy`): each picked talent, and
    the legendary power of each legendary item with an engine class (`Catalog.CreateLegendary`,
    `Legendary.LegendaryPowerId`);
  - an item: the hero, the item level and the tempers;
  - a glyph: its rank as `EquippedTier`;
  - a stat enchant: the hero;
  - a talent, an aspect, a sigil, a protective enchant and a gem: the id alone.
- **The stat names.** `Core/Import/AttributeNames` has the game's attribute names, and `AttributeNames.Of` a main stat's
  name. `CharacterReader` reads a combat log's gear attributes by the same names.
- **The bubble.** `tooltip.js` fetches an anchor's card with a `QUERY`, keeps each card by address and request, and
  paints it in a shadow root in the bubble, with the bubble's class `codex` (no padding, border, background or arrow).
  The card's root-relative addresses are the codex's. Until the card is in, the bubble has the anchor's
  `data-tooltip` text; a card the codex does not answer leaves that text.
- **The anchors.**
  - The Build page: each talent, the gear slots' icons and the gear picker's item icons (the slot's tempers), the stat
    enchants', aspects', sigils', glyphs', protective enchants' and gems' icons.
  - The APL Editor: each action's ability name. `AplName.AbilityId` is the ability's game ID, for an ability of
    `GameIcons.Abilities`. The stats and change sources are the Sim page's build when its hero is the list's hero.
