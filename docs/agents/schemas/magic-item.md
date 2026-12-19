# Magic Item Reference Schema

Magic items in `docs/rules/content/items/magic-items/` (organized alphabetically by category under the 300-line ceiling, using `properties/` for armor/shields and weapons) follow a structured reference format omitting narrative flavor text:

```markdown
### <Item Name>
- **Source**: *<Sourcebook>*, p. <Page>
- **Slot / Type**: <Body Slot | Ring | Rod | Staff | Wand | Potion | Scroll | Wondrous Item | Magic Armor | Magic Shield | Magic Weapon | Artifact>
- **Aura & Caster Level**: <Faint | Moderate | Strong | Overwhelming> <School(s)>; CL <N>th
- **Activation**: <Use-activated | Command word | Spell completion | Spell trigger | Continuous | None>
- **Price**: <Market price in gp, or "—"> | **Weight**: <Weight in lb., or "—"> *(omit Weight if N/A or inherited)*
- **Creation Prerequisites**: <Craft Feat>, <Spells/Special>; Cost <gp> gp, <xp> XP (omit for artifacts)
- **Mechanics**:
  - <Operative mechanical rules: enhancement bonuses, special abilities, charges/uses per day, save DCs, bonus types, stacking, restrictions>
```

For weapon/armor special abilities (e.g. *flaming*, *fortification*), use `+N bonus` (or `+N gp`) in **Price** and omit **Weight** if inherited from the base item.

When a magic item involves a rules dysfunction or oversight, append the two-part remediation fields directly beneath `Mechanics` (using `- **Rules Oversight** (\`oversight:<id>\`)` for editorial omissions or un-updated 3.0e remnants, or an inline `(see [...](...))` link for systemic oversights):

```markdown
- **Rules Dysfunction** (`dysfunction:<id>`): <State the contradiction, omission, or deadlock in rules-as-written.>
- **Human-Approved Correction**: <State the human-approved table ruling in plain tabletop language.>
```
