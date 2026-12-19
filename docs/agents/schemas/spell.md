# Spell & Spell List Reference Schema

Spells in `docs/rules/content/spells/` (organized alphabetically under the 300-line ceiling; epic spells in `docs/rules/content/spells/epic/`) follow a structured reference format omitting narrative flavor text:

```markdown
### <Spell Name>
- **Source**: *<Sourcebook>*, p. <Page>
- **School**: <School> [(<Subschool>)] [[<Descriptors>]]
- **Level**: <Class/Domain> <Level>, ...
- **Components**: <V, S, M, F, DF, XP>
- **Casting Time**: <Action / Time> | **Range**: <Range>
- **Target**: <Target (omit if N/A or not present)>
- **Effect**: <Effect (omit if N/A or not present)>
- **Area**: <Area (omit if N/A or not present)>
- **Duration**: <Duration> [(D)]
- **Saving Throw**: <Save | None> | **Spell Resistance**: <Yes | No | Yes (harmless)>
- **Mechanics**:
  - <Operative mechanical rules: damage/healing formulas, level caps, conditions, bonuses/penalties with types, dispel/dismissal rules, costly material/focus/XP details>
```

When a spell involves a rules dysfunction or oversight, append the two-part remediation fields directly beneath `Mechanics` (using `- **Rules Oversight** (\`oversight:<id>\`)` for editorial omissions or un-updated 3.0e remnants, or an inline `(see [...](...))` link for systemic oversights):

```markdown
- **Rules Dysfunction** (`dysfunction:<id>`): <State the contradiction, omission, or deadlock in rules-as-written.>
- **Human-Approved Correction**: <State the human-approved table ruling in plain tabletop language.>
```

## Spell Lists

Class and domain spell lists in `docs/rules/content/spell-lists/<class>.md` list spells by spell level, citing the sourcebook and page, and noting any costly material/XP components or school/descriptor tags where relevant:

```markdown
# <Class> Spell List

- **Source**: *<Sourcebook>*, pp. <Start>–<End>

## <N>th-Level <Class> Spells
- **<Spell Name>**: <One-line mechanical summary, costly component/XP note if any>.
```
