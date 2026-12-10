---
status: accepted
---

# Text-Trumps-Table Prestige Class Variants

## Context
In D&D 3.5e sourcebooks, several prestige classes have a discrepancy between their printed progression table and their class feature text regarding spellcasting or other subsystem advancement (for example, *Rainbow Servant* in *Complete Divine*, pp. 54–55, whose table grants 6/10 arcane spellcasting while its text grants 10/10). While the 3.5e Primary Source Rule states that text trumps table, many gaming tables rule that the printed table reflects the intended progression.

## Decision
1. **Parallel Selectable Entries**:
   - Each prestige class with a text-vs-table subsystem progression conflict is modeled as two separate selectable class definitions in the catalog (one following the text, one following the table) rather than a hidden per-class house-rule toggle.
2. **Canonical Identity vs. Display Name**:
   - Both entries carry an explicit parenthetical tag in their canonical `name` (e.g., `Rainbow Servant (Text: 10/10 spellcasting)` and `Rainbow Servant (Table: 6/10 spellcasting)`) so catalog lookups and saved character state remain unambiguous.
   - Non-picker UI (character sheet, level timeline) displays the unadorned `displayName` (e.g., `Rainbow Servant`), omitting the parenthetical.
3. **Uniform Subsystem & Conflict Scope**:
   - This applies uniformly across all subsystem-advancing prestige classes (spellcasting, manifesting, invocations, meldshaping, etc.) whenever text and table differ in progression rate or target casting/subsystem type.
4. **Rules Library Representation**:
   - `docs/rules/content/prestige-classes/<class>.md` remains a single file per prestige class, reproducing the printed table and verbatim text rule alongside a paired dysfunction/table-ruling block documenting both progressions.

## Consequences
- Players and DMs can choose either progression directly during character building without global toggle configuration.
- Existing and future class data consumers must respect `displayName` (when present) for sheet presentation while keying character progression on canonical `name`.
