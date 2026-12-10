# Substitution Level Reference Schema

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
