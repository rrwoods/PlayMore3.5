# Rules Library

Progressively disclosed D&D 3.5e game rules and citations.

## Primary Sources & Extraction

- **Sourcebooks & PDF Paths**: Primary source PDFs (Player's Handbook, Tome of Battle, etc.) are located outside the workspace at `C:\Users\rickr\Documents\D&D notes\resources\books\`. For extraction tooling, PyMuPDF environments, and page calibration, see [Sourcebooks Guide](../agents/sourcebooks.md).
- **Rules Templates & Schemas**: For rules provenance, the 300-line progressive disclosure ceiling, and the Schema Index, see [Rules Templates & Schemas](../agents/rules-template.md) and [Schema Index](../agents/schemas/).
- **Domain Structure**: For mechanics vs content separation and ADR conventions, see [Domain Structure](../agents/domain.md).

## Library Layout

- `mechanics/`: Systemic D&D 3.5e rules logic (modifiers, stacking, subsystem interactions).
- `content/`: Specific content reference entries mirroring `PlayMore35/Resources/*.json` (feats, maneuvers, items, spells).
- `subsystems/`: Dedicated subsystem arbitration files.
