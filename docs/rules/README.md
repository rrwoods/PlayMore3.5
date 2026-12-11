# Rules Library

Progressively disclosed D&D 3.5e game rules and citations.

## Primary Sources & Extraction

- **Sourcebooks & PDF Paths**: Primary source PDFs (Player's Handbook, Tome of Battle, etc.) are located outside the workspace at `C:\Users\rickr\Documents\D&D notes\resources\books\`. For extraction tooling, PyMuPDF environments, and page calibration, see [Sourcebooks Guide](../agents/sourcebooks.md).
- **Rules Templates & Schemas**: For rules provenance, the 300-line progressive disclosure ceiling, and the Schema Index, see [Rules Templates & Schemas](../agents/rules-template.md) and [Schema Index](../agents/schemas/).
- **Domain Structure**: For mechanics vs content separation and ADR conventions, see [Domain Structure](../agents/domain.md).

## Library Layout

- `mechanics/`: Systemic D&D 3.5e rules logic (modifiers, stacking, `skills/`, creature subtypes, subsystem interactions), named by topic without sourcebook abbreviations.
- `content/`: Discrete selectable/enumerable game entities (including `PlayMore35/Resources/*.json` mirrors and subsystem-unique catalogs such as `soulmelds/`, `soulmeld-lists/`, `mysteries/`, `utterances/`, `recitations/`, `psionic-mantles/`, `power-lists/`), organized in one unified alphabetical list of **Alphabetical Volumes** per subdirectory without sourcebook abbreviations or subsystem/tier sidecar files (except `maneuvers/`, organized by discipline). Redundant kind-prefixes (`Ring of `, `Rod of `, `Staff of `) are stripped for sorting and volume filenames only when they apply to the entire list, and `<start>-<end>` ranges use the minimum letters needed to disambiguate.
- `subsystems/`: Systemic subsystem mechanics only (how each subsystem works, with no `mechanics/` subfolders and no discrete content catalogs), named by topic without sourcebook abbreviations.
