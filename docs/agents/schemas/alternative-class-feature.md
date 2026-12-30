# Alternative Class Feature Reference Schema

**Classification Boundary**: Use `docs/rules/content/alternative-class-features/` when a modular opt-in option trades one or more standard class features for one or more **unrelated** features that do **not** count as the replaced feature, and remains compatible with Class Variants (and other ACFs) that retain the replaced feature(s).
- Replaces a feature with a modified version that **counts as / inherits** the original feature → [`class-feature-variant.md`](class-feature-variant.md)
- Mutually exclusive full-class or path-based variant (incompatible with other Class Variants of the same class) that replaces multiple features as a package and/or modifies chassis (HD, BAB, saves, skills, spell list) → [`class-variant.md`](class-variant.md)
- Replaces one or more designated levels of a class (potentially HD, skills, and features at those levels) → [`substitution-level.md`](substitution-level.md)

Alternative class features in `docs/rules/content/alternative-class-features/` follow this structured reference format:

```markdown
### <ACF Name>
- **Source**: *<Sourcebook>*, p. <Page>
- **Class**: <Base/prestige class> | **Level**: <Class level(s) gained>
- **Replaces**: <Exact class feature(s) or progression replaced>
- **Prerequisites**: <Additional requirements beyond class level, or "None">
- **Benefit**:
  - <Complete operative mechanical rules, formulas, action economy, and scaling>
```
