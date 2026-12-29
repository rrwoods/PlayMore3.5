# Coding Standards

## Code Architecture and Test Seams

- **Preserve UI encapsulation**: Forms and presentation controls must not expose mutable state setters solely to satisfy unit test fixtures. Inject dependencies via constructor overloads (e.g. `MainForm(ICharacterSession session) : this()`) or test-visible factories.
- **Explicit constructor deserialization and schema stability (No shims)**: Domain types implement `IJsonable` with explicit `new Type(JObject)` constructors. Never introduce JSON fallbacks, adapter shims, or deprecated forwarding constructors (see `docs/adr/0008-explicit-constructor-deserialization-and-schema-stability.md`).
- **Escalate runtime JSON round-trips as architectural design gaps**: Reserve `ToJson()` and `JToken` traversal for persistence. If an in-memory operation seems to require a JSON round-trip, pause implementation, surface the root design gap to the user, and suggest a grilling session to resolve it in the architecture rather than shipping a workaround.
- **Favor composition over inheritance**: Inheritance is for type reuse and polymorphism (so a base type can be reused by callers), not so derived classes can reuse base implementation code. Use composition and delegation to share behavior.

## Subsystem Architecture

- **Single concrete `SubsystemEngine` (No `ISubsystemEngine` shim)**: Subsystems are driven by a single concrete `SubsystemEngine` configured by declarative `SubsystemDefinition` JSON (see `docs/adr/0006-declarative-subsystems-and-primitive-verbs.md`). Never introduce per-subsystem engine classes, interface shims (`ISubsystemEngine`), or runtime `SheetAction` parser registrations.
- **Zero class or subsystem literacy in C# engine code (ADR 0019)**: Core C# engine code (`SubsystemEngine`, `CharacterSession`, `EffectPool`, `SheetAction`) must remain blind to specific character classes (`Warblade`, `Crusader`, `Swordsage`, `Binder`) and subsystem element names, and `MainForm` must not hold bespoke legacy subsystem controls or literacy (see `docs/adr/0019-content-agnostic-subsystem-engine-and-declarative-state-capacities.md`). Express subsystem state machines, level gating, and composite verbs declaratively in JSON via canonical steps (`ExecuteStep`, `InvokeElementVerb`). `/code-review` audits this directly.
- **Native domain vocabulary**: Declarative subsystem verbs, JSON definitions, and UI controls speak their canonical D&D 3.5e terminology for the User, Verb, and Subsystem Element (e.g. `bind_good_pact`, `adopt_stance`, `recover`, `deal`).
- **Immutable catalog loading via `IRulesCatalog`**: Load subsystem content definitions (`vestiges.json`, `maneuvers.json`, `spells.json`) via `IRulesCatalog` to share immutable data across sessions without redundant file parsing (see `docs/agents/subsystems.md`).

## WinForms and `Designer.cs` Layout

- **`ScrollableControl` layout resets**: Before calling `Controls.Clear()` or toggling `AutoScroll` inside `SuspendLayout()`, explicitly reset `AutoScrollPosition = Point.Empty` and `AutoScroll = false`. Otherwise, WinForms offsets newly added child control coordinates relative to the negative `DisplayRectangle.Y` scroll position, causing rows to drift out of bounds when `AutoScroll` is later disabled.
- **Sibling bounds and Z-order in `*.Designer.cs`**: When placing or resizing controls on a `TabPage` or `Panel`, verify bounding-box coordinates (`Location` and `Size`) against sibling controls on the same parent and check `Controls.Add(...)` Z-order so top-anchored or expanding panels are not occluded.
- **Navigating large files (`*.Designer.cs` and `PlayMore35/Resources/*.json`)**: `MainForm.Designer.cs` separates control initialization from field declarations by ~1,800 lines, and `PlayMore35/Resources/rules.json` exceeds 5,700 lines. Run `git grep -n` against `PlayMore35/UI/` / `PlayMore35/MainForm.Designer.cs` or `PlayMore35/Resources/*.json` first to locate exact line numbers, then view small targeted line slices rather than reading large files in sequential chunks or spawning a research subagent for targeted lookups.
- **`.csproj` `<SubType>` metadata**: Every `Form`, `UserControl`, or `Component` file added to `PlayMore35/PlayMore35.csproj` must include the matching `<SubType>` child element (`Form`, `UserControl`, or `Component`) so Visual Studio does not dirty the project file on open (enforced by `BaselineTests.PlayMore35Csproj_WinFormsTypesHaveExpectedSubType`).
- **Never dispose/rebuild a `ComboBox` synchronously inside `SelectedIndexChanged`**: Destroying a `ComboBox` handle while `ComboBox.WndProc` / `ComboBoxChildNativeWindow.WndProc` is still on the native stack causes a native `AccessViolationException` in `comctl32.dll`. Update in-place or defer control teardown with `BeginInvoke`.

## Testing Performance and UI Boundaries

- **No UI-opening tests**: Never call `Form.Show()`, `Form.ShowDialog()`, or `Application.DoEvents()` in tests. Test behavioral logic in ViewModels, Coordinators, or headless `UserControl` / `Form` instances (without `.Show()`), and avoid `new MainForm(session)` except for at most 1–2 non-shown smoke tests where thin WinForms-only wiring cannot be tested otherwise.
- **No styling or pixel-layout tests**: Do not write automated tests for fonts, DPI scaling, control overlap, or label clipping; styling and layout are verified visually.

## Rules Provenance in Code and Tests

- **Applies to mechanics only**: Binds actual game rules logic (math formulas, stacking, prerequisites, modifiers, subsystem interactions, and `rules.json` entries). Does not apply to application presentation schema or UI layout categorization.
- **Never fabricate citations**: Citations must come exclusively from user-supplied primary sources in the plan or issue. Unit tests validating a game rule must cite the user-supplied primary source (book and page) in test comments or names.

## Content JSON Conventions

- **Lowercase feature, effect, and ACF names**: Default JSON `name` fields to lowercase for `ClassFeature` entries, nested `Effect` entries inside class features, and top-level `FeatureModification` entries (e.g., `"shadow shaper (Int to Hide)"`, `"skilled city-dweller (Ride → Tumble)"`). Retain capitalization for proper nouns, D&D abbreviations (`DR`, `DC`, `AC`, `SR`, `Int`, `Wis`), and proper-cased game terms (feats like `"Improved Trip"`, skills like `"Hide"`). Keep top-level `CharacterClass`, `ClassVariant`, and `SubstitutionLevel` names in Title Case.
- **Omit redundant `ClassFeature.id`**: Omit `id` on new `ClassFeature` entries unless disambiguation is required (e.g., `"Rage 1"`).
