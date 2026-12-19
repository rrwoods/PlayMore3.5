---
status: accepted
---

# Fair Use Posture and Non-Expressive Rules Distillation

## Context
`docs/rules/` stores D&D 3.5e mechanics, subsystem rules, and content specifications used by agents to implement and verify the rules engine, and is hosted in a public GitHub repository. While `mechanics/`, `subsystems/`, and most `content/` catalogs already use terse tables and formulas, two legal vulnerabilities emerged:

1. [`docs/agents/rules-template.md`](../agents/rules-template.md) framed `docs/rules/` as serving *"players learning the full mechanics of a rule without opening a sourcebook,"* which weakens U.S. copyright Fair Use Factor 1 (transformativeness) and Factor 4 (market substitution) under `17 U.S.C. § 107`.
2. Some `docs/rules/content/` files (notably `content/spells/` and `content/monsters/`, including non-SRD supplements) reproduced multi-sentence sourcebook prose near-verbatim, pulling otherwise uncopyrightable game mechanics back into copyrightable literary expression.

At the same time, PlayMore35 must satisfy two priorities:
- **Priority 1**: Give agents enough deterministic mechanical detail to implement and verify the rules engine while maintaining a rock-solid Fair Use / `17 U.S.C. § 102(b)` defense.
- **Priority 2**: Let human players brush up on the rules for what they are playing (including via terse UI summaries and a planned future in-app `docs/rules/` browser).

## Decision

1. **Pure `17 U.S.C. § 102(b)` + Fair Use (`§ 107`) Posture (No OGL v1.0a)**:
   - PlayMore35 does not adopt the Open Game License (OGL v1.0a), whose Section 15 attribution and Product Identity rules do not cover non-SRD 3.5e supplements.
   - Instead, the project relies on `17 U.S.C. § 102(b)` (game rules, mathematical formulas, modifier-stacking systems, and methods of play are not copyrightable) paired with `17 U.S.C. § 107` Fair Use for brief rules-term references and noncommercial software interoperability.
   - The repository root `LICENSE` uses **PolyForm Noncommercial 1.0.0** for PlayMore35's original code and documentation, paired with an explicit third-party IP and trademark disclaimer.

2. **Reframe `docs/rules/` as an Engineering Specification & Provenance Index**:
   - `docs/rules/` remains in the public repository (while verbatim sourcebook transcripts in `rules-md/` remain strictly external).
   - `docs/agents/rules-template.md` frames `docs/rules/` strictly as an engineering specification and provenance index for implementing and verifying the rules engine—removing any *"without opening a sourcebook"* framing.
   - Human brush-up during play (Priority 2) is served by keeping `docs/rules/` entries readable as terse mechanical cheat-sheets with `(Book, p. X)` pointers (for direct reading and the planned in-app browser) and surfacing terse mechanical summaries + `(Book, p. X)` pointers in the Live Companion UI, directing players to primary sourcebooks for full rules and narrative.

3. **Strict Non-Expressive Distillation Everywhere in `docs/rules/`**:
   - Multi-sentence sourcebook prose (verbatim or lightly paraphrased) is prohibited across all of `docs/rules/` (`mechanics/`, `subsystems/`, and `content/`).
   - Entries must express mechanics in original, structured mechanical primitives (triggers, targets, formulas, rounding, bonus types, durations, saves, caps) with full implementation precision.
   - Short inline term-of-art or exact-clause quotes (phrases or a single short clause) are permitted **only** where exact sourcebook wording resolves mechanical ambiguity. (`implementation_plan.md` artifacts are ephemeral and uncommitted.)
   - `PlayMore35/Resources/*.json` `description` fields follow the same terse, non-expressive mechanical summary standard.

4. **Diff Gates and Occasional Two-Stage Audits**:
   - Per-change enforcement runs through the `/code-review` documentation gate on `docs/rules/` diffs rather than heavy per-commit prose scanning across all 2,300+ files.
   - Existing `docs/rules/` files (including `content/spells/`, `content/monsters/`, etc.) are scoped for remediation via spec and tickets.
   - Occasional full-repo audits use a **two-stage triage**: a non-gating structural pre-filter script ranks/lists files containing multi-sentence non-bullet prose blocks as a triage queue (never as a deterministic pass/fail check), followed by agent judgment spot-checking against `rules-md/`.

## Considered Options
- **OGL v1.0a Dual Posture**: Rejected because OGL v1.0a imposes strict Section 15/Product Identity obligations and does not cover non-SRD supplements (*Tome of Magic*, *Rules Compendium*, *Spell Compendium*, *Tome of Battle*).
- **Externalizing Non-SRD `docs/rules/content/`**: Rejected because keeping distilled mechanical specs in the public repo preserves open engineering provenance and agent verifiability, provided entries remain strictly non-expressive under `§ 102(b)`.
- **Deterministic Prose-Copying Script on Every Commit**: Rejected because `docs/rules/` exceeds 2,300 files and regex/word-count heuristics cannot deterministically distinguish copied prose from original multi-sentence mechanical explanations without false positives and false negatives.

## Consequences
- `docs/agents/rules-template.md` and `docs/agents/gates.md` enforce strict non-expressive distillation on all new and modified `docs/rules/` entries.
- Remediation of existing `docs/rules/` files (such as `content/spells/` and `content/monsters/`) and creation of the non-gating structural pre-filter script will be tracked as dedicated work items.
- Commercial use of the repository is restricted by PolyForm Noncommercial 1.0.0, reinforcing Fair Use Factor 1 (noncommercial character).
