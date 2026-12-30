# Class Variant Reference Schema

**Classification Boundary**: Use `docs/rules/content/class-variants/` when an option is a mutually exclusive full-class or path-based variant (explicitly incompatible with other Class Variants of the same class) that replaces multiple features as a package and/or modifies the class's chassis (Hit Die, BAB, saves, skill points, class skills, proficiencies, alignment, or spell list).
- Trades one or more features for one or more **unrelated** features (modular opt-in, compatible with Class Variants that retain the replaced features) → [`alternative-class-feature.md`](alternative-class-feature.md)
- Replaces a feature with a modified version that **counts as / inherits** the original feature → [`class-feature-variant.md`](class-feature-variant.md)
- Replaces one or more designated levels of a class without interrupting progression → [`substitution-level.md`](substitution-level.md)
- DM-controlled campaign-wide rule modifying a class across the campaign → `docs/rules/mechanics/variants/campaign-class-variants.md`

Class variants in `docs/rules/content/class-variants/` follow this structured reference format:

```markdown
### <Class Variant Name>
- **Source**: *<Sourcebook>*, p. <Page>
- **Base Class**: <Class modified>
- **Alignment / Prerequisites**: <Restrictions or requirements, or "None">
- **Hit Die**: <dN> | **Skill Points**: <N + Int mod> | **BAB**: <Progression> | **Saves**: <Good/Poor saves> *(omit any field that is as base class, or use "As base class")*
- **Class Features**:
  - **Gains**: <New or modified class features with exact level, formulas, and mechanics>
  - **Loses**: <Base class features removed>
```
