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
   - All content subdirectories (except `maneuvers/`, which remains organized by martial discipline) are organized strictly alphabetically by entry name with no sourcebook abbreviations and no numeric file prefixes.
   - Multi-entry catalogs pack entries under the 300-line ceiling into `<prefix>-<start>-<end>.md`; single-file directories omit alphabet range suffixes.
   - `classes/`, `prestige-classes/`, `class-variants/`, `substitution-levels/`, and `spell-lists/` use one file per entry (`<race>-paragon.md` for paragon classes).
2. **Same-Name Precedence**: When two printings share a name, the most recent 3.5e printing supersedes older/3.0e versions, leaving one canonical entry.
3. **`content/` vs. `subsystems/` vs. `mechanics/` Boundaries**:
   - `content/` owns all discrete game entities, including `items/mundane/`, `items/magic-items/` (using `properties/` rather than `abilities/` for armor/shields and weapons), `powers/`, `invocations/`, `spells/epic/`, `domains/`, `infusions/`, `locations/`, `organizations/`, `affiliations/`, `deities/`, `alternate-class-features/`, `substitution-levels/`, and `class-variants/` (entries that explicitly modify another class; standalone classes such as Urban Druid remain in `classes/`).
   - `subsystems/` owns systemic subsystem mechanics plus subsystem-unique catalogs (`soulmelds`, `mysteries`, `utterances`, `mantles`, `power-lists`), organized alphabetically without book abbreviations.
   - `mechanics/` owns systemic rules (`great-wheel.md`, aging, cold effects on equipment, hidden spaces, general deity/affiliation/relic rules) named by topic without book abbreviations.
4. **Formatting & Citations**:
   - Catalog entries omit narrative flavor, stray category `##` headers, `- **Status**:` lines, and `(p. X)` in `###` headings, recording provenance in `- **Source**: *<Book>*, p. <Page>` (marking web supplements with `(web supplement)`).
   - Cross-references use descriptive markdown link text without backticks or trailing page numbers.

## Consequences

- Progressive-disclosure lookups resolve by entity name rather than sourcebook.
- `RulesLibraryStructureTests` enforces the 300-line ceiling and the prohibition on root-level `.md` files in `docs/rules/content/`.
- Remaining cleanup items from the second `/grill-me` audit are staged for execution in the handoff document.
