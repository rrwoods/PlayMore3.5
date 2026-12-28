# Substitution Level Reference Schema

**Classification Boundary**: Use `docs/rules/content/substitution-levels/<name>.md` (one file per substitution-level set) when an option replaces one or more designated levels of a class (potentially changing Hit Die, skill points, class skills, and/or features at those levels) without interrupting class progression.
- Trades a feature for an **unrelated** feature → [`alternative-class-feature.md`](alternative-class-feature.md)
- Replaces a feature with a modified version that **counts as / inherits** the original feature → [`class-feature-variant.md`](class-feature-variant.md)
- Full-class or path-based variant modifying chassis or multiple features across the class → [`class-variant.md`](class-variant.md)

Substitution levels in `docs/rules/content/substitution-levels/<name>.md` (one file per substitution-level set) follow this structured reference format:

```markdown
# <Substitution Level Set Name>

- **Source**: *<Sourcebook>*, p. <Page>
- **Class**: <Base class>
- **Requirements**: <Race, subtype, deity, alignment, planar, creature-type, or organization requirements>
- **Hit Die**: <dN> | **Skill Points**: <N + Int mod per level> | **Class Skills**: <Changes to class skill list, or "As base class">

| Level | Base Attack Bonus | Fort | Ref | Will | Special |
| :---: | :---: | :---: | :---: | :---: | :--- |
| <Nth> | <+N> | <+N> | <+N> | <+N> | <Gained / modified features> |

## Substitution Features
- **<Feature Name> (<Nth>)**: Replaces <base feature>. <Complete operative mechanical rules, formulas, and scaling>.
```
