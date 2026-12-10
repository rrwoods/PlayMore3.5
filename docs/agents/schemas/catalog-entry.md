# General Catalog Entry Reference Schema

Discrete catalog entries lacking a dedicated schema (`armor-extras`, `diseases`, `drugs`, `infusions`, `item-kits`, `legacy-ability-menus`, `locations`, `mundane` items, `optional-material-components`, `organizations`, `planar-touchstones`, `poisons`, `psionic-mantles`, `recitations`, `regional-backgrounds`, `salient-divine-abilities`, `services`, `skill-tricks`, `special-materials`, `special-modifications`, `stronghold-components`, `teamwork-benefits`, `traits`, `traps`, `vehicles-and-strongholds`) follow this structured reference format:

```markdown
### <Entry Name>
- **Source**: *<Sourcebook>*, p. <Page>
- **Category / Type**: <Subcategory, slot, or classification, if applicable>
- **Prerequisites / Requirements**: <Prerequisites, cost, craft/purchase DC, or "None">
- **Mechanics**:
  - <Complete operative mechanical rules: exact triggers, formulas, bonus types, rounding, durations, save DCs, action economy, and failure/retry consequences>
```

Omit fields that do not apply to the catalog kind, and include inline GFM tables whenever the entry defines a progression, price tier, or modifier matrix.
