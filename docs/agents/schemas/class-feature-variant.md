# Class Feature Variant Reference Schema

**Classification Boundary**: Use `docs/rules/content/class-feature-variants/` when an option replaces a specific class feature with a **modified version of that same feature** that inherits or **counts as** the original feature (for prerequisites, feats, scaling, or subsystem rules).
- Trades a feature for an **unrelated** feature (does not count as the original) → [`alternative-class-feature.md`](alternative-class-feature.md)
- Replaces multiple features as a class/path package or modifies chassis (HD, BAB, saves, skills, spell list) → [`class-variant.md`](class-variant.md)
- Replaces one or more designated levels of a class (potentially HD, skills, and features at those levels) → [`substitution-level.md`](substitution-level.md)
- DM-controlled campaign-wide rule modifying a class feature across the campaign → `docs/rules/mechanics/variants/campaign-class-variants.md`

Class feature variants in `docs/rules/content/class-feature-variants/` follow this structured reference format:

```markdown
### <CFV Name>
- **Source**: *<Sourcebook>*, p. <Page>
- **Class**: <Base/prestige class> | **Level**: <Class level(s) gained>
- **Replaces**: <Exact class feature(s) or progression modified/replaced>
- **Counts As**: <Base feature identity & exact RAW inheritance scope (e.g., "Rage — otherwise identical to standard rage; scales with Greater/Mighty Rage")>
- **Prerequisites**: <Additional requirements beyond class level, or "None">
- **Benefit**:
  - <Complete operative mechanical rules, formulas, action economy, and scaling>
```
