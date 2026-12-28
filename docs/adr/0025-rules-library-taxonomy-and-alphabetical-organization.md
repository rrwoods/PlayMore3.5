---
status: accepted
---

# Rules Library Taxonomy and Alphabetical Organization

`docs/rules/` separates discrete content catalogs (`content/`), systemic rules (`mechanics/`), and dedicated subsystem rules (`subsystems/`), organizing every content catalog (except `maneuvers/`) strictly alphabetically by name without sourcebook prefixes.

## Context

As primary sourcebooks were distilled, `docs/rules/` accumulated mixed organizational schemes: some catalogs were grouped by book, others by CR or item slot, and discrete content (powers, invocations, locations, organizations, deities, ACFs, class variants) was scattered across `content/`, `mechanics/`, and `subsystems/`. This forced agents and maintainers to know a rule's sourcebook before locating it and left duplicate entries across reprints.

## Decision

1. **Alphabetical-by-Name Organization (`content/`)**:
   - No `.md` files sit at the root of `docs/rules/content/`; every content kind lives in its own subdirectory.
   - All content subdirectories (except `maneuvers/`, which remains organized by martial discipline) are organized strictly alphabetically by entry name with no sourcebook abbreviations, no numeric file prefixes, and no sidecar files split by subsystem, setting, or tier (e.g. all cleric domains—core, setting, planar, and subsystem—live in one unified list of **Alphabetical Volumes**).
   - Multi-entry catalogs pack entries under the 300-line ceiling into **Alphabetical Volumes** (`<kind>-<start>-<end>.md`), where `<start>` and `<end>` use the **minimum number of characters needed to disambiguate** adjacent boundaries (going beyond 3–5 characters when necessary, and no more); single-file directories omit alphabet range suffixes. Sort keys and volume tokens strip trailing parenthetical/bracketed tags (e.g., `(CR ...)`, `(Inherited)`, `[General]`, `(*Book*)`) and leading `The `, fold diacritics to ASCII, and keep lowercase alphanumeric characters (`a-z0-9`) only (spaces and punctuation stripped).
   - **Prefix-stripped sorting**: Only when an entire directory's entries share a redundant kind-prefix, strip that prefix when computing sort order and `<start>-<end>` volume filenames while keeping the full canonical name in `### <Name>` headings. Never strip prefixes that apply to only a subset of a list (e.g., `Aspect of ` in `monsters/`, or `Ring of ` / `Rod of ` / `Staff of ` in `rings/`, `rods/`, and `staffs/`).
   - `classes/`, `prestige-classes/`, `substitution-levels/`, and `spell-lists/` use one file per entry (`<race>-paragon.md` for paragon classes). `alternative-class-features/`, `class-feature-variants/`, and `class-variants/` use **Alphabetical Volumes** (or a single named file when ≤ 300 lines).
2. **Same-Name Precedence**: When two printings share a name, the most recent 3.5e printing supersedes older/3.0e versions, leaving one canonical entry.
3. **`content/` vs. `subsystems/` vs. `mechanics/` Boundaries**:
   - `content/` owns **all** discrete selectable/enumerable game entities—including subsystem-unique catalogs (`soulmelds/`, `soulmeld-lists/`, `mysteries/`, `utterances/`, `recitations/`, `psionic-mantles/`, `power-lists/`, `maneuvers/`, `vestiges/`, `invocations/`, `infusions/`), as well as `items/mundane/`, `items/magic-items/` (using `properties/` rather than `abilities/` for armor/shields and weapons), `powers/`, `spells/epic/`, `domains/`, `locations/`, `organizations/`, `affiliations/`, `deities/`, `vehicles-and-strongholds/`, `alternative-class-features/`, `class-feature-variants/`, `substitution-levels/`, and `class-variants/` (entries that explicitly modify another class; standalone classes such as Urban Druid remain in `classes/`, and racial classes live in `classes/`).
   - `subsystems/` owns **only** systemic subsystem mechanics (how a subsystem works), placed directly under `subsystems/<subsystem>.md` or `subsystems/<subsystem>/*.md` with no `mechanics/` subfolder inside a subsystem directory. Non-subsystem areas (such as strongholds) never live in `subsystems/`.
   - `mechanics/` owns cross-cutting systemic rules (`great-wheel.md`, aging, cold effects on equipment, hidden spaces, creature subtypes, `skills/`, general deity/affiliation/relic rules) named by topic without book abbreviations.
4. **Formatting, Citations & Zero-Loss Relocation**:
   - Catalog entries omit narrative flavor, stray category `##` headers, `- **Status**:` lines, and `(p. X)` in `###` headings, recording provenance in `- **Source**: *<Book>*, p. <Page>` (marking web supplements with `(web supplement)`).
   - Cross-references use descriptive markdown link text without backticks or trailing page numbers.
   - Any consolidation, split, or relocation of `docs/rules/` files must verify zero lost headings/entries (accounting explicitly for intentional same-name merges), `RulesLibraryStructureTests` passing (`<= 300` lines), and `scripts/check-lf.ps1` passing.

## Consequences

- Progressive-disclosure lookups resolve by entity name rather than sourcebook.
- `RulesLibraryStructureTests` enforces the 300-line ceiling and the prohibition on root-level `.md` files in `docs/rules/content/`.
- Remaining cleanup items from the second `/grill-me` audit are staged for execution in the handoff document.
