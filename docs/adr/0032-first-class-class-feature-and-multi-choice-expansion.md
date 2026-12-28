---
status: accepted
---

# First-Class Class Feature Model and Multi-Choice Template Expansion

> Consolidates fragmented class-feature data on `CharacterClass` into a first-class `ClassFeature` module, adds multi-choice `Effect` template expansion, and hardens the `classFeatureChoices` lifecycle.

## Context

Previously, `CharacterClass` split a class's level-granted capabilities across five parallel structures (`ClassFeatures` as raw `List<List<Effect>>`, `Flags` as `List<List<FlagDefinition>>`, `NewStats`, `BonusFeats`, and `Subsystems`). Meanwhile, `Effect.ApplyChoice(string)` only substituted a single `$` placeholder (dropping `choiceValues[1..N]` on multi-choice features), `CharacterSession` lacked level-edit pruning for `classFeatureChoices`, and `CharacterTabCoordinator` reached past `ICharacterSession` into raw `CharacterClass.ClassFeatures` lists.

## Decision

1. **First-Class `ClassFeature` Module**:
   - Model `ClassFeature` as a first-class object on `CharacterClass` (with an explicit `Id` defaulting to `Name`), owning `0..N` `Effect`s, `Flags`, `Choices` (`ChoiceDescriptor`s), `Subsystem` unlocks/slot grants, and `BonusFeat` grants.
   - Migrate `classes.json` and `CharacterClass` deserialization in a clean cutover (no legacy JSON fallback), updating affected character JSON files (`Odric.json`, `Odric-5.json`, and external campaign sheets) as needed.
   - Keep class-wide `NewStats` and `Subsystems` progression definitions on `CharacterClass`, while gating delayed subsystem unlocks (such as Paladin/Ranger spellcasting at level 4) via `ClassFeature` grants so **Alternative Class Features** chosen at level 1 (such as *Holy Warrior*) can trade away future-level features cleanly.

2. **Multi-Choice Template Expansion (`Effect.ApplyChoices(string[])`)**:
   - Replace single-value `ApplyChoice(string)` with `Effect.ApplyChoices(string[])` using a single-pass `\$(\d+)?` expansion: `$1`, `$2`, ... expand to the corresponding 1-indexed choice, and `$` expands to all non-empty choices joined by `", "`.

3. **Unified Projection & Lifecycle Hardening**:
   - Deepen `DynamicState` and `CharacterSession` to project all passive and choice-bearing features at a level via `ICharacterSession.GetGrantedClassFeatures(levelIndex)`.
   - Unify `ProgressionChoiceDomain.ClassFeature` validation across `ValidateProgressionChoice` and batch `ValidateProgressionChoices` for both subsystem and non-subsystem `ChoiceDescriptor`s.
   - Prune orphaned `classFeatureChoices` on `CommitMutation` and cache them in-session (mirroring `rememberedFeats`).

## Considered Options

- **Keep `ClassFeatures` as `List<List<Effect>>` with Wrapper DTOs**: Rejected. Five parallel collections force `EffectPool`, `DynamicState`, and UI coordinators to stitch feature parts together and block clean **Alternative Class Feature** / **Substitution Level** replacement.
- **Move Full `Subsystems` Definitions Inside `ClassFeature`**: Rejected. Progression tables (`Stats`, `Verbs`, `Effects`) belong to the class chassis, while `ClassFeature` owns the level-specific unlock/grant that an ACF can swap at level 1.
- **English List Joining (`" and "`) for `$` Expansion**: Rejected in favor of uniform `", "` joining across both mechanical fields and descriptions.

## Consequences

- `CharacterClass`, `classes.json`, `DynamicState`, `EffectPool`, `CharacterSession`, and `CharacterTabCoordinator` converge on one `ClassFeature` model and one `GetGrantedClassFeatures` projection seam.
- Multi-choice class features can reference `$1`, `$2`, or `$` in `Effect` templates without losing choices.
- `ClassFeature` is now defined in `GLOSSARY.md` alongside **Alternative Class Feature** and **Substitution Level**.
