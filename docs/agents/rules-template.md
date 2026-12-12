# Rules Template & Rubric

How to specify, arbitrate, and verify D&D 3.5e game rules in PlayMore35.

## The arbitration rule & progressive disclosure library (`docs/rules/`)

Unrecorded D&D 3.5e game rules are **Domain Specifications**, while verified citations recorded in `docs/rules/` are **Environmental Facts** (see `GLOSSARY.md`). Game rules originate exclusively from human-verified primary sources:
- **Primary Source Exclusivity**: Primary source PDFs in the reference library are the sole authoritative source of truth for all game rules and mechanics. When a requested sourcebook PDF is inaccessible, uncalibrated, or missing, immediately stop and surface the access issue to the user. All rules documentation and engine mechanics must derive directly from the primary source text or human arbitration.
- **Source Precedence Hierarchy**: When sources overlap or conflict, resolve according to:
  `Rules Compendium` > `Spell Compendium` > `Player's Handbook` / `Dungeon Master's Guide` / `Monster Manual` > all other 3.5e books (ask the human arbiter where a conflict exists) > all non-updated 3.0e books.
- **Model Blindness**: Treat model pretraining as blind to 3.5e mechanics; all rules awareness enters the engine through human arbitration and is persisted in `docs/rules/`.

### Directory layout

Do not bulk-load `docs/rules/` upfront. Query the filesystem for the specific file matching your task:

- `docs/rules/mechanics/`: Systemic 3.5e rules logic (e.g. `combat.md`, `stacking-and-modifiers.md`, `skills/`).
- `docs/rules/subsystems/`: Systemic subsystem mechanics only (e.g. `maneuvers.md`, `pact-magic.md`, `psionics/`), with no `mechanics/` subfolders and no discrete content catalogs.
- `docs/rules/content/`: Discrete content catalogs (including `PlayMore35/Resources/<stem>.json` mirrors and subsystem-unique catalogs such as `soulmelds/`, `mysteries/`, `utterances/`, `psionic-mantles/`, `power-lists/`). Stored under a `<kind>/` subfolder (no root `.md` files), in one unified list of **Alphabetical Volumes** (`<kind>-<start>-<end>.md`) under the 300-line ceiling (except `maneuvers/`, organized by discipline). Strip redundant kind-prefixes (`Ring of `, `Rod of `, `Staff of `) for sorting and volume filenames only when they apply to the entire list, and use the minimum letters needed to disambiguate `<start>-<end>` boundaries.

#### Zero-loss relocation & consolidation verification

Whenever `docs/rules/` files are consolidated, split, or relocated:
1. Verify heading/entry counts (`### <Name>`) before and after to confirm zero material was lost (accounting explicitly for intentional same-name merges).
2. Run `dotnet test --filter RulesLibraryStructureTests --blame-hang-timeout 15s` (`BypassSandbox: true`) to confirm the 300-line ceiling and directory invariants pass.
3. Run `scripts/check-lf.ps1` to confirm LF line endings are preserved.

### Rules lookup hierarchy & write-back workflow

When resolving 3.5e game rules, mechanics, or content citations, follow this three-step lookup sequence:

1. **In-Repo Rules Library (`docs/rules/`)**:
   - Query the relevant file in `docs/rules/mechanics/`, `docs/rules/subsystems/`, or `docs/rules/content/`.
   - **Populated citation (Reference Entry)**: If the entry contains a verified sourcebook, page number, and actionable mechanics without placeholder syntax, treat it as an **Environmental Fact** and use it directly.
2. **External Markdown Archive (`rules-md/`)**:
   - If the entry in `docs/rules/` is an unarbitrated Rules Skeleton or absent, inspect the external verbatim markdown mirror:  
     `C:/Users/rickr/Documents/D&D notes/resources/rules-md/<Book Name>/<Chapter or Section>.md` (see `docs/agents/sourcebooks.md`).
   - If the section exists in `rules-md/`, invoke the `/distill-rules` skill to resolve or register the schema, strip narrative fluff, and synthesize the canonical Reference Entry directly into `docs/rules/`. To crosscheck and sanity-check synthesized entries against `rules-md/`, invoke the `/verify-rules` skill. The verbatim markdown mirror serves as the complete point of truth for both distillation and verification.
3. **Primary Source PDF Extraction**:
   - If the section does not yet exist in `rules-md/`, execute the Three-Phase Conversion Procedure documented in `docs/agents/sourcebooks.md`:
     1. Calibrate page offset and detect text layer vs. scanned image.
     2. Run `tools/extract_sourcebook_pages.py` in `dnd_pdf` (`BypassSandbox: true`) to dump cleaned text blocks or render page PNGs to `scratch/`.
     3. Transcribe and author the clean, verbatim markdown file into `rules-md/<Book Name>/<Chapter or Section>.md`.
     4. Synthesize the canonical Reference Entry into `docs/rules/` (and clean up `scratch/`).
   - **Human Arbitration Boundary**: Human arbitration is reserved for rules dysfunctions, contradictory rules-as-written, genuine ambiguities, and table fiat per ADR-0001. When human arbitration provides a ruling or clarification, write both the citation and human-approved correction into `docs/rules/` immediately.

### 300-line growth threshold & splitting protocol

Every `.md` file under `docs/rules/` is capped at **300 lines** (enforced by `RulesLibraryStructureTests` in `PlayMore35.Tests`).
- When recording a citation pushes a file over 300 lines (or `RulesLibraryStructureTests` fails), **pause and initiate a `/grilling` session** with the human maintainer to decide the subgrouping(s).
- Once the subgrouping is agreed upon, replace `<stem>.md` with the directory `<stem>/` containing the agreed sub-files.

### Explicit modifier formulas over induced shortcuts

When an ability modifies an underlying system mechanic via an explicit formula (such as adjusting an effective level, bonus, or progression parameter), execute the full mechanical pipeline for every evaluation. Never replace the rule's explicit calculation with an informal pattern or mental shortcut induced from a few sample cases.

### Rules library authoring style

When writing or updating reference documents in `docs/rules/`:
- **Positive reference entry format**: Author entries as positive, structured reference documentation (**Reference Entries** and **Rules Skeletons** per `GLOSSARY.md` and ADR-0011). State active rules, formulas, and data properties directly, citing the primary sourcebook and page.
- **Tabletop vocabulary domain**: Write `docs/rules/` exclusively in the language of the sourcebooks and tabletop play. Describe how rules operate for characters and players (in-game choices, action economy, eligibility, and official 3.5e bonus types). Reserve software constructs—such as engine stat keys, C# types, and internal engine modifier categories—for resource catalogs and source code.
- **Implied rules inlining**: Inline implied rules directly into relevant domain mechanics files in standard tabletop language, formatted just like any other rule, with a parenthetical citation: `(implied by *<Sourcebook 1>*, p. <Page>, and *<Sourcebook 2>*, p. <Page>)`. See [Implied rules formalization and authoring](#implied-rules-formalization-and-authoring).
- **Deconstruct branching benefits**: Structure multi-part or conditional mechanics as dedicated sub-bullets under `- **Benefit**:`, isolating distinct prerequisites, conditions (such as adept vs. non-adept), and secondary outcomes (such as skill grants or recovery limits).
- **Complete operative mechanics (Self-contained, no more and no less)**: Detail the full mechanical gameplay rules so the entry is a self-contained rules reference that a player or agent can adjudicate without opening the sourcebook. Every rule must state its exact triggers/conditions, targets, numerical values/formulas, bonus types, action costs, durations, and failure/retry consequences—never use vague shorthand (such as "situational +2 bonuses", "various effects", or unexpanded summaries). Conversely, do not bloat entries with narrative flavor, designer commentary, or redundant restatement of universal core rules already documented in `docs/rules/mechanics/` (cross-reference instead).
- **Paired dysfunction templating**: When documenting rules dysfunctions, provide both the `- **Rules Dysfunction** (<tag>)` field detailing the contradiction in rules-as-written and the `- **Human-Approved Correction**` field detailing the human table ruling.
- **Retirement of task-list checklist syntax**: Task-list checklist syntax (`- [ ]`) is strictly retired across `docs/rules/`. Rules documentation serves purely as reference facts and schemas, not as an in-file task tracker. Use markdown section headings (`### <Name>`) and structured field lists instead of checkbox items.
- **Pure mechanics**: Restrict content to actionable mechanics: data properties, formulas, action types, prerequisite trees, associated skills or weapons, and stacking rules. Omit narrative flavor summaries to keep entries concise and files strictly within the 300-line cap.
- **Subsystem-specific scope**: Only document universal mechanics when a subsystem explicitly modifies or overrides baseline behavior. Rely on canonical core mechanics files (`docs/rules/mechanics/`) for standard action economy and combat rules.

### Implied rules formalization and authoring

An **Implied Rule** (see `GLOSSARY.md` and ADR-0020) is a systemic 3.5e game principle or constraint not explicitly codified in a single operative passage of the core rulebooks, but whose existence is logically presupposed by explicit rules, exceptions, or consequences.

#### 1. Evidentiary standard & boundaries
- **Presuppositional Proof**: Candidate implied rules must be supported by primary source text whose printed rules only make sense if the unwritten rule is true.
  - *Standard threshold*: At least two distinct primary source citations (or one primary citation plus an official errata/FAQ gloss) demonstrating consequences of the rule.
  - *Acceptable temporary state*: A single primary source rule explicitly carving out an exception from an unwritten general rule ("Unlike normal, you can...").
- **Table Fiat Boundary**: Unwritten rules lacking textual presupposition in primary sources are classified as **Table Fiat** or **House Rules** per ADR-0001, not Implied Rules.

#### 2. Inlining format & siting
- **Deepen before splitting**: Per ADR-0020, implied rules are inlined directly into the relevant domain mechanics file (`docs/rules/mechanics/` or `docs/rules/subsystems/`) alongside related written rules, avoiding siloed directories or registries.
- **Natural formatting**: Implied rules are formatted to look **just like any other rule**, maintaining the paragraph or bullet style of the surrounding section, with a parenthetical citation to supporting sources:
  `- A character cannot wield a two-handed weapon in one hand without a specialized ability or feature (implied by *Player's Handbook*, p. 113, and *Complete Warrior*, p. 158).`

#### 3. Step-by-step creation & arbitration workflow
1. **Discovery**: An unwritten premise or talked-around consequence is identified during planning, issue drafting, rules extraction, or during an interactive `/distill-rules` session.
2. **Evidence Supply (Human Arbiter)**: The human maintainer explicitly supplies the supporting primary source citations and quotes demonstrating where the sourcebooks talk around the rule.
3. **Draft Formulation (Agent)**: The agent drafts the inlined rule formulation in tabletop language, matching the section's format and attaching the parenthetical citations.
4. **Arbitration Gate (Human Arbiter)**: The human maintainer reviews and approves or refines the formulation. Prior to human confirmation, the candidate rule is an unarbitrated Domain Specification; once approved and written to `docs/rules/`, it functions as an Environmental Fact.
5. **Write-Back & Implementation**: The approved text is committed to `docs/rules/`. Implementation code and tests proceed test-first.

#### 4. Code and test citation syntax
Unit tests verifying an implied rule cite the rule title/topic and the rules library section anchor:
```csharp
// Source: Implied Rule: Two-Handed Weapons in One Hand (see docs/rules/mechanics/combat.md#wielding-weapons)
```

#### 5. Reversal accounting & evolution
Because unwritten rules rely on human interpretation of scattered consequences, maintainer understanding may evolve:
- **In-place updates**: Directly update or remove the inlined rule in `docs/rules/`, and refactor affected tests/code in the same commit.
- **Reversal Accounting**: The git commit and PR description must explicitly document what was flawed in the prior reasoning (per project design integrity rules).
- **Table Fiat Transition**: If an implied rule is determined not to be an implied core rule but the maintainer wishes to retain it as a table preference, recategorize it as Table Fiat / House Rule per ADR-0001.

#### 6. Engine modeling
Implied rules represent baseline 3.5e mechanics and are modeled as standard core mechanics in the C# engine without special runtime tags or speculative toggle plumbing.

### Rules reference schemas

Each content type has a dedicated progressive-disclosure schema under `docs/agents/schemas/`. Load only the schema matching your task:

| Content Type | Rules Library Target | Schema |
| :--- | :--- | :--- |
| **Maneuvers & Stances** | `docs/rules/content/maneuvers/` | [`docs/agents/schemas/maneuver.md`](schemas/maneuver.md) |
| **Feats** | `docs/rules/content/feats/` | [`docs/agents/schemas/feat.md`](schemas/feat.md) |
| **Vestiges** | `docs/rules/content/vestiges/` | [`docs/agents/schemas/vestige.md`](schemas/vestige.md) |
| **Skills** | `docs/rules/mechanics/` | [`docs/agents/schemas/skill.md`](schemas/skill.md) |
| **Weapons** | `docs/rules/content/weapons/` | [`docs/agents/schemas/weapon.md`](schemas/weapon.md) |
| **Armor & Shields** | `docs/rules/content/armor/` | [`docs/agents/schemas/armor.md`](schemas/armor.md) |
| **Races** | `docs/rules/content/races/` | [`docs/agents/schemas/race.md`](schemas/race.md) |
| **Base & NPC Classes** | `docs/rules/content/classes/<class>.md` | [`docs/agents/schemas/class.md`](schemas/class.md) |
| **Prestige Classes** | `docs/rules/content/prestige-classes/<class>.md` | [`docs/agents/schemas/class.md`](schemas/class.md) |
| **Monsters** | `docs/rules/content/monsters/` | [`docs/agents/schemas/monster.md`](schemas/monster.md) |
| **Templates** | `docs/rules/content/templates/` | [`docs/agents/schemas/template.md`](schemas/template.md) |
| **Spells** | `docs/rules/content/spells/` | [`docs/agents/schemas/spell.md`](schemas/spell.md) |
| **Spell Lists** | `docs/rules/content/spell-lists/` | [`docs/agents/schemas/spell.md`](schemas/spell.md#spell-lists) |
| **Magic Items** | `docs/rules/content/items/magic-items/` | [`docs/agents/schemas/magic-item.md`](schemas/magic-item.md) |

#### Compact Unarbitrated Stub Schema (General Rules Skeleton)

For general content catalogs awaiting arbitration (such as feats, items, equipment, and classes), use the compact unarbitrated stub schema:

```markdown
### <Name>
- **Status**: Unarbitrated Domain Specification
- **Source**: TODO
```

An unarbitrated entry retains `- **Status**: Unarbitrated Domain Specification` even if its primary source and page number are already identified (`- **Source**: <Sourcebook>, p. <Page>`). It only transitions to a full Reference Entry (omitting the Status line) once the actionable Environmental Facts (formulas, table progressions, or mechanics) are fully recorded.

When human arbitration confirms the primary source and mechanics, replace the Rules Skeleton with the full structured Reference Entry for that content type (citing the primary sourcebook and page, and detailing actionable Environmental Facts).

### Positive grilling & conversational protocol

When framing frontier questions and recommendations in `/grilling`, `/wayfinder`, or general chat:
- Focus questions on **engine representation and software architecture** (data modeling in `rules.json`, class hierarchies, seams, non-blocking warning badges).
- If a decision or recommendation hinges on a game rule that is still an unarbitrated Rules Skeleton or absent in `docs/rules/`, use this explicit positive recommendation token:
  `➡️ Recommendation: Defer until human arbitration provides the primary source citation for [Rule].`

## Issue / Spec template

Use this template when creating GitHub issues or drafting specs for rules, statistics, subsystems, feats, classes, or modifiers:

```markdown
# [RULES] <Subsystem / Feat / Statistic / Effect Name>

## 1. Summary
Brief description of the rule or capability being modeled in PlayMore35.

---

## 2. Rules Provenance (Mandatory Gate for ready-for-agent)
> Check `docs/rules/` first. If already populated, copy or link the verified citation here. If marked with an unarbitrated Rules Skeleton or absent, verify this section with the human arbiter and write the citation into `docs/rules/`.

- **Rules Library Target**: `<e.g., docs/rules/mechanics/combat.md or docs/rules/content/feats/>`
- **Primary Source**: `<Sourcebook Name>` (e.g., *Player's Handbook 3.5*, *Complete Warrior*, *Rules Compendium*)
- **Page Number(s)**: `p. <Number>`
- **Verbatim Rule Text / Quote**:
  > "<Insert verbatim rule text, or markdown transcript of screenshot provided by human arbiter>"
- **Official Errata / FAQ (if applicable)**: `<Errata text or "None">`
- **Human Arbitration & Table Fiat**:
  - *Interpretation*: `<Clarifications on ambiguities, stacking, or interaction with existing subsystems>`
  - *House Rules / Table Fiat*: `<Overrides or custom table rulings per ADR-0001 Enable, Don't Enforce>`

---

## 3. Engine Target & Representation
- **Data Definitions (`rules.json`)**:
  - `stats`: `<New or modified Statistics>`
  - `effects`: `<Modifiers, toggles, stacking categories>`
- **Subsystem & C# Classes**:
  - `<Engine classes or interfaces affected, e.g., Subsystems/PactMagic, CharacterChoices/Feat.cs>`
- **Advisory Warnings**:
  - `<Prerequisites or illegal condition checks to surface via non-blocking Warning Badges>`

---

## 4. Test Specifications
- **Unit Test Class**: `<e.g. PlayMore35.Tests/FeatTests.cs>`
- **Test Citation**: Every test method must include the citation comment directly above the test:
  ```csharp
  // Source: <Sourcebook Name>, p. <Number>
  [TestMethod]
  public void FeatName_CalculatesCorrectBonus_WhenConditionMet() { ... }
  ```

---

## 5. Scope Boundaries
- **In Scope**: `<Explicit list of mechanics covered>`
- **Anti-goals / Out of Scope**: `<Conflated mechanics, higher-tier abilities, or deferred variants>`
```

## Verification rubric

Use this checklist during triage, planning, and code review:

| Stage | Check | Pass Criteria |
| :--- | :--- | :--- |
| **Lookup / Triage** | **Source Verified & Recorded** | Check `docs/rules/` first. If an unarbitrated Rules Skeleton or missing, obtain exact sourcebook, page number, and quote from the human (or label `needs-info`) and record it in `docs/rules/`. |
| **Planning** | **Zero Extrapolation** | Implementation plan (`implementation_plan.md`) includes a `Rules Provenance` section reproducing the verified quote from `docs/rules/`. No mechanics are assumed from memory. Apply explicit modifier formulas; never substitute shortcuts induced from sample cases. |
| **Coding** | **Fidelity, Citations & Line Cap** | Code strictly models the quoted text. Unit tests cite book and page in comments. Updated `docs/rules/` files pass `RulesLibraryStructureTests` ($\le 300$ lines). |
| **Review** | **Spec Axis Review** | `/code-review` verifies the diff adheres strictly to the quoted text without unauthorized feature creep and that any newly arbitrated citation is persisted in `docs/rules/`. |

### Phase boundary enforcement

Enforce rules provenance at phase gates rather than relying on in-flight self-interception:
- **Spec Gate (`/to-spec`)**: A rules-bearing task cannot be marked `ready-for-agent` without Section 2 (Rules Provenance) completed with sourcebook, page number, and verbatim quote (either retrieved from a populated `docs/rules/` entry or newly confirmed by the maintainer and written to `docs/rules/`).
- **Modifier Types Integrity Gate**: When implementing an ability or catalog entry whose primary source specifies a bonus type missing from `ModifierTypes.All`, pause and request human arbitration: present the primary source citation, its verbatim stacking text, and propose adding the type to `PlayMore35.Effects.ModifierTypes` and `docs/rules/mechanics/stacking-and-modifiers.md`.
- **TDD Gate (`/tdd`)**: Every unit test verifying a game rule must cite the primary source in a comment directly above the test method (`// Source: <Sourcebook Name>, p. <Number>` or `// Source: Implied Rule: <Name> (see docs/rules/mechanics/<file>.md#<anchor>)`). If the citation is missing from `docs/rules/`, pause and request the source from the user before proceeding.
- **Review & Pre-commit Gate (`/code-review`, `git commit`)**: Audit all modified rules logic and `PlayMore35/Resources/*.json` entries strictly against the verified primary source quote in `docs/rules/` or the issue. Confirm that unit tests cite the primary source, that newly arbitrated citations were written to `docs/rules/`, and that no unarbitrated mechanical assumptions crept into the implementation.
