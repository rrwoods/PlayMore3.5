---
status: accepted
---

# Close session.Mutate with Invariant-Enforcing Commands

## Context
[ADR-0007](0007-deep-character-session-and-shared-rules-catalog.md) §4 introduced `session.Mutate(Action<Character>)` as a transactional boundary so sheet editors could modify `Character` fields without adding pass-through setters to `ICharacterSession`. In practice, exposing an open `Action<Character>` lambda failed the deletion and encapsulation tests:

- **Bypassed invariants**: Callers could mutate `classLevels`, `rolledHitDice`, `skillRanks`, `bonusLanguages`, `inventory`, and `feats` arbitrarily without synchronizing collection lengths, validating indices/ranges, or preserving `CharacterSession` invariants.
- **Leaked representation**: UI code-behind and tests coupled directly to raw mutable `Character` fields, forcing defensive list-padding during UI rendering rather than maintaining invariants at write time.
- **Pass-through boundary**: `Mutate` added no domain validation or intent—every caller wrote raw state transitions inline, scattering domain rules across `MainForm`, dialogs, and test fixtures.

## Decision
1. **Delete `session.Mutate(Action<Character>)`**:
   - Remove `Mutate(Action<Character>)` from `ICharacterSession` and `CharacterSession`, leaving zero production or test callers.
   - Supersede [ADR-0007](0007-deep-character-session-and-shared-rules-catalog.md) §4.
2. **Invariant-Enforcing Domain Commands**:
   - All character state modifications go through explicit, intent-revealing commands on `ICharacterSession` (such as `SetIdentity`, `SetAssignedAbilityScore`, `SetBonusLanguage`, `SetClassLevel`, `AddLevel`, `RemoveLastLevel`, `SetAbilityIncrement`, `SetRolledHp`, `SetSkillRanks`, `AddXpSession`, `RemoveXpSession`, `AddGpTransaction`, `RemoveGpTransaction`, `AddLocation`, `RenameInventoryLocation`, and progression slot commands).
   - Each command validates its inputs and concludes with `CharacterSession.CommitMutation()`, which atomically attaches timeline context, runs `SyncCollectionInvariants()`, invalidates level snapshot caches, and calls `Recalculate()`.

## Consequences
- `ICharacterSession` is a true domain boundary: callers cannot observe or produce half-synchronized `Character` collections.
- Headless presenters (`CharacterSheetPresenter`, `TabularLedgerViewModel`) and WinForms adapters depend solely on typed commands and read-only projections.
- Any new mutable character capability requires an explicit, validated command on `ICharacterSession` rather than an ad-hoc lambda.
