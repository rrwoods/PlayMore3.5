# Rules Library Specification & Verification Rubric

Authoritative specification for organizing, authoring, and verifying D&D 3.5e rules in `docs/rules/`.

For the Rules Arbitration Invariant (Primary Source Exclusivity, Model Blindness, and Two-State Resolution), see [`AGENTS.md`](../../AGENTS.md). When drafting a rules GitHub issue or spec, use [`docs/agents/rules-issue-template.md`](rules-issue-template.md). When formalizing an unwritten presupposed rule, follow [`docs/agents/implied-rules.md`](implied-rules.md).

## Source Precedence Hierarchy

When primary sources overlap or conflict, resolve according to:
`Rules Compendium` > `Spell Compendium` > `Player's Handbook` / `Dungeon Master's Guide` / `Monster Manual` > all other 3.5e books (ask the human arbiter where a conflict exists) > all non-updated 3.0e books.

---

## `docs/rules/` Organization Specification

Do not bulk-load `docs/rules/` upfront. Query the filesystem for the specific file matching your task. Every `.md` file under `docs/rules/` is capped at **300 lines** (verified by `scripts/check-rules-library.ps1` when `docs/rules/` changes).

### 1. Top-level directory boundaries

| Directory | Owns | Excludes |
| :--- | :--- | :--- |
| `docs/rules/mechanics/` | General rules of the game: core mechanics, variant/optional *system* rules, universal combat/skill/economy/creation rules, and general rules for non-subsystem mechanics (e.g., `affiliations/`, `strongholds/`, `legacy-items/`, `monster-classes.md`, `skill-tricks.md`). | Discrete selectable/enumerable entity catalogs; subsystem-specific rules. |
| `docs/rules/subsystems/` | General rules for how each magic/martial/special subsystem works, including how that subsystem handles feats, magic items, or monsters (e.g., `psionics/psionic-feats.md`, `incarnum/magic-item-rules.md`). | `mechanics/` subfolders; discrete selectable entity catalogs (spells, powers, maneuvers, vestiges, soulmelds, mysteries, utterances, invocations). |
| `docs/rules/content/` | Discrete selectable or enumerable game entities (including `PlayMore35/Resources/<stem>.json` mirrors and subsystem-unique catalogs). | Loose root `.md` files in `content/` or `content/items/`; general game/subsystem rules (link to `mechanics/` or `subsystems/` instead). |

### 2. Filename & subdirectory conventions

- **`mechanics/`**:
  - Use flat `<topic>.md` when ≤ 300 lines (e.g., `combat.md`, `monster-classes.md`, `skill-tricks.md`).
  - Split into `<topic>/<subtopic>.md` when exceeding 300 lines or for multi-file systems (`affiliations/`, `legacy-items/`, `movement/`, `skills/`, `strongholds/`, `variants/`).
  - Place setting-specific mechanics under `settings/<setting>/<topic>.md` (e.g., `settings/dragonlance/class-modifications.md`, `settings/eberron/`, `settings/forgotten-realms/`, `settings/ghostwalk/`, `settings/rokugan/`), omitting redundant `<setting>-` filename prefixes.
  - Name files by topic or `<subtopic>` (or alphabetical range for reference tables) using lowercase kebab-case. Never use `-1`/`-2` numbered splits or sourcebook-acronym prefixes.

- **`subsystems/`**:
  - Use a single flat `<subsystem>.md` when ≤ 300 lines (e.g., `invocations.md`, `maneuvers.md`, `mythals.md`, `pact-magic.md`, `regency.md`, `shadow-magic.md`, `truenaming.md`).
  - Split into `<subsystem>/<topic>.md` (with `overview.md` + topic files) only when exceeding 300 lines (e.g., `incarnum/`, `psionics/`, `spellcasting/`).

- **`content/`**:
  Every leaf directory under `content/` follows exactly **one** of four canonical patterns (no sourcebook-acronym prefixes and no subsystem/tier sidecar files):
  1. **Alphabetical Volumes** (`<prefix>-<start>-<end>.md`, or `<prefix>-<token>.md` for single-entry volumes): Standard for multi-file catalogs (e.g., `feats/`, `monsters/`, `monster-classes/`, `spells/`, `items/magic-items/*`, `items/mundane/`).
     - Strip redundant kind-prefixes for sorting and filenames only when they apply to the entire list (never in mixed-name directories like `rings/`, `rods/`, or `staffs/`); ignore leading articles (`The `) when computing sort keys and volume tokens.
     - Normalize `###` headings for sorting and `<start>`/`<end>` tokens by stripping trailing parenthetical/bracketed tags (e.g., `(CR ...)`, `(Inherited)`, `[General]`, `(*Book*)`), folding diacritics to ASCII, converting trailing Roman numerals (`I`–`IX`) to Arabic digits (so e.g. `Summon Monster IX` sorts as `summonmonster9`), and keeping lowercase alphanumeric characters (`a-z0-9`) only (spaces and punctuation stripped).
     - Use a 1-letter baseline where unambiguous, extending colliding pairs (`start == end` within a volume, `end == next.start` across adjacent volumes, or where one token is a strict prefix of the other—`end` starting with `start` within a volume or `next.start` starting with `end` across adjacent volumes) until they differ and neither is a prefix of the other (allowing `start == firstNorm` within a volume or `end == lastNorm` across adjacent volumes only when the shorter entry's entire normalized name has no more letters and is a full prefix of the longer entry; use a single-token filename `<prefix>-<token>.md` when `firstNorm == lastNorm`).
     - Entries within and across volumes must be sorted strictly by their normalized keys, multi-entry volumes must satisfy `start < end` (ordinal), adjacent volumes must satisfy `end < next.start` (ordinal), and `start`/`end` must be prefixes of the volume's first/last normalized `###` headings.
  2. **Per-discipline** (`<discipline>.md`): `maneuvers/` only.
  3. **Per-entity / per-list** (`<name>.md`): `classes/`, `prestige-classes/`, `substitution-levels/`, `spell-lists/`, `power-lists/`.
  4. **Single named file** (`<kind>.md` inside `<kind>/`): For self-contained catalogs ≤ 300 lines (e.g., `armor-extras/armor-extras.md`, `diseases/diseases.md`, `psionic-mantles/psionic-mantles.md`, `items/item-kits/item-kits.md`, `items/services/services.md`, `items/magic-items/domain-staffs/domain-staffs.md`). When a single-file catalog exceeds 300 lines, transition it to Alphabetical Volumes.

### 3. Splitting & zero-loss relocation protocol

- **300-line split**: When recording a citation pushes a file over 300 lines (or `scripts/check-rules-library.ps1` fails), pause and initiate a `/grilling` session with the human maintainer to agree on the subgroupings, then split `<stem>.md` into `<stem>/` (or Alphabetical Volumes for `content/`).
- **`spells-fox-fur.md` invariant**: Whenever reorganizing `docs/rules/content/spells/`, always preserve a volume starting with *Fox's Cunning* and ending with *Furnace Within* (`spells-fox-fur.md`). If a future change pushes `spells-fox-fur.md` past 300 lines, raise the global line cap in `scripts/check-rules-library.ps1` (and this spec) to 350 rather than splitting it.
- **Zero-loss verification**: Whenever `docs/rules/` files are consolidated, split, or relocated:
  1. Verify heading/entry counts (`### <Name>`) before and after to confirm zero material was lost (accounting explicitly for intentional same-name merges).
  2. Run `scripts/check-rules-library.ps1`.
  3. Run `scripts/check-lf.ps1` to confirm LF line endings.

---

## Authoring Standards (Engineering Specification & Non-Expressive Distillation)

Every document in `docs/rules/` is an **engineering specification and provenance index** for implementing and verifying the rules engine (see [ADR-0029](../adr/0029-fair-use-and-non-expressive-rules-distillation.md)). While its terse mechanical summaries and `(Book, p. X)` pointers also let humans brush up on mechanics during play, `docs/rules/` is **not** a substitute for primary sourcebooks—direct players to primary sourcebooks for full rules and narrative context.

- **Agent-verifiable mechanical precision**: State exact triggers/conditions, targets, prerequisites, numerical values/formulas, **rounding direction** (e.g., round down/up, minimum 1), **bonus types and stacking/override rules**, **boundary cases** (e.g., level 0, 0-rank, minimum/maximum caps), **action economy**, **durations**, and **failure/retry consequences**. Never use vague shorthand ("situational +2", "various effects", or unexpanded summaries). When an ability modifies a system mechanic via an explicit formula, state and execute the full formula—never substitute an informal pattern induced from sample cases.
- **Strict non-expressive distillation (`17 U.S.C. § 102(b)`)**: Express all mechanics in original, structured mechanical primitives (bulleted rules, formulas, and inline progression tables) using tabletop vocabulary without leaking C# types, `rules.json` stat keys, or internal engine categories. **Multi-sentence sourcebook prose (verbatim or lightly paraphrased) is prohibited** across all of `docs/rules/`. Short inline term-of-art or exact-clause quotes (a phrase or single short clause) are permitted *only* where exact wording resolves mechanical ambiguity. Include concise worked examples whenever a formula, scaling rule, or interaction is non-obvious.
- **Pure mechanics, zero lore bloat**: Omit narrative flavor text and designer commentary so files stay crisp and within the 300-line cap. Document subsystem rules only where the subsystem defines or overrides baseline behavior.
- **Structured Reference Entries & Rules Skeletons**: Format entries as positive structured reference blocks (`### <Name>`) citing sourcebook and page. Group multi-part or conditional mechanics as dedicated sub-bullets under `- **Benefit**:` (isolating prerequisites, conditions, and secondary outcomes). Never use task-list checkboxes (`- [ ]`).
- **Escape literal square brackets**: Escape both brackets (`\[...\]`) in prose and headings whenever using literal square brackets (such as spell descriptors or `\[Sorcerer only\]`) outside inline code spans and markdown links.
- **Cross-reference links over bare page parentheticals**: When referencing another rule, table, feat, or spell already in `docs/rules/`, link the text with a relative markdown link (and `#section-anchor` for subsections) instead of `(p. X)`. Keep source-provenance citations on a rule's own heading/entry, and use `(Book, p. X)` as a fallback only when the target is not yet distilled.
- **Link creature types and subtypes instead of repeating standard traits**: When a template, monster, race, or class feature grants standard creature type or subtype traits defined in [`creature-types.md`](../rules/mechanics/creature-types.md) or [`creature-subtypes.md`](../rules/mechanics/creature-subtypes.md), link directly to the type or subtype section rather than re-listing its standard immunities and traits. State only entry-specific additions, overrides, or exceptions inline.
- **Paired remediation templating (dysfunctions & oversights)**: Per [ADR-0012](../adr/0012-rules-dysfunction-remediation-and-tracking.md), document RAW contradictions with `- **Rules Dysfunction** (\`dysfunction:<id>\`)` and obvious editorial omissions, typos, or un-updated 3.0e remnants with `- **Rules Oversight** (\`oversight:<id>\`)`, each paired with `- **Human-Approved Correction**` (requires human approval for novel cases, or once for a systemic table). For systemic oversights defined in `mechanics/` or `subsystems/`, keep printed RAW text in `content/` and append a concise inline link at the end of the line for obvious cases (e.g., `(see [Removed 3.0e Skills](...))`), using the full paired sub-bullet only for non-obvious or locally ambiguous cases.
- **Implied rules inlining**: Inline presupposed rules into the relevant `mechanics/` or `subsystems/` file in normal prose/bullet style with `(implied by *<Sourcebook 1>*, p. <Page>, and *<Sourcebook 2>*, p. <Page>)` per [`implied-rules.md`](implied-rules.md).

---

## Rules Lookup & Write-Back Workflow

1. **In-Repo Rules Library (`docs/rules/`)**: Query the matching file in `mechanics/`, `subsystems/`, or `content/`. A populated **Reference Entry** (verified sourcebook, page, actionable mechanics, no `TODO`/stub markers) is an **Environmental Fact**—use it directly.
2. **External Markdown Archive (`rules-md/`)**: If the entry is an unarbitrated **Rules Skeleton** or absent, inspect `<rules-md>/<Book Name>/<Chapter or Section>.md` (see [`sourcebooks.md`](sourcebooks.md)). Strip narrative fluff, synthesize the canonical Reference Entry into `docs/rules/`, and cross-check it against `rules-md/`.
3. **Primary Source PDF Extraction**: If absent from `rules-md/`, extract and transcribe the verbatim section into `rules-md/` per [`sourcebooks.md`](sourcebooks.md), then synthesize into `docs/rules/`. Reserve human arbitration for dysfunctions, RAW contradictions, genuine ambiguities, and table fiat (ADR-0001).

### Compact Unarbitrated Stub Schema (Rules Skeleton)

```markdown
### <Name>
- **Status**: Unarbitrated Domain Specification
- **Source**: TODO
```

Retain `- **Status**: Unarbitrated Domain Specification` even if sourcebook and page are known (`- **Source**: *<Book>*, p. <Page>`), removing it only once all actionable mechanics are recorded.

### Positive Grilling Protocol

When framing frontier questions in `/grilling` or chat, focus on **engine representation and software architecture**. Before citing or reasoning from 3.5e mechanics for any class, feature, feat, or spell named as a design example, look up its `docs/rules/` entry in the initial research batch (following the workflow above). Whenever a decision hinges on an unarbitrated Rules Skeleton or absent rule, use:
`➡️ Recommendation: Defer until human arbitration provides the primary source citation for [Rule].`

---

## Schema Index

Load only the schema matching your task from `docs/agents/schemas/`:

| Content / Domain Type | Rules Library Target | Schema |
| :--- | :--- | :--- |
| **Affiliations** | `docs/rules/content/affiliations/` | [`affiliation.md`](schemas/affiliation.md) |
| **Alternative Class Features** | `docs/rules/content/alternative-class-features/` | [`alternative-class-feature.md`](schemas/alternative-class-feature.md) |
| **Armor & Shields** | `docs/rules/content/armor/` | [`armor.md`](schemas/armor.md) |
| **Base & NPC Classes** | `docs/rules/content/classes/<class>.md` | [`class.md`](schemas/class.md) |
| **Class Feature Variants** | `docs/rules/content/class-feature-variants/` | [`class-feature-variant.md`](schemas/class-feature-variant.md) |
| **Class Variants** | `docs/rules/content/class-variants/` | [`class-variant.md`](schemas/class-variant.md) |
| **Deities** | `docs/rules/content/deities/` | [`deity.md`](schemas/deity.md) |
| **Domains** | `docs/rules/content/domains/` | [`domain.md`](schemas/domain.md) |
| **Feats** | `docs/rules/content/feats/` | [`feat.md`](schemas/feat.md) |
| **Invocations** | `docs/rules/content/invocations/` | [`invocation.md`](schemas/invocation.md) |
| **Magic Items** | `docs/rules/content/items/magic-items/` | [`magic-item.md`](schemas/magic-item.md) |
| **Maneuvers & Stances** | `docs/rules/content/maneuvers/` | [`maneuver.md`](schemas/maneuver.md) |
| **Monster Classes** | `docs/rules/content/monster-classes/` | [`monster-class.md`](schemas/monster-class.md) |
| **Monsters** | `docs/rules/content/monsters/` | [`monster.md`](schemas/monster.md) |
| **Mysteries** | `docs/rules/content/mysteries/` | [`mystery.md`](schemas/mystery.md) |
| **Powers** | `docs/rules/content/powers/` | [`power.md`](schemas/power.md) |
| **Prestige Classes** | `docs/rules/content/prestige-classes/<class>.md` | [`class.md`](schemas/class.md) |
| **Races** | `docs/rules/content/races/` | [`race.md`](schemas/race.md) |
| **Skills** | `docs/rules/mechanics/skills/` | [`skill.md`](schemas/skill.md) |
| **Soulmelds** | `docs/rules/content/soulmelds/` | [`soulmeld.md`](schemas/soulmeld.md) |
| **Spell / Power / Soulmeld / Invocation Lists** | `docs/rules/content/spell-lists/`, `power-lists/`, `soulmeld-lists/`, `invocation-lists/` | [`list.md`](schemas/list.md) |
| **Spells** | `docs/rules/content/spells/` | [`spell.md`](schemas/spell.md) |
| **Substitution Levels** | `docs/rules/content/substitution-levels/<name>.md` | [`substitution-level.md`](schemas/substitution-level.md) |
| **Templates** | `docs/rules/content/templates/` | [`template.md`](schemas/template.md) |
| **Utterances** | `docs/rules/content/utterances/` | [`utterance.md`](schemas/utterance.md) |
| **Vestiges** | `docs/rules/content/vestiges/` | [`vestige.md`](schemas/vestige.md) |
| **Weapons** | `docs/rules/content/weapons/` | [`weapon.md`](schemas/weapon.md) |
| **General Catalog Entries** *(armor-extras, diseases, drugs, infusions, item-kits, legacy-ability-menus, locations, mundane items, optional-material-components, organizations, planar-touchstones, poisons, psionic-mantles, regional-backgrounds, salient-divine-abilities, services, skill-tricks, special-materials, special-modifications, stronghold-components, teamwork-benefits, traits, traps, vehicles-and-strongholds)* | `docs/rules/content/<kind>/` | [`catalog-entry.md`](schemas/catalog-entry.md) |

---

## Verification Rubric & Phase Gates

| Stage | Check | Pass Criteria |
| :--- | :--- | :--- |
| **Lookup / Triage** | **Source Verified & Recorded** | Check `docs/rules/` first. If unarbitrated or missing, obtain exact sourcebook, page, and quote from `rules-md/`, PDF extraction, or human arbitration (`needs-info`), and record in `docs/rules/`. |
| **Planning** | **Zero Extrapolation** | `implementation_plan.md` (ephemeral, uncommitted) cites `docs/rules/` + `(Book, p. X)` provenance. No mechanics assumed from memory; explicit formulas only. |
| **Coding** | **Fidelity, Citations & Line Cap** | Code strictly models verified mechanics. Unit tests cite `// Source: <Book>, p. <Page>` (or `Implied Rule` anchor). `docs/rules/` passes `scripts/check-rules-library.ps1` ($\le 300$ lines) when modified. |
| **Review** | **Spec & Fair Use Axis Review** | `/code-review` verifies diff adheres strictly to verified mechanics without feature creep, newly arbitrated citations are persisted in `docs/rules/`, and `docs/rules/` diffs contain **no multi-sentence sourcebook prose** (only structured mechanical primitives and short term-of-art quotes where ambiguity requires). |

Enforce provenance at phase boundaries:
- **Spec Gate (`/to-spec`)**: Rules-bearing tasks require Section 2 (Rules Provenance) completed before `ready-for-agent`.
- **Modifier Types Integrity Gate**: If a primary source specifies a bonus type absent from `ModifierTypes.All`, pause for human arbitration before adding it to `PlayMore35.Effects.ModifierTypes` and `docs/rules/mechanics/stacking-and-modifiers.md`.
- **TDD Gate (`/tdd`)**: Every unit test verifying a game rule cites its primary source (or `Implied Rule` anchor) directly above the test method.
- **Review & Pre-commit Gate (`/code-review`, `git commit`)**: Audit all modified rules logic and `PlayMore35/Resources/*.json` entries against `docs/rules/` or the issue.
