---
status: accepted
---

# Docked Picker Drawer and Element Card Contracts

> Partially supersedes [ADR-0016](0016-subsystem-ui-ownership-and-composable-element-pickers.md) (Sections 3–5: `ISubsystemElementPicker`, `ElementReceptorControl`, `DefaultElementPicker`, and `FallbackSubsystemUI`). `ISubsystemUI`, `ISubsystemUIHost`, and `PactMagicTabPage` dedicated tab ownership remain intact.

## Context

[ADR-0016](0016-subsystem-ui-ownership-and-composable-element-pickers.md) introduced `ISubsystemElementPicker` (an event-delivering `Control` wrapper), `ElementReceptorControl` / `MultiElementReceptorControl`, `DefaultElementPicker`, and `FallbackSubsystemUI` for `LevelDetailsDialog`. In redesigning `pagCharacter` into `CharacterTabControl` (see [Map: Character Tab Redesign Architecture](https://github.com/rrwoods/PlayMore35/issues/341)), that contract proved both too rigid and too fragmented:

1. **Duplicate Picker Chrome**: Every subsystem picker (`ManeuverPicker`, `DefaultElementPicker`) re-implemented search boxes, facet filters, and card grids, while `MultiElementReceptorControl` required fragile two-way sync (`ISyncableMultiSelectPicker`).
2. **Rigid Card Abstraction**: Wrapping every option or slot in a single `IElementCard` interface or rigid DTO would constrain domain-rich cards (such as `ManeuverCard` with discipline/level/type metadata vs. `FeatSlotCard` with inline `→` sub-choice pills).
3. **Silent Fallback Hides Missing UI**: `FallbackSubsystemUI` masked unregistered subsystems instead of surfacing missing UI registrations early.

## Decision

1. **Direct `UserControl` Element Cards + Optional `CardChrome` Delegation**:
   - Element cards (`FeatSlotCard`, `ClassFeatureSlotCard`, `ManeuverCard`, `SimpleOptionCard`, `DetailedOptionCard`, etc.) subclass `UserControl` directly with full layout freedom—no `IElementCard` interface or rigid card DTO.
   - Shared border painting, hover/active/selected states, `×` clear button, and `WarningBadge` placement live in an optional `CardChrome` composition helper that cards may delegate to without inheriting from a shared base class.
   - Slot cards may host one level of inline `→` sub-choice triggers, while the docked picker itself remains flat.

2. **Data-Driven `PickerDrawerControl` & `ISubsystemUI.CreatePickerSpec`**:
   - Replace `ISubsystemElementPicker CreateElementPicker(...)` with `PickerSpec CreatePickerSpec(ICharacterSession session, PickerContext context)` on `ISubsystemUI`.
   - `PickerSpec` supplies `PickerOption`s (with `SearchText`, optional facet tags, and a `Func<Control>` card factory) plus optional declarative facet filter definitions.
   - A single unified bottom-docked `PickerDrawerControl` owns the header, search box, facet filter pills, responsive card grid, and close button.
   - `PickerCoordinator` owns slot-targeted picking and post-selection auto-advance (unfilled child sub-choice on the target slot → next unfilled sibling slot in the same group → close drawer).

3. **Fail-Fast Registry & Retirements**:
   - Retire `ISubsystemElementPicker`, `ISyncableMultiSelectPicker`, `ElementReceptorControl`, `MultiElementReceptorControl`, `ManeuverPicker`, `DefaultElementPicker`, and `FallbackSubsystemUI`.
   - `PactMagicTabPage` retains `PactMagicElementPicker` as its dedicated internal vestige binder, stripping `ISubsystemElementPicker`.
   - `ISubsystemUI.CreateDedicatedTab(ISubsystemUIHost host)` narrows its return type from `Control?` to `TabPage?`.
   - `SubsystemUIRegistry.GetByElementType(string elementType)` returns `ISubsystemUI?` (`null` when unregistered), and `PickerCoordinator` throws an `InvalidOperationException` if a subsystem lacks a registered `ISubsystemUI`.

## Considered Options

- **Keep `ISubsystemElementPicker` + `DefaultElementPicker`**: Rejected. Forces every subsystem to own or duplicate grid/search/filter chrome and perpetuates two-way multi-select sync.
- **Introduce an `IElementCard` Interface / Uniform `ElementCardModel` DTO**: Rejected. Flattens domain-specific card layouts (maneuvers, feats, vestiges, spells) into a lowest-common-denominator layout.
- **Retain `FallbackSubsystemUI`**: Rejected. Hides missing `ISubsystemUI` registrations at runtime instead of failing fast.

## Consequences

- Subsystems provide rich, domain-specific `UserControl` cards via `PickerSpec` without building or maintaining picker chrome.
- Every implemented subsystem must register an `ISubsystemUI` in `SubsystemUIRegistry`; missing registrations fail fast in `PickerCoordinator`.
- Multi-select two-way sync is eliminated in favor of explicit slot-targeted picking with auto-advance.
