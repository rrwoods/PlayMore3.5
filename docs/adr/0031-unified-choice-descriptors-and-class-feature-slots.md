---
status: accepted
---

# Unified Choice Descriptors and Class-Feature Slots

> Extends [ADR-0021](0021-progression-slot-key-and-structured-feat-assignments.md) (`ProgressionSlotKey` and structured `FeatAssignment`) to class-feature choices and unifies all build-time choice metadata onto `ChoiceDescriptor`.

## Context

[ADR-0021](0021-progression-slot-key-and-structured-feat-assignments.md) introduced `ProgressionSlotKey` and `FeatAssignment.Choices` to eliminate stringly-typed feat slot keys and orphan `featChoices`, while [ADR-0018](0018-unified-progression-choice-validation.md) established unified progression choice validation (`ProgressionChoiceContext`). However, two gaps remained:

1. **Fragmented Feat Sub-Choice Modeling**: `feats.json` still mixed structured `ChoiceDescriptor` entries with legacy `"choice"` strings (`FeatChoiceKind.LegacyDropdown` / `LegacyFreeText`), forcing branching in UI dialogs.
2. **Unmodeled Class-Feature Choices**: Class and prestige-class feature choices (such as Ranger combat styles, Paladin special mounts/variants, or domain/school selections) had no `Character` persistence model or unified catalog descriptor in `classes.json`.

## Decision

1. **Unify All Build-Time Choices onto `ChoiceDescriptor`**:
   - Retire `FeatChoiceKind.LegacyDropdown` / `LegacyFreeText` branching in the UI by unifying legacy feat `"choice"` strings and class-feature choices onto `ChoiceDescriptor`.
   - Accept temporary free-text input (via `PickerDrawerControl` or a temporary inline control) for uncataloged choices to unblock implementation, documented explicitly as temporary until structured definitions are arbitrated.
   - **Rules Arbitration Gate**: Per the Rules Arbitration Invariant, exact `ChoiceDescriptor` schemas for the legacy `"choice"` feats in `feats.json` and class-feature choices in `classes.json` require human confirmation before implementation.

2. **`ProgressionSlotKey`-Keyed Class-Feature Choice Storage**:
   - Store class-feature choices on `Character` in a dedicated `ProgressionSlotKey`-keyed collection (parallel to `FeatAssignment`), keyed by `ProgressionSlotKey.Class(className, classLevel)` plus a feature/choice identifier (where the class feature's effect name may serve as the feature ID).
   - Declare class-feature choices on class features/grants in `classes.json` using `ChoiceDescriptor`, and project/validate them uniformly via `DynamicState.Derive`, `ProgressionChoiceContext`, and `CharacterSession.EvaluateDualPass`.

3. **UI Representation & Commit Seam**:
   - `FeatSlotCard` and `ClassFeatureSlotCard` are single `UserControl`s owning a wrapping flow of `→` sub-choice controls with per-node `WarningBadge`s; single-option `DependsOn` choices hide their `→` pill and show non-fallback forced values inline.
   - `PickerCoordinator` owns picker-driven commits, `×` clear actions (keeping `ClassFeatureSlotCard` pure presentation), `EjectLaterSubsystemChoices` cascades, `CharacterTabCoordinator` refresh, and post-selection auto-advance.
   - `ICharacterSession.GetGrantedClassFeatures(levelIndex)` projects a unified `GrantedClassFeature` record (carrying `ClassFeature`, `ProgressionSlotKey`, and `SelectedChoices`) for both passive and choice-bearing features, replacing `ClassFeatureSlotDescriptor` and `GrantedClassFeatureItem`.

## Considered Options

- **Store Class-Feature Choices Inside `ClassLevel` or `SubsystemState` Only**: Rejected. Class-feature choices are build-time progression choices parallel to `FeatAssignment`; keying them by `ProgressionSlotKey` keeps slot identity stable under build reordering (per ADR-0021) without overloading `SubsystemState`.
- **Keep Separate UI Models for Feat Sub-Choices vs. Class-Feature Choices**: Rejected. Unifying onto `ChoiceDescriptor` lets `PickerCoordinator`, `PickerDrawerControl`, and `ProgressionChoiceContext` handle all build-time choices uniformly.

## Consequences

- `Character` persistence gains a `ProgressionSlotKey`-keyed class-feature choices collection alongside `feats` (and `[ALTH] Class Feature Choices` in `ROADMAP.md` rolls into this work).
- `feats.json` legacy `"choice"` entries and `classes.json` class-feature choices will migrate to `ChoiceDescriptor` once human-confirmed at implementation time.
- Build-time progression choices (feats, feat sub-choices, class-feature choices) share one validation, projection, and picker-commit pipeline.
