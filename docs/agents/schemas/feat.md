# Feat Reference Schema

Feats in `docs/rules/content/feats/` follow this structured reference format:

```markdown
### <Name>
- **Status**: Verified Reference Entry
- **Source**: *<Sourcebook>*, p. <Page>
- **Type**: <Optional feat type(s) / descriptors, e.g. [Fighter bonus](../../mechanics/feats.md#fighter-bonus)>
- **Prerequisites**: <Prerequisites, or omit if None>
- **Benefit**:
  - <Operative mechanical rules in tabletop language>
  - <If conditional or multi-part (e.g. adept vs. non-adept, secondary grants), use structured sub-bullets>
```

When a feat involves a rules dysfunction, append the two-part dysfunction fields directly beneath `Benefit`:

```markdown
- **Rules Dysfunction** (`dysfunction:<id>`): <State the contradiction, omission, or deadlock in rules-as-written.>
- **Human-Approved Correction**: <State the human-approved table ruling in plain tabletop language.>
```
