---
status: accepted
---

# Rules Dysfunction and Oversight Remediation and Tracking

## Context
D&D 3.5e rules-as-written (RAW) occasionally contain mechanical contradictions or unplayable edge cases ("rules dysfunctions", such as *Martial Study* granting an Initiator Level of $\lfloor\text{Character Level} / 2\rfloor$, which evaluates to 0 for a 1st-level character), as well as obvious editorial omissions, typos, or un-updated 3.0e remnants ("rules oversights", such as un-updated 3.0e skill names like *Wilderness Lore* or *Scry* in 3.0e classes without 3.5e errata). Resolving both requires explicit provenance distinguishing official text from human-approved corrections, while preserving future toggleability for table-specific house rules.

## Decision
1. **Explicit Remediation Documentation (Dysfunctions & Oversights)**:
   - Document RAW contradictions/deadlocks with `- **Rules Dysfunction** (\`dysfunction:<id>\`)` and obvious editorial omissions, typos, or un-updated 3.0e remnants with `- **Rules Oversight** (\`oversight:<id>\`)`, each paired with `- **Human-Approved Correction**`.
   - **Hybrid Siting for Systemic Oversights**: Define recurring/systemic oversights (such as 3.0e → 3.5e skill conversions) once in the relevant `docs/rules/mechanics/` or `docs/rules/subsystems/` file. In affected `docs/rules/content/` files, keep the printed RAW text and append a concise inline link at the end of the same line for obvious/unambiguous cases (e.g., `(see [Removed 3.0e Skills](...))`), reserving the full paired `- **Rules Oversight**` + `- **Human-Approved Correction**` sub-bullet for non-obvious or locally ambiguous cases.
2. **Human-Arbitration Gate**:
   - A systemic oversight rule/table requires human approval once (becoming an Environmental Fact once recorded in `docs/rules/`). Novel or locally ambiguous oversights and all new dysfunctions require per-case human approval before writing `- **Human-Approved Correction**`.
3. **Metadata Tagging & Pragmatic Parity**:
   - Catalog modifiers that implement a dysfunction fix or a discrete behavioral oversight override are tagged with metadata `"dysfunction": "<id>"` or `"oversight": "<id>"` (e.g. `"dysfunction": "martial-study-minimum-il"`).
   - Pure editorial or 3.0e name mappings (such as mapping *Pick Pocket* to *Sleight of Hand* in skill lists) are applied directly without speculative runtime toggles.
4. **Default Activation & Overlapping**:
   - The runtime applies human-approved corrections by default. Where multiple grants adjust the same underlying floor (such as *Martial Study* and *Martial Stance* each setting a minimum Initiator Level of 1), modifiers use non-stacking modifier type `internal` (`ModifierTypes.INTERNAL`).
   - House rule toggle machinery will read `"dysfunction"` / `"oversight"` metadata when configured without introducing speculative runtime branching prematurely.

## Consequences
- Maintains transparent rules provenance between RAW sourcebook text and human-approved corrections across both dysfunctions and oversights.
- Keeps `docs/rules/content/` files concise by centralizing systemic oversights in `mechanics/` or `subsystems/` with lightweight inline links.
- Lays the architectural groundwork for a future per-remediation house rule toggle system without speculative runtime branching.
