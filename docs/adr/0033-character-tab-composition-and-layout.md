---
status: accepted
---

# Character Tab Composition, Dock Layout, and All-Saves Graduation

> Replaces the `MainForm`-coupled `DynamicPanel` / `FlowLayoutPanel` Character tab hierarchy with a decoupled `CharacterTabControl` using `Dock = Top` reverse-inserted bare controls, `CardChrome` + child `Label`s, and conditional-delta graduation for the `All saves:` footer.

## Context

Previously, `pagCharacter` in `MainForm.Designer.cs` hosted `tblStatsMain` with four `FlowLayoutPanel` columns and 27 `DynamicPanel` instances coupled directly to `MainForm` via `Initialize(MainForm)`. `FlowLayoutPanel` (`TopDown`, `WrapContents = false`) does not support `Dock = Top` width stretching, causing manual width-sync fragility and spurious horizontal scrollbars, while `DynamicPanel` subclasses mixed raw WinForms layout with effect/toggle/parameter filtering and `MainForm` references that prevented lightweight unit testing without instantiating `MainForm`.

## Decision

1. **Decoupled `CharacterTabControl` & Composable Primitives**:
   - Replace `tblStatsMain` and the 4 legacy `FlowLayoutPanel`s with `CharacterTabControl : UserControl`, accepting `(ICharacterSession session, Action refreshEffects)` instead of `MainForm` (matching `BuildTabControl` and `TimelinePanel`).
   - Replace `DynamicPanel` with a lightweight `CharacterSectionControl` (open borderless subsection with `BuildTabPalette.Rule` underline, optional right-side header slot, and auto-collapse when empty) and extract `TextEffectPanel`'s effect/toggle/parameter filtering, `ContextMenuStrip` `SheetAction`s, and exhausted-use dimming into a composable `EffectListView` control.
   - Replace `LabeledField` with `ParameterStepper` (wrapping `NumericUpDown` with `BuildTabPalette` styling and an `_isUpdating` re-entrancy guard).
   - Retire `DynamicPanel` and all superseded legacy panel classes in the implementation PR, migrating `TextEffectPanelTests`, `SkillTextSectionPanelTests`, and `PactMagicEngineTests` to the new controls.

2. **Outer 4-Column `TableLayoutPanel` with Reverse-Inserted `Dock = Top` Controls**:
   - `CharacterTabControl` uses a 4-column `TableLayoutPanel` (`Non-Combat`, `Enemy Turn`, `My Turn`, `Misc`).
   - Each column is a scrollable `Panel` (`AutoScroll = true`) containing bare `Dock = Top` section controls added in reverse order (bottom-first), avoiding inner `TableLayoutPanel`s and `FlowLayoutPanel` width-sync hacks while subtracting vertical scrollbar width natively.

3. **`CardChrome` + Real Child `Label`s for Interactive Cards**:
   - `HeroStatCard`, `SaveCard`, `AttackCard`, and `AbilityCard` use `CardChrome` (or lightweight `Paint` borders/dividers) with real child `Label`s and `ParameterStepper`s so WinForms `ToolTip`, `ContextMenuStrip`, and DPI text scaling work natively without manual hit-test rectangles.

4. **Conditional-Delta Graduation for `All saves:` & Dedicated `SR` Section**:
   - Unconditional bonuses to all saves already appear in the `Fort`, `Ref`, and `Will` base totals. The `All saves:` amber footer is computed by taking each conditional save (e.g., `Fort saves vs <condition>`), subtracting its unconditional base save (`Fort saves`), and graduating any `"vs <condition>"` whose delta is identical across all three save types to `All saves:` (omitting it from the individual save cards). Inspecting `ALL_SAVES` directly for conditional suffixes is incorrect.
   - `SR` remains a dedicated collapsible `EffectListView` section positioned directly below `Saves` so it is never overlooked in a header.

## Considered Options

- **Keep `FlowLayoutPanel` columns with manual child width resizing**: Rejected due to WinForms scrollbar width oscillation and `Layout` event churn.
- **Inner `TableLayoutPanel` inside each scrollable column**: Rejected in favor of bare `Dock = Top` controls inserted bottom-first to minimize WinForms layout passes and handle nesting.
- **Custom `OnPaint` text + manual tooltip hit-testing on cards**: Rejected because native `Label`s give `ToolTip`, `ContextMenuStrip`, and DPI scaling directly.
- **Keep `DynamicPanel` / `TextEffectPanel` as test-only legacy classes**: Rejected per the repository dead-code gate.

## Consequences

- `pagCharacter` in `MainForm.Designer.cs` shrinks to `CharacterTabControl` and `TimelinePanel`, with zero `MainForm` back-references in Character tab controls.
- Character tab layout and section tests can host `CharacterTabControl` or individual sections inside a bare `new Form()` without loading `rules.json` via `MainForm`.
- `PlayMore35/UI/CharacterTab.prototype.html` must be archived and removed from `PlayMore35/UI/` before implementation commits land.
