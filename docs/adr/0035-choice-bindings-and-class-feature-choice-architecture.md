---
status: accepted
---

# Choice Bindings and End-to-End Class Feature Choice Architecture

> Extends [ADR-0031](0031-unified-choice-descriptors-and-class-feature-slots.md) (`ChoiceDescriptor` and `ClassFeatureSlotCard`) and [ADR-0032](0032-first-class-class-feature-and-multi-choice-expansion.md) (first-class `ClassFeature`) with pure-value **Choice Bindings**, effect-driven catalog element projection, context-dependent nested sub-choices, declarative subsystem pull filters, and Build tab layout placement.

## Context

[ADR-0031](0031-unified-choice-descriptors-and-class-feature-slots.md) and [ADR-0032](0032-first-class-class-feature-and-multi-choice-expansion.md) established `ClassFeature.Choices`, `ProgressionSlotKey`-keyed persistence (`Character.classFeatureChoices`), `ClassFeatureSlotCard`, and same-feature `$1`/`$2`/`$` template expansion. However, real D&D 3.5e **Class Feature Choices** (such as Cleric domains, Wizard school specialization, Swordsage discipline focus, and *Complete Champion* domain-for-devotion-feat trades) expose four architectural gaps:

1. **No Cross-Feature or Global Choice Visibility**: `Effect.ApplyChoices` only expands choices within the granting `ClassFeature`, and `ChoiceToggle` cannot query choices made on other features, classes, or levels.
2. **Conflation of Selection and Projection**: Auto-projecting a chosen catalog element's mechanics breaks features that reference a domain only for its spell list (*Arcane Disciple*) or trade it away via a separate build-time choice (*Complete Champion* devotion feats).
3. **Static Subsystem Access & Hardcoded Option Lists**: `SubsystemFeature.AllowedProperties` is static (cannot filter Cleric domain slots or Wizard specialist/prohibited schools), and `GameRulesCatalog.ChoicesForKey` hardcodes 6 option lists in C#.
4. **Context-Dependent Nested Sub-Choices & Layout**: Catalog elements (e.g., War Domain's favored weapon) can require follow-up choices that should appear only when an active **Effect** actually projects that aspect; meanwhile `ClassFeatureSlotCard` rendered `SubChoiceFlow` beside the title instead of directly underneath the feature's description.

## Decision

1. **Pure-Value Choices and `Id` vs. `Key` Split**:
   - A `ChoiceDescriptor` on a `ClassFeature` **never** projects `Effects`, `ClassSkills`, `Flags`, or `Slots` directly. It purely publishes an immutable **Choice Binding** `(Key, Source, AcquisitionLevel, Slot, FeatureId, Value, Element?)` into **Dynamic State**.
   - Separate `ChoiceDescriptor.Id` (unique per-slot persistence key in `ClassFeatureAssignment.Choices`, e.g. `"domain_1"`, `"prohibited_1"`) from optional `ChoiceDescriptor.Key` (semantic **Choice Binding** key, defaulting to `Id`, e.g. `"domain"`, `"prohibited_school"`), so multiple slots, prestige classes, or feats can contribute to one semantic bucket without collisions.
   - Consumers choose whether to query **Choice Bindings** source-scoped (e.g., Wizard prohibited schools not affecting Cleric slots) or character-wide (e.g., Cleric domains, prerequisites).

2. **One Deep, Immutable Two-Pass Module (`ChoiceBindingIndex`)**:
   - Own a single concrete, immutable `ChoiceBindingIndex` module in **Dynamic State** (Category 1 in-process computation; no hypothetical plugin interfaces or mutable `Seal()` lifecycle), threaded read-only into `EffectPool`, `SubsystemEnvironment`, and `CharacterSession`:
     - **Pass 1 (`Collect`)**: Ingests pure-value **Choice Bindings** from **Physical State** and `IRulesCatalog` in deterministic `(AcquisitionLevel, Slot, FeatureId, DescriptorIndex)` order.
     - **Pass 2 (`MaterializeFeatureEffects`)**: Evaluates `ClassFeature` effects against `EffectPool` and returns a **new immutable** `ChoiceBindingIndex` containing active nested bindings and active nested `ChoiceDescriptor`s (capped at depth 2 to remain acyclic).
     - **Universal Query (`Resolve(expression, scope)`)**: Performs binding lookup, dotted property traversal on referenced catalog elements (`"domain.spells"`, `"discipline_focus_weapon.associated_weapons"`), list/level-map flattening, and temporal uniqueness queries (`AsOfLevel`, `ExcludeSlot`).
     - **UI & Pruning Seam (`GetEffectiveDescriptors`, `GetInactiveChoiceKeys`)**: Supplies `ChoiceDescriptorResolver` and `CharacterSession` with active top-level + nested descriptors and stale keys for `RememberedClassFeatureChoices` pruning.

3. **Content-Agnostic Catalogs & Class-Owned Constraints**:
   - Promote property-bearing domain concepts (Domains, Disciplines, Schools of Magic) to catalog-only **Subsystem Elements** (extending [ADR-0024](0024-feat-convergence-onto-subsystem-element.md)) carrying **only intrinsic, class-agnostic metadata** (e.g., Discipline `associated_weapons` and `key_skill`; Domain `spells`, `devotion_feat`, and named `aspects`). Replace `GameRulesCatalog.ChoicesForKey`'s hardcoded switch with declarative catalog queries over existing catalogs (`weapons`, `skills`, `classes`, `subsystems`).
   - All class-specific exclusions and constraints (`exclude_values`, `distinct_from`, `when`, `unique_scope`) live strictly on that class's `ChoiceDescriptor` in `classes.json` (e.g., Wizard excluding `"Divination"` and `"Universal"` from prohibited schools)—never on shared catalogs ([ADR-0002](0002-systems-and-content-separation.md)).
   - All constraint violations surface strictly as advisory **Warning Badges** + "Hide invalid" picker filtering ([ADR-0001](0001-enable-dont-enforce.md)). Cross-level uniqueness evaluates temporally via `LevelSnapshot` so only the later **Acquisition Level** receives a **Warning Badge**. Inactive conditional or nested choices are pruned from saved `Character.classFeatureChoices` while retained in `RememberedClassFeatureChoices` for in-session undo ([ADR-0032](0032-first-class-class-feature-and-multi-choice-expansion.md)).

4. **Effect-Driven Projection, Full Effect Integration, and Nested Sub-Choices**:
   - `Effect` gains a declarative `EffectProjection` directive (`{ from, aspect, catalog? }`) gated by the `Effect`'s existing `IToggle` (driven by build-time choices or ACFs). One primitive handles both projecting a referenced element's named aspect (`{ from: "domain_1", aspect: "granted_power" }`) and projecting a derived catalog element (`{ from: "domain_1.devotion_feat", catalog: "feats", aspect: "passive" }`), inheriting toggles, rule-disabling, ACF replacement, and the "All Effects" inspector.
   - Effects read **Choice Bindings** across four seams: runtime `IToggle`, matchers (`StatisticMatcher`, `AttackMatcher`, `TagMatcher` with multi-value property expansion), `${choice:...}` templates/descriptions, and `IAmount` binding counts.
   - **Context-Dependent Nested Sub-Choices**: Nested `ChoiceDescriptor`s live on the catalog element's named aspect (e.g., `War.aspects.granted_power.choices`). `ChoiceDescriptor` on `ClassFeature` holds **zero** nested display logic. Pass 2 emits a nested descriptor (persisted as `"{parentId}.{subId}"`, bound unqualified as `"{subId}"` inside the projected aspect's local scope) **only** when an active `Effect` projects that aspect; trading away or deactivating the `Effect` hides the pill immediately and parks the saved value in `RememberedClassFeatureChoices`.

5. **Declarative Subsystem Pull Filters**:
   - `SubsystemFeature` and `SlotGroupDefinition` declare `include` / `exclude` pull filters referencing **Choice Bindings**, supporting both direct property match (Wizard `school`) and indirect lookup through a chosen catalog element's properties (Cleric `domain.spells.{level}`), evaluated per **Subsystem Source** or character-wide in `SubsystemEngine` with advisory **Warning Badges**.

6. **Build Tab Layout (`ClassFeatureSlotCard`)**:
   - Keep `ClassFeatureSlotCard` + `PickerDrawerControl` (Docked Picker, [ADR-0030](0030-docked-picker-drawer-and-element-card-contracts.md)), reordering `ClassFeatureSlotCard` so `Description` sits below the feature title and `SubChoiceFlow` (`→` choice pills + per-node **Warning Badges**) sits **directly underneath `Description`**.

## Considered Options

- **Auto-Projecting or `grants_element` Flag on `ChoiceDescriptor`**: Rejected. Coupling value selection with mechanical projection inside `ChoiceDescriptor` makes partial grants (power-only vs. spells-only) and build-time trades (*Complete Champion* devotion feats) awkward and fights ACF replacement.
- **Mutable-Then-`Seal()` `ChoiceBindingIndex`**: Rejected in favor of a pure two-pass immutable transition (`Collect` → `MaterializeFeatureEffects`), avoiding temporal mutation hazards while keeping the same narrow interface.
- **Plugin Abstractions (`IChoiceBindingContributor`, `IChoicePredicate`, `IChoiceDerivationEngine`)**: Rejected. Choice derivation is pure in-process computation over `PhysicalState` and `IRulesCatalog` with only one real adapter; introducing plugin interfaces adds shallow ceremony without real variance.
- **Push Modifiers from Effects onto Subsystems**: Rejected. Declarative pull filters on `SubsystemFeature` and `SlotGroupDefinition` keep all element eligibility logic localized in `SubsystemEngine` and scope restrictions cleanly per **Subsystem Source**.
- **Placing Class Restrictions on Shared Catalog Elements (e.g., `can_be_prohibited: false` on Divination)**: Rejected. Leaks Wizard-specific rules into shared catalogs, violating **Content Agnosticism** ([ADR-0002](0002-systems-and-content-separation.md)).
- **Inline Dropdowns on `ClassFeatureSlotCard`**: Rejected. Contradicts [ADR-0030](0030-docked-picker-drawer-and-element-card-contracts.md)'s Docked Picker contract (search, facet filtering, "Hide invalid").

## Consequences

- **Class Feature Choice** and **Choice Binding** are recorded in `GLOSSARY.md`.
- Cleric domains (including *Complete Champion* devotion trades and *Arcane Disciple*), Wizard school specialization, Swordsage discipline focus, and future prestige classes/ACFs can be authored purely in JSON with zero content-specific C# code.
- `ClassFeatureSlotCard` layout updates cleanly with zero character-file migration (no existing `classes.json` entries declare build-time `"choices"` yet).
- Nested sub-choice visibility and pruning stay automatically synchronized with active `Effect`s without duplicating toggle logic in UI controls.
