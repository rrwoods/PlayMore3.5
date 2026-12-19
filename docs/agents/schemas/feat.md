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

When a feat involves a rules dysfunction or oversight, append the two-part remediation fields directly beneath `Benefit`:

```markdown
- **Rules Dysfunction** (`dysfunction:<id>`): <State the contradiction, omission, or deadlock in rules-as-written.>
- **Human-Approved Correction**: <State the human-approved table ruling in plain tabletop language.>
```

For obvious editorial omissions or un-updated 3.0e remnants, use `- **Rules Oversight** (\`oversight:<id>\`)` instead of `Rules Dysfunction` (or append `(see [<Systemic Oversight>](...))` at the end of the affected line when governed by a systemic rule).
