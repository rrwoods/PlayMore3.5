---
status: accepted
---

# Class Modification Pipeline, Catalog Schemas, and Physical State Persistence

> Establishes the 4-stage resolution pipeline, Rules Catalog schemas, and Physical State persistence for **Class Variants**, **Substitution Levels**, **Alternative Class Features (ACFs)**, and **Class Feature Variants (CFVs)** (defined in [`GLOSSARY.md`](../../GLOSSARY.md)).

## Context

D&D 3.5e supports four distinct player options that modify a character class:
1. **Class Variants** (e.g., *Cloistered Cleric*, *Totem Barbarian*): replace multiple features and/or modify the class chassis (Hit Die, BAB, saves, skill points, class skills, proficiencies).
2. **Substitution Levels** (e.g., *Goliath Barbarian* 1st/5th/7th): replace one or more designated levels of a base class (potentially altering Hit Die, skill points, class skills, and features at those levels) without interrupting class progression.
3. **Alternative Class Features** (e.g., *Spiritual Totem*, *Dragonscale Husk*, *Elemental Companion*, *Shadow Shaper*): trade one or more features (or non-feature traits such as proficiencies, class skills, or future-level features) for unrelated features, optionally class-agnostic.
4. **Class Feature Variants** (e.g., *Whirling Frenzy*): replace a feature with a modified version that **counts as** the replaced feature (and may also alter later-level features, such as replacing 14th-level *Indomitable Will* with *Evasion*).

These options interact: a character cannot trade away a feature they do not possess, yet can trade away a feature, regain a feature of the same name via another path, and trade that new instance away. Additionally, some ACFs must be selected at an earlier level than the feature(s) they replace.

## Decision

1. **Four-Stage Resolution Pipeline**:
   Class modifications evaluate in a deterministic 4-stage order:
   1. **Class Variant** (class level 1 only; at most one; locks all future levels of that class to the variant). *Unearthed Arcana*'s optional DM-discretion rule for multiclassing between "wholly separate" variants of the same base class is explicitly excluded—tables wanting that can define a separate class entry.
   2. **Substitution Level** (at a qualifying level of a *non-variant* class; at most one per level).
   3. **Alternative Class Features** (at any level; 0..N, applied iteratively in selection order so a newly granted feature can unlock downstream trades).
   4. **Class Feature Variants** (at any level; 0..N, applied after ACFs).

2. **Hard-Blocked Missing Trade Targets vs. Advisory Prerequisites**:
   - **Trade target availability is hard-blocked**: a modification cannot be selected unless every required trade target (same-level feature(s), proficiencies, class skills, and unreserved future-level features) is currently available. Multi-feature trades (e.g., *Elemental Companion* trading both *Animal Companion* and *Wild Empathy*) are eligible only when *all* targets are available.
   - **Cascading auto-prune**: removing or changing an upstream Class Variant, Substitution Level, or ACF automatically prunes any downstream modification whose trade target no longer exists.
   - **Prerequisites remain advisory** ([ADR-0001](0001-enable-dont-enforce.md)): race, alignment, skill rank, and subtype prerequisites on modifications are validated temporally at **Acquisition Level** via `LevelSnapshotSlicer` and surfaced as non-blocking **Warning Badges**.

3. **Feature Instance Tracking, Future-Level Reservations, and `is_feature_variant`**:
   - **Per-slot instance tracking**: granted `ClassFeature` instances are tracked by originating `(ProgressionSlotKey, FeatureId)` so trading a feature at one level removes only that instance, while a later instance from another class or modification can be traded independently. Same-level trading is the default (no retroactive trading of earlier-level features).
   - **Reserved future-level trades**: modifications declaring deferred removals or replacements at future class levels (e.g., *Shadow Shaper* at Wizard 1st trading 5th/10th/15th/20th bonus feats; *Whirling Frenzy* at Barbarian 1st replacing 14th-level *Indomitable Will* with *Evasion*) register reservations keyed by `(className, targetClassLevel, featureId)`. Reservations immediately block conflicting trades at earlier levels and automatically suppress or replace the target feature when the character reaches that level.
   - **`is_feature_variant: bool`**: ACFs and CFVs share one unified `FeatureModification` model differentiated by `is_feature_variant`. When `true`, the modification runs in Stage 4 and its primary acquisition-level gained feature **counts as** the primary acquisition-level replaced feature for prerequisites, feats, and effects; deferred later-level replacements (such as *Whirling Frenzy*'s 14th-level *Evasion*) are plain replacements and do not inherit `counts_as`.

4. **Rules Catalog Schemas (`IRulesCatalog`)**:
   Add three dedicated content catalogs in `PlayMore35/Resources/`:
   - `class_variants.json`: delta/patch definitions targeting a base class (overriding only changed chassis fields and feature removals/additions by level). Multi-path variants (such as *Totem Barbarian*) are authored as separate variant entries per path. A Class Variant retains the base class's canonical identity (`Cleric level` stat, class prerequisites, ACF/CFV class matching) while exposing a variant display name (`Cloistered Cleric`) in the UI.
   - `substitution_levels.json`: `SubstitutionLevelSet` definitions declaring per-level overrides for Hit Die, Skill Points, Class Skills, and Class Features (BAB and base saves remain on the base class chassis).
   - `feature_modifications.json`: unified catalog for ACFs (`is_feature_variant: false`) and CFVs (`is_feature_variant: true`), supporting optional class restriction or class-agnostic matching, feature replacements (same-level and deferred future-level), and declarative trait trades (`requires_proficiencies`, `replaces_proficiencies`, `replaces_class_skills`, `adds_class_skills`). Choice-bearing ACFs (e.g., *Spiritual Totem*) reuse `ClassFeature.Choices` (`ChoiceDescriptor`, [ADR-0035](0035-choice-bindings-and-class-feature-choice-architecture.md)). Subsystem-specific trades (Cleric domains, Sorcerer spells known, Wizard specialist slots) are deferred.

5. **Physical State Persistence (`Character`)**:
   Preserve `Character.classLevels` as `List<string>` (base class names) and add sibling collections:
   - `classVariants`: `Dictionary<string, string>` (base class name → variant id).
   - `substitutionLevels`: keyed by `ProgressionSlotKey` (`Class(className, classLevel)` → substitution level id).
   - `featureModifications`: ordered list of modification assignments keyed by `ProgressionSlotKey` (preserving iterative selection order).

6. **Engine Resolver Seam (`ClassModificationResolver`)**:
   A single concrete static module `ClassModificationResolver` in `PlayMore35.Global` owns the 4-stage resolution pipeline behind **2 pure static entry points** (Category 1 in-process computation over `Character` and `IRulesCatalog`, with plain private helpers and no internal strategy/port interfaces):
   - `Resolve(Character character, IRulesCatalog catalog) -> ResolvedClassProgression`: whole-cloth evaluation called once per `DynamicState.Derive` (and stored on `DynamicState`), exposing effective per-class chassis (`Classes`), per-level stats/features/provenance (`Levels`), `ActiveReservations`, `HasFeature` (matching direct ID or CFV `CountsAs`), `GetClassBonusFeatSlots`, and **`InvalidatedEntries`** (full transitive cascade for single-pass auto-prune in `CharacterSession`).
   - `GetLevelOptions(Character character, IRulesCatalog catalog, ResolvedClassProgression progression, int levelIndex) -> LevelModificationOptions`: reuses the already-resolved `ResolvedClassProgression` to return pure domain eligibility (`EligibleVariants`, `EligibleSubstitutionLevels`, `IsLockedToVariant`, `TopStripEligible`, `PerFeatureEligible`, `ReservedFutureTrades`) without WinForms layout flags or redundant `Resolve` passes.
   - **Strict acyclic dependency direction**: `ClassModificationResolver` never depends on `DynamicState`, `EffectPool`, or `LevelSnapshotSlicer`. Advisory temporal prerequisite **Warning Badges** remain in the existing `CharacterSession` + `LevelSnapshotSlicer` + `ClassPrerequisiteEvaluator` validation seam ([ADR-0017](0017-level-snapshots-and-item-dependent-prerequisites.md), [ADR-0018](0018-unified-progression-choice-validation.md)).

7. **Build Tab UI Projection & Picker Seam (Refined Variant C — `prototype/class-modifications-ui`, `d28a2ed5`)**:
   Deepen the existing headless Build Tab coordinators rather than introducing a new presenter/projector module, keeping `PickerDrawerControl` and `DetailedOptionCard` contract-unchanged ([ADR-0030](0030-docked-picker-drawer-and-element-card-contracts.md)):
   - **`BuildTabCoordinator`**: exposes `GetLevelModificationProjection(int levelIndex) -> LevelModificationProjection` (`Header`, `TopStrip`, `Features`, `ReservedFeatSlots`), `ApplyHeaderModification(int levelIndex, HeaderModificationKind kind, string? modificationId)` (`Standard` / `ClassVariant` / `SubstitutionLevel`, atomic via `session.BeginBatch()` + cascading auto-prune), and `RemoveFeatureModification(int levelIndex, string modificationId)` (`↩` restore + cascading auto-prune).
   - **`PickerCoordinator`**: exposes one unified `OpenClassModificationPicker(int levelIndex, string? targetFeatureId = null)` (`null` = top-strip `class-level trades …`; non-null = per-feature `⇄ Swap`) and one new `PickerTargetKind.ClassModification`, rendering pill-free `DetailedOptionCard`s (`Replaces <feature / trait>` for ACFs, `Variant <feature>` for CFVs) with existing search and `Hide invalid` prerequisite filtering, auto-advancing into `OpenClassFeatureChoicePicker` when a newly applied ACF grants an unfilled choice, and closing stale targets on upstream mutations.
   - **WinForms Controls (thin declarative views)**:
     - `RightPaneHeaderBar`: compact fused `↳` selector immediately after the `Class` ComboBox (dashed border when `Standard`, amber/brass highlight when active), grouping `Class Variants` and `Substitution Levels` at class level 1, showing `Substitution Levels` only on levels 2+ of a non-variant class (hidden if none), and rendering a read-only `↳ <Variant Name>` label on levels 2+ of a Class Variant (with inline advisory `⚠` badge for unmet Substitution Level prerequisites).
     - `LevelDetailsControl` top strip: hidden when no non-single-feature ACFs (proficiencies, class skills, future-only trades) are eligible or applied; shows a compact dashed `class-level trades …` trigger opening `PickerDrawerControl`, and renders applied entries as compact pill-free single-row strikethrough diffs (`<replaced trait> → <ACF name>`) with optional `⚠` badge and `↩` restore button.
     - `LevelDetailsControl` feature column & unified `ClassFeatureSlotCard`: renders passive, choice-bearing, swapped, and deferred features through `ClassFeatureSlotCard(FeatureDisplayRow)` with quiet inline `⇄ Swap` trigger beside eligible features (including iterative Stage-3 newly gained features), in-place strikethrough diff header (`<replaced feature(s)> → <gained feature>`, collapsing multi-feature trades as `<f1> + <f2> → <gained>` at the primary site with no secondary stub row), no category/`Counts as` pills, `Variant <feature>` subheader for CFVs (omitted for ACFs), `via <Mod Name> (<Class> <Level>)` with dashed steel accent and no local undo for deferred replacements, `↩` restore on same-level trades, and inline choice pills ([ADR-0035](0035-choice-bindings-and-class-feature-choice-architecture.md)). Reserved future bonus feat slots render in the Feats column with struck-through slot label and `Reserved by <ACF> (<Class> <Level>)`.

## Considered Options

- **Advisory warnings for missing trade targets**: Rejected. Allowing trades against nonexistent features—especially with class-agnostic ACFs and iterative trade chains—would dramatically complicate resolution and eligibility semantics.
- **Standalone full `CharacterClass` definitions for Class Variants**: Rejected. Duplicating 20 levels of base class features (e.g., 9× for *Totem Barbarian*) is error-prone and breaks automatic inheritance of base class fixes.
- **Migrating class proficiencies to level-1 `ClassFeature` entries**: Rejected. Declarative proficiency/class-skill trait-trade fields avoid rewriting every existing class in `classes.json` and naturally express group trades like *"all armor proficiencies"* (*Dragonscale Husk*).
- **Replacing `Character.classLevels` with a structured `List<LevelEntry>`**: Rejected. Sibling collections keyed by `ProgressionSlotKey` match `classFeatureChoices` ([ADR-0021](0021-progression-slot-key-and-structured-feat-assignments.md)) and minimize churn across `LevelSnapshotSlicer` and existing consumers.
- **Explicit per-feature `counts_as` list instead of `is_feature_variant: bool`**: Deferred. Scoping `is_feature_variant: true` to the primary acquisition-level replacement covers known CFVs (including *Whirling Frenzy*) cleanly and can be extended with an optional per-feature `counts_as` override later if needed.
- **Pluggable pipeline/handler interfaces (`IClassModificationResolver`, `IClassModificationStage`, `ITradeResourceHandler`) and separate `ComputePrunePlan` method**: Rejected. All 4 resolution stages and 4 trade domains are fixed and evaluated sequentially in one concrete module; polymorphic handler interfaces fail the deletion test (zero complexity reappears across callers if replaced with plain private helpers), `IClassModificationResolver` would be a single-adapter hypothetical seam, and emitting `InvalidatedEntries` directly from `Resolve` eliminates a redundant prune entry point.
- **Imperative `LevelModificationEdit` command object or separate public `LevelModificationsProjector` module**: Rejected. The engine/coordinator should present declarative options that the UI selects rather than building imperative command wrappers, and a separate public projector module would turn `BuildTabCoordinator` into a pass-through layer instead of deepening the existing coordinator seam.

## Consequences

- `CharacterClass.ExoticShieldProficiencies` can be retired once exotic-shield ACFs are authored in `feature_modifications.json`.
- `DynamicState` and `EffectPool` must resolve effective per-class chassis (Class Variant) and per-level Hit Die, Skill Points, Class Skills, and granted features (Substitution Level + ACFs + CFVs) before emitting class effects and proficiencies.
- Subsystem-level trades (domains, spells known, specialist slots) remain out of scope until Vancian spellcasting and domains are modeled.
