---
name: implement-class
description: Implement a new base, prestige, or NPC class, or finish an existing class in classes.json.
---

# Implement Class

Applies only to base, prestige, and NPC classes in `PlayMore35/Resources/classes.json` (excluding ACFs, substitution levels, class variants, and monster classes).

---

## Step 1: Verify Rules Prerequisite & Audit Existing JSON

1. Locate `docs/rules/content/classes/<class>.md` or `docs/rules/content/prestige-classes/<class>.md`.
2. Verify it is a complete Reference Entry (verified sourcebook/page, actionable mechanics, zero `Unarbitrated Domain Specification` or `TODO` markers). If missing or incomplete, **stop immediately** and report which rules entries must be distilled first.
3. Check `PlayMore35/Resources/classes.json` for an existing entry. If present, audit it in full against `docs/rules/`: chassis, every level's features, discrepancies or outdated JSON patterns, missing features, and subsystem wiring.

**Done when**: The rules doc is verified complete and every chassis field and feature from level 1 to max level is accounted for (with an audit diff if the class already exists).

---

## Step 2: Engine, Subsystem & Catalog Gap Analysis (Gate 1)

Inspect the live C# schema (see [Live Schema Pointers](#live-schema-pointers)), `docs/agents/subsystems.md`, and referenced catalogs in `PlayMore35/Resources/*.json`.

Classify every chassis field, prerequisite, class feature, and cross-catalog dependency:

| Tier | Criteria |
| :--- | :--- |
| **Pure JSON** | Fully expressible with current engine primitives and catalogs (including narrative/DM-adjudicated features modeled as text-only `effects`). |
| **Small Extension** | Needs a targeted C# engine/subsystem update, a new `ModifierType` (subject to the Modifier Types Integrity Gate in `docs/agents/rules-template.md`), or a small cross-catalog addition (e.g., a missing bonus feat or shared stat). |
| **Blocker** | Needs a brand-new subsystem, a major engine/architectural capability, or a bulk catalog (e.g., a full spell or power list). |

### Gate 1 (Hard Stop)
- **Any Blocker present (all-or-nothing)**: Present the complete Gap Analysis report detailing each blocker, hand off to `/grill-me` or GitHub issue planning, and leave `classes.json` untouched.
- **Zero Blockers**: Present the Gap Analysis summary (each feature's tier, any existing-class audit findings, and any proposed **Small Extension** scope) and **wait for explicit user approval** before Step 3.

**Done when**: Every feature is classified, zero Blockers exist, and the user has approved the gap analysis and any planned C# or cross-catalog extensions.

---

## Step 3: Feature-by-Feature JSON Proposal (Gate 2)

Present the proposed configuration for human verification:

1. **Class Chassis & Subsystems**: Show the exact proposed top-level `CharacterClass` JSON and `subsystems` wiring (for existing classes, highlight changes from the current entry).
2. **Per-Feature Proposals (Grouped by Level)**: For every level and class feature, show:
   - The **exact proposed JSON block** (`ClassFeature`), following the lowercase naming convention in `CODING_STANDARDS.md`.
   - A brief **mechanical mapping note** citing `docs/rules/` (flagging narrative/DM-adjudicated text-only `effects` and, for existing classes, whether each feature is added, updated, or unchanged).
3. **Small Cross-Catalog Additions** (if approved in Gate 1): Show the exact proposed JSON blocks for any other `PlayMore35/Resources/*.json` files.

### Gate 2 (Hard Stop)
**Wait for explicit user approval** (revising any requested blocks) before modifying any file.

**Done when**: Every chassis field, level, class feature, and cross-catalog addition has an approved exact JSON block.

---

## Step 4: Implement & Verify

Execute only after Gate 2 approval:

1. **Small C# Extensions (if any)**: Follow `tdd`, `CODING_STANDARDS.md`, and `docs/agents/subsystems.md` invariants (zero class-name literacy in core engine code).
2. **JSON Configuration**: Apply the approved edits to `PlayMore35/Resources/classes.json` and any approved cross-catalog files.
3. **Class Verification Tests**: Add or update unit tests verifying deserialization from `classes.json` and key mechanical behaviors (chassis progression, prerequisites, effects/flags/choices/slots, subsystem wiring). Cite primary sources on every rules-verifying test per `docs/agents/rules-template.md`.
4. **Tests & Pre-Commit Gates**: Run targeted tests, then the full `dotnet test` suite, and satisfy `docs/agents/gates.md`.
5. **Stop Before Committing**: Summarize the C# changes, JSON updates, and test results, leaving changes uncommitted for human review, `/code-review`, or commit.

**Done when**: All tests and `docs/agents/gates.md` checks pass, changes remain uncommitted, and the summary is presented.

---

## Live Schema Pointers

Read the live C# constructors directly to determine JSON keys and schema:
- **Class & Features**: `PlayMore35/CharacterChoices/CharacterClass.cs`, `PlayMore35/CharacterChoices/ClassFeature.cs`, `PlayMore35/CharacterChoices/ChoiceDescriptor.cs`
- **Effects, Flags, Modifiers & Proficiencies**: `PlayMore35/Effects/Effect.cs`, `PlayMore35/Effects/FlagDefinition.cs`, `PlayMore35/Effects/ModifierTypes.cs`, `PlayMore35/Effects/AttackMatcher.cs`
- **Prerequisites**: `PlayMore35/Global/ClassPrerequisiteEvaluator.cs`
- **Subsystems**: `PlayMore35/Subsystems/SubsystemEngine.cs`, `PlayMore35/Subsystems/SubsystemDefinition.cs`, `PlayMore35/Subsystems/SubsystemVerbPipeline.cs`, `PlayMore35/Subsystems/SubsystemSlotGroup.cs`
- **Live Examples**: `PlayMore35/Resources/classes.json`
