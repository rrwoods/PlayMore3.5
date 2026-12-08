---
status: accepted
---

# Converge Feat onto SubsystemElement

## Context
Feats (`PlayMore35/CharacterChoices/Feat.cs` and `PlayMore35/Resources/feats.json`) were previously modeled as a standalone `CharacterChoices` class separate from `SubsystemElement` (`PlayMore35/Subsystems/SubsystemElement.cs`). That split created two problems:
1. **UI duplication pressure**: `LevelDetailsDialog` rendered feat slots as plain `ComboBox`es (showing only feat names), while feat sub-choices (e.g., *Martial Study* maneuvers) used `ElementReceptorControl` and `DefaultElementPicker` with rich rulebook details (`Subtitle`, `MetadataLines`, `Warnings`, `Description`, `SourceText`).
2. **Capability asymmetry**: `Feat` carried `NewStats`, `Flags`, `Parameters`, `ClassSkills`, `Subsystems`, and `Choices` (`ChoiceDescriptor`), whereas `SubsystemElement` only carried `Properties`, `Verbs`, and `Effects`. Future subsystems (such as vestiges, soulmelds, and spells) also need `NewStats`, `Flags`, `Parameters`, and `Choices`.

## Decision

1. **Extend `SubsystemElement` with Character-Grant & Choice Capabilities**:
   - Move `NewStats`, `Flags`, `Parameters`, `ClassSkills`, `Subsystems`, and `Choices` (`ChoiceDescriptor`) onto `SubsystemElement` (and its JSON serialization/deserialization).
   - Retire the standalone `Feat` class; `GameRulesCatalog.Feats` stores `SubsystemElement` instances directly.

2. **Reshape `feats.json` to `SubsystemElement` Schema**:
   - Promote `"name"` to the top level of each entry.
   - Move the mechanical `Effect` from `"benefit"` into `"effects": { "passive": [ ... ] }`.
   - Preserve `"descriptors"` (used for subtitle tags), `"prerequisites"`, `"source"`, `"choices"`, `"class skills"`, `"subsystems"`, `"flags"`, `"parameters"`, and `"stats"`.
   - Support an optional `"description"` string for verified feat rules text. When `"description"` is absent or empty, `DefaultElementPicker` renders intentional placeholder text rather than leaving a blank gap.

3. **Register `"feats"` as a Catalog-Only `SubsystemDefinition` for Picker Discovery**:
   - Declare a `"feats"` entry in `subsystems.json` with `element_type: "feat"` and `details_display` (`subtitle_template` for `descriptors`, `metadata` for `Prerequisites`, `description`, `source`), without `slot_groups` or a `state_machine`.
   - Keep feat acquisition timing and slot binding in `ProgressionSlotKey` and `FeatAssignment` (`CharacterSession`) so temporal prerequisites (`AcquisitionLevel` / `LevelSnapshot`) remain intact.

4. **Use `ElementReceptorControl` + `DefaultElementPicker` in `LevelDetailsDialog`**:
   - Replace feat slot `ComboBox`es in `LevelDetailsDialog` with `ElementReceptorControl`s wired to `PickerHost` and `DefaultElementPicker`.

## Considered Options

- **Shared Picker Core with Separate `Feat` Model**: Extract a generic picker UI shell / `ElementDetailsModel` renderer while keeping `Feat` separate from `SubsystemElement`. Rejected because `SubsystemElement` still needed `NewStats`, `Flags`, `Parameters`, and `Choices` for upcoming subsystems anyway, and converging avoids maintaining two parallel element-grant models.
- **Adapter / Shim Wrapping `Feat` as `SubsystemElement`**: Rejected because maintaining a runtime translator solely for `DefaultElementPicker` adds unnecessary indirection and violates project anti-shim standards.

## Consequences

- `DefaultElementPicker` renders feats natively with search, "Hide invalid choices", warning badges, subtitle tags (`descriptors`), `Prerequisites` metadata, description (or placeholder), and `Source` footer.
- Vestiges, soulmelds, spells, and other `SubsystemElement`s gain `stats`, `flags`, `parameters`, `class skills`, `subsystems`, and `choices` without further schema splits.
- `feats.json` (~2,920 lines), `GameRulesCatalog`, `EffectPool`, `CharacterSession`, `LevelDetailsDialog`, and feat tests must be migrated to `SubsystemElement`.
