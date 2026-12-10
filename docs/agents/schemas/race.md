# Race Reference Schema

Races in `docs/rules/content/races.md` (or `docs/rules/content/races/` if split under the 300-line ceiling) follow a structured reference format. Omit any optional field that does not apply (e.g., `<Monster> as Characters` entries include the racial HD, skills, feats, natural armor/attacks, proficiencies, special attacks/qualities, and level adjustment fields as needed, either at the top level or under **Racial Traits**):

```markdown
### <Race Name>
- **Source**: *<Sourcebook>*, p. <Page>
- **Type**: <Creature type (and subtypes), if non-humanoid or specified>
- **Size & Speed**: <Size category>; base land speed <Speed> ft. (<armor/movement exceptions, other movement modes>)
- **Ability Adjustments**: <Signed adjustments, or "None">
- **Favored Class**: <Class name, or "Any">
- **Languages**: Automatic: <Languages>. Bonus: <Languages>.
- **Level Adjustment**: <+N, "+0", or "—">
- **Racial Hit Dice**: <N>d<die> <type> HD (BAB +<N>; Fort +<N>, Ref +<N>, Will +<N>)
- **Racial Skills**: <multiplier> × (<base> + Int mod) skill points; class skills: <Skill list>; <racial skill bonuses>
- **Racial Feats**: <N> feats (plus <Bonus feats>, if any)
- **Weapon & Armor Proficiency**: <Weapon, armor, and shield proficiencies from racial HD/type>
- **Natural Armor**: +<N> natural armor bonus
- **Natural Attacks**: <Weapon(s) and damage, primary/secondary>
- **Special Attacks**: <Operative mechanical rules, DCs, CLs>
- **Special Qualities**: <Senses, immunities, resistances, DR, SR, etc.>
- **Racial Traits**:
  - **<Trait Name>**: <Operative mechanical rules, bonus types, DCs, SLAs, senses, weapon familiarities>
```
