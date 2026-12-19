# Class Reference Schema

Base and NPC classes in `docs/rules/content/classes/<class>.md` and prestige classes in `docs/rules/content/prestige-classes/<class>.md` follow a structured reference format:

```markdown
# <Class Name>

- **Source**: *<Sourcebook>*, pp. <Start>–<End>
- **Alignment**: <Alignment restriction (omit if specified under Requirements)>
- **Hit Die**: <d4 | d6 | d8 | d10 | d12>
- **Skill Points**: (<Base> + Int modifier) × 4 at 1st level; <Base> + Int modifier per additional level (base/NPC) OR <Base> + Int modifier per level (prestige)
- **Class Skills**: <Comma-separated skills with key ability>
- **Weapon and Armor Proficiency**: <Proficiencies and armor/shield restrictions (or note if none gained)>

## Requirements (prestige classes only, p. <Page>)
- **Alignment**: <Alignment restriction, if any>
- **Base Attack Bonus**: <+N, if any>
- **Skills**: <Skill N ranks, ...>
- **Feats**: <Feat 1, Feat 2, ...>
- **Spells / Spellcasting**: <Caster level or spell level requirement, if any>
- **Special**: <Other entry requirements, if any>

## Class Progression (Table <N>, p. <Page>)
<Progression table (1–20 for base/NPC; 1–10/1–5/etc. for prestige): Level, BAB, Fort, Ref, Will, Special, and Spells per Day / Spells Known / Spellcasting (+1 level of existing class) where applicable>

## Class Features
### <Feature Name>
- <Operative mechanics, formulas, action costs, DCs, scaling, limits; prefix level-gated bullets with `- **Nth level**:`>

### Spellcasting
- <For spellcasting classes, include casting type, ability, DC formula, and a pointer to `docs/rules/content/spell-lists/<class>.md`, or advancement rules for prestige classes>

## Ex-<Class>s (p. <Page>)
- <Alignment/code violation and multiclassing restrictions, if applicable>
```

When a class or prestige class involves a rules dysfunction or oversight, append `- **Rules Dysfunction** (\`dysfunction:<id>\`)` or `- **Rules Oversight** (\`oversight:<id>\`)` paired with `- **Human-Approved Correction**` beneath the affected field or feature (or append `(see [<Systemic Oversight>](...))` at the end of the line for systemic oversights).
