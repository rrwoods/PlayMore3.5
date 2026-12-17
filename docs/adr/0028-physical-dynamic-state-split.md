---
status: proposed
---

# Physical vs. Dynamic State Split Inside CharacterSession

## Context
`CharacterSession` ([ADR-0007](0007-deep-character-session-and-shared-rules-catalog.md), [ADR-0027](0027-close-session-mutate-with-invariant-enforcing-commands.md)) has grown into a ~2,200-line host mixing persistent player choices with incrementally mutated runtime caches (`Equipped`), rebuilt `EffectPool`s, stateful `SubsystemEngine` instances, and a 195-line `CreateSessionAtLevel` cloner ([ADR-0017](0017-level-snapshots-and-item-dependent-prerequisites.md)). Because write paths predating `CommitMutation()` only partially recompute derived state and `ICharacterContext` exposes raw mutable internals, invariants drift across commands.

## Decision
Separate **Physical State** from **Dynamic State** inside `CharacterSession` while keeping `CharacterSession` as the single read/write coordinator:

1. **Physical State (`Character`)**:
   - Owns everything derived directly from player choices (`Character` document, `rememberedFeats`, `subsystemStates` slot contents/pools/swaps, `Timeline`, and unattached/action-generated active effects).
   - Contains zero derived statistics, `EffectPool`s, or hydrated weight/modifier caches.
2. **Dynamic State (`DynamicState.Derive(physical, catalog)`)**:
   - Regenerated from whole cloth on every physical-state commit via a pure derivation pipeline (hydrated `Equipped` & weights → `EffectPool` → carrying capacity/encumbrance → stateless `SubsystemEngine` effect/capacity evaluation → `AttackRoutine`s).
   - **Level Snapshots** collapse from cloning a full `CharacterSession` to `Slice(physical, level, ...)` (with any validation overlays applied inside `Slice`) followed by the same `DynamicState.Derive(...)` call.
3. **`CharacterSession` Coordinator & Scoped Batching**:
   - `CharacterSession` remains the sole owner of the Physical → Dynamic sync; nothing external triggers `Derive(...)`.
   - Commands may inspect `DynamicState` before mutating `PhysicalState`, and multi-step operations (including `Timeline` ticks) use `using (session.BeginBatch())` over typed `ADR-0027` commands to defer `DynamicState.Derive(...)` until the outermost batch exits.
4. **Stateless `SubsystemEngine` & Removal of `ICharacterContext`**:
   - `SubsystemEngine` becomes stateless per `SubsystemDefinition`, reading `(SubsystemState, DynamicState)` for derivation/validation and mutating `SubsystemState` using `DynamicState` for capacities.
   - `ICharacterContext` is deleted; `Derive(...)` passes explicit inputs and `Timeline` ticks run through `session.BeginBatch()`.
5. **Collapsed Inventory/Equipment CRUD**:
   - Parallel per-type methods (`Add*`, `Equip*`/`Unequip*`, `*FromChoice`, `RemoveThing`/`MoveItem`) collapse into ~6 uniform commands (`AddItem`, `MoveItem`, `RemoveItem`, `Equip`, `Unequip`, `SwapWeapons`) backed by an internal `InventoryLoadout` helper.

## Considered Options
- **Hardening `CharacterSession` / `ICharacterContext` in-place**: Rejected because it retains incremental `Equipped` mutation, dual state in `SubsystemEngine`, and 195-line session cloning for Level Snapshots.
- **Separate caller-driven `Physical` write and `Dynamic` read objects**: Rejected because callers would either have to trigger `Derive(...)` manually (reintroducing stale-read bugs) or `Physical` would have to hold `IRulesCatalog`, and many 3.5e writes (subsystem verbs, `Timeline` ticks) must inspect `DynamicState` to validate.

## Consequences
- Every write path goes through one Physical → `Derive(...)` transition; partial recomputation bugs disappear by construction.
- `CreateSessionAtLevel` cloning and `ICharacterContext` are eliminated.
- Existing `ICharacterSession` callers can migrate behind the session facade without a simultaneous UI rewrite, followed by collapsing the inventory/equipment surface.
