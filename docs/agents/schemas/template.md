# Template Reference Schema

Creature templates in `docs/rules/content/templates/` (under the 300-line ceiling) follow a structured reference format detailing all mechanical modifications applied to a base creature, omitting narrative flavor text:

```markdown
### <Template Name> (<Acquired | Inherited>)
- **Source**: *<Sourcebook>*, p. <Page>
- **Base Creature**: <Eligible creature types, alignments, or special prerequisites>
- **Size & Type**: <Type/subtype changes, size changes, or "Unchanged">
- **Hit Dice & Speed**: <HD die/type changes, movement modes/speeds, or "Unchanged">
- **AC**: <Natural armor adjustments or "Unchanged">
- **Attacks & Damage**: <Added/modified natural or special attacks, base attack/damage rules>
- **Special Attacks**:
  - **<Ability Name> (<Ex | Su | Sp | Ps>)**: <Operative mechanical rules, save type and DC formula, uses/day>
- **Special Qualities**:
  - **<Quality Name> (<Ex | Su | Sp | Ps>)**: <DR, SR, resistances, immunities, senses, weaknesses>
- **Abilities**: <Signed ability score adjustments, or "Unchanged">
- **Skills & Feats**: <Racial skill bonuses, class skill changes, bonus feats>
- **Environment / Organization / Advancement**: <Omit unless mechanically relevant (e.g. advancement rules)>
- **Alignment**: <Alignment change or restriction>
- **Challenge Rating**: <CR adjustment formula>
- **Level Adjustment**: <LA adjustment or "—">
```

When a template involves a rules dysfunction or oversight, append the two-part remediation fields directly beneath the entry (using `- **Rules Oversight** (\`oversight:<id>\`)` for editorial omissions or un-updated 3.0e remnants, or an inline `(see [...](...))` link for systemic oversights):

```markdown
- **Rules Dysfunction** (`dysfunction:<id>`): <State the contradiction, omission, or deadlock in rules-as-written.>
- **Human-Approved Correction**: <State the human-approved table ruling in plain tabletop language.>
```
