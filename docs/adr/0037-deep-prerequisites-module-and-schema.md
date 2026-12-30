---
status: accepted
---

# Deep Prerequisites Module and Structured Catalog Schema

> Establishes the unified, consequence-free prerequisites module (`PlayMore35.Prerequisites`) and structured JSON schema replacing string-parsed class/modification prerequisites, unvalidated feat prerequisite strings, and subsystem `prerequisiteCount` checks.

## Context

Prerequisite handling in PlayMore35 was previously split across three incompatible mechanisms:
1. Regex parsing of comma/semicolon-separated strings in `ClassPrerequisiteEvaluator` (`classes.json`, `substitution_levels.json`, `feature_modifications.json`).
2. Unvalidated display-only `"prerequisites"` strings in `feats.json` (including choice-dependent requirements like *"Weapon Focus with selected weapon"* and *"Proficiency with chosen crossbow"*).
3. Numeric `prerequisiteCount` + `PrerequisiteProperty` checks inside `SubsystemEngine.ValidateChoice` (`maneuvers.json`), which could not express non-count prerequisites such as Devoted Spirit alignment requirements.

Additionally, `CharacterSession.MergeDualPassWarnings` identified `ItemDependent` prerequisites ([ADR-0017](0017-level-snapshots-and-item-dependent-prerequisites.md)) by comparing formatted warning message strings across intrinsic and equipped snapshot passes, and upcoming features (soft prerequisites, per-clause waivers/bypasses, `GiveFeat`, and live runtime effect gating) require a single structured representation that separates *evaluation* from *consequences*.

## Decision

1. **Unified, Consequence-Free Evaluation Module (`PlayMore35.Prerequisites`)**:
   - All prerequisite-bearing catalog entities (`CharacterClass`, `ClassVariant`, `SubstitutionLevelSet`, `FeatureModification`, `SubsystemElement` / feats and maneuvers, and future `ClassFeature`s) own a non-null immutable `PrerequisiteSet` (`PrerequisiteSet.None` when empty).
   - Evaluation is strictly **consequence-free**: `PrerequisiteSet.Evaluate(PrerequisiteEvaluationContext)` returns a structured `PrerequisiteResult` containing ordered `ClauseResult` entries (`ClauseId` structural path, `Kind`, `Status`, `DisplayText`, `Detail`, `Children`) and a `ToWarnings()` projection. Callers decide consequences (e.g., emitting **Warning Badges** under **Enable, Don't Enforce**, suppressing a feat's effects at runtime, or retaining an already-learned maneuver when prerequisites are lost).
   - Separate from `IToggle` (`Effect.Toggle`): prerequisites require per-clause diagnostics, deterministic display formatting, structural dual-pass combination, and progression-snapshot state beyond `(EffectPool, Equipped)`.

2. **Minimal Public Seam with Internal `PrerequisiteNode` Hierarchy**:
   - The public surface consists of `PrerequisiteSet`, `PrerequisiteEvaluationContext`, `CandidateContext`, `PrerequisiteResult`, `ClauseResult`, and `ClauseStatus` (`Met`, `Unmet`, `ItemDependent`, `Advisory`).
   - Internally, the module uses an `internal abstract class PrerequisiteNode : IJsonable` hierarchy with sealed subclasses (mirroring `IToggle` and `IAmount`), dispatched via a static `PrerequisiteNode.FromJson(JObject)` factory. Keeping node subclasses `internal` preserves interface depth while giving each predicate/combinator high locality for JSON serialization, evaluation, and display formatting.

3. **Two-Adapter Internal State Seam (`IPrerequisiteStateView`)**:
   - `PrerequisiteEvaluationContext` provides two factories matching PlayMore35's two real caller state shapes:
     - `FromState(PhysicalState, DynamicState, IRulesCatalog, CandidateContext?)` for `CharacterSession` and future live runtime gating.
     - `FromSubsystem(SubsystemEnvironment, SubsystemDefinition, SubsystemState?, CandidateContext?)` for `SubsystemEngine`.
   - Both wrap an internal `IPrerequisiteStateView` (`SessionStateView` and `SubsystemStateView`), hiding state-shape differences behind the seam without widening `SubsystemEnvironment` or adding pass-through wrappers.

4. **Structured JSON Wire Format & Deterministic Display (ADR-0008)**:
   - Top-level `"prerequisites"` in catalog JSON is a `JArray` of flat `"type"`-discriminated clause objects (implicit `all` conjunction; omitted when empty). Zero string-parsing fallback shims.
   - **Combinators**: `all`, `any`, `not`.
   - **Leaf predicates (9 total)**:
     - `stat`: any `Statistic`-backed threshold (ability scores, BAB, character level, class levels, skill ranks via `"<Skill> ranks"`, initiator/caster level).
     - `feat`: feat possession with optional literal or `$choice` parameter match.
     - `feature`: class feature possession (including CFV `counts_as`).
     - `proficiency`: `weapon`, `armor`, or `shield` proficiency with literal or `$choice` target.
     - `race`, `subtype`, `alignment`: character identity and two-axis alignment rules.
     - `subsystem_count`: minimum count of known subsystem elements (optionally matching a property such as discipline), subsuming `maneuvers.json`'s `prerequisiteCount`. `ChoiceDescriptor.MinimumPrerequisiteCount` (e.g., *Martial Stance*) stays on `ChoiceDescriptor` and synthesizes a `subsystem_count` floor through the unified evaluator.
     - `prose`: first-class **Prose Prerequisite** clause (roleplaying mandates, DM-adjudicated requirements, or temporarily unimplemented mechanics) that renders in prerequisite summaries and evaluates as `Advisory` (never a false `Unmet` failure).
   - **Deterministic display**: `PrerequisiteSet.FormatDisplay()` derives human-readable text directly from the AST, with an optional per-clause `"label"` override. No parallel hand-maintained prerequisite display strings.

5. **Choice-Dependent Prerequisites & Correlated Existential Evaluation**:
   - Blank/unselected choices on existing feats never satisfy a targeted `feat` prerequisite.
   - When the candidate's own inline choice is **bound**, `$choice` clauses check exact case-insensitive matches.
   - When the candidate's own inline choice is **unbound** (e.g., browsing *Weapon Specialization* in the `Docked Picker`), the evaluator performs **correlated existential unification** across the prerequisite set — requiring a *single* concrete candidate binding to satisfy all `$choice`-referencing clauses simultaneously (e.g., both `proficiency(weapon, "$choice")` and `feat("Weapon Focus", "$choice")`).

6. **Single-Pass Core + Structural Dual-Pass Combiner**:
   - `PrerequisiteSet.Evaluate(ctx)` is strictly single-pass (serving both live runtime checks and individual **Level Snapshot** passes).
   - `PrerequisiteResult.CombineDualPass(intrinsic, equipped)` zips two results from the same `PrerequisiteSet` by structural `ClauseId` path to classify `ItemDependent` clauses accurately across `all`/`any`/`not` combinators without message-string comparison, while letting `CharacterSession` construct the equipped snapshot lazily only when `intrinsic` fails.

7. **Extensibility Without Premature Seams**:
   - Carrying structural `ClauseId` on `ClauseResult` and flat `"type"`-discriminated JSON objects ensures future soft prerequisites (`"soft": true`), per-clause DM fiat / campaign waivers, `GiveFeat` bypasses, and runtime effect gating can be added cleanly without altering the AST or breaking existing callers.

## Considered Options

- **Extending `IToggle` for prerequisites**: Rejected. `IToggle` is a hot-path boolean predicate over `(EffectPool, Equipped)` for `Effect.Active`; overloading it with per-clause diagnostics, display formatting, dual-pass `ItemDependent` tracking, and progression-snapshot state would leak build-validation and UI concerns into `EffectPool`.
- **Open plugin registry (`PrerequisiteRegistry` + `IPrerequisiteHandler`) and `IPrerequisitePolicy`**: Rejected. PlayMore35 is an in-process offline engine with a closed predicate set, and waivers/bypasses are not yet in scope; splitting each node into a data class plus handler class and introducing a single-adapter policy interface adds hypothetical seams with no second adapter today.
- **Public `PrerequisiteNode` subclasses**: Rejected. Callers (`CharacterSession`, `SubsystemEngine`, UI) only serialize, format display text, evaluate, and read `ClauseResult`s; exposing 12+ node subclasses leaks internal AST structure across the seam and lowers interface depth.
- **Dedicated `skill_ranks` predicate**: Rejected. Every skill's ranks are already modeled as first-class `"<Skill> ranks"` `Statistic`s in `rules.json`, so `stat` handles skill ranks uniformly with zero extra predicate code.
- **Eager `EvaluateDualPass(intrinsicCtx, equippedCtx)`**: Rejected in favor of single-pass `Evaluate` + `CombineDualPass`, preserving `CharacterSession`'s lazy equipped-snapshot construction on the common fast path where intrinsic prerequisites already pass.

## Consequences

- `ClassPrerequisiteEvaluator`, `maneuvers.json`'s `prerequisiteCount`, and prerequisite string-matching in `CharacterSession.MergeDualPassWarnings` are retired once catalogs migrate to structured `"prerequisites"` arrays.
- Existing `"prerequisites"` strings across `classes.json`, `class_variants.json`, `substitution_levels.json`, `feature_modifications.json`, `feats.json`, and `maneuvers.json` require a clean one-time migration (no string-fallback shims per [ADR-0008](0008-explicit-constructor-deserialization-and-schema-stability.md)).
- Future work for soft prerequisites, per-clause waivers/bypasses, `GiveFeat`, and runtime effect deactivation can build directly on `PrerequisiteSet`, `ClauseId`, and `PrerequisiteResult` without modifying the core evaluation seam.
