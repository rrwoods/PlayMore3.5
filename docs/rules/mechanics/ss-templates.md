# Savage Species Template Mechanics

- **Source**: *Savage Species*, pp. 111–114, 142–144

## Adding a Template

- **Acquired vs. Inherited**: An **acquired template** is added to a creature at any time after birth/creation once it meets the prerequisites. An **inherited template** is born with the creature.
- **Order of Application**: Build the base monster or character normally (including racial HD and class levels) and apply the template on top. Do not regress a monster to 1 HD before applying a template.
- **Missing Entries**: If a template lacks an entry for a statistic category, retain the base creature's entry.
- **Level Adjustment**: A template's LA adds to the base creature's LA. LA applies only if the resulting templated creature has Intelligence 3 or higher.

## Hit Dice, Hit Points, and Derived Statistics

- **Hit Dice Changes**:
  - *Unchanged HD* (e.g., Celestial, Fiendish, Half-Celestial, Half-Fiend): Retain base HD and hp unless Constitution modifier changes.
  - *HD Change (Base/Racial HD)* (Feral, Gelatinous, Half-Dragon, Incarnate Construct, Insectile, Monstrous Beast, Multiheaded, Reptilian, Symbiotic, Tauric, Winged, Yuan-Ti): Change the size of the creature's racial Hit Dice (or as specified by the template); class Hit Dice remain unchanged unless the template specifies otherwise.
  - *HD Completely Change* (Ghost, Ghost Brute, Lich, Mummified, Spectral, Umbral, Vampire, Wight, Wraith): Change all existing Hit Dice—and any future Hit Dice gained from class levels—to the template's Hit Die type (typically `d12`).
- **Average Hit Points by Die Type**: `d4` = 2.5 | `d6` = 3.5 | `d8` = 4.5 | `d10` = 5.5 | `d12` = 6.5 | `d20` = 10.5. Each 2-point step in die size changes average hp by 1 per HD.
- **Base Attack Bonus & Base Saves**: Templates do not change BAB or base saving throw progressions unless explicitly stated (e.g., Incarnate Construct changes good save to Fortitude). Recalculate attack bonuses and saves only for ability score, size, or feat changes.
- **Natural Weapon Damage & Strength**: Single natural weapon or two-handed weapon adds `1.5 × Str` bonus; multiple attacks add `1 × Str` to primary and `0.5 × Str` to secondary attacks.
- **Skills & Feats**: Templates generally do not change HD count and therefore do not grant retroactively recalculated skill points or feats unless explicitly stated. Skills listed for the base creature and new skills granted by the template are treated as class skills. If a template changes skill points per HD or feat progression, that change applies only to HD/levels gained after the template is applied.

### Face/Reach (Space/Reach) by Size

| Creature Size | Face (Space) | Natural Reach |
| :--- | :--- | :--- |
| Fine | 1/2 ft. | 0 ft. |
| Diminutive | 1 ft. | 0 ft. |
| Tiny | 2 1/2 ft. | 0 ft. |
| Small | 5 ft. | 5 ft. |
| Medium-size | 5 ft. | 5 ft. |
| Large (tall) | 10 ft. | 10 ft. |
| Large (long) | 10 ft. | 5 ft. |
| Huge (tall) | 15 ft. | 15 ft. |
| Huge (long) | 15 ft. | 10 ft. |
| Gargantuan (tall) | 20 ft. | 20 ft. |
| Gargantuan (long) | 20 ft. | 10 ft.–15 ft. |
| Colossal (tall) | 30 ft. | 25 ft. |
| Colossal (long) | 30 ft. | 15 ft. |

## Adding a Template, Step by Step

1. **Size & Abilities**: Apply size modifiers to AC, attack rolls, natural armor, and ability scores (if not already included in the template's Abilities line), then add the template's ability adjustments.
2. **Constitution**: Recalculate hp (using new Con modifier and any HD die change), Fortitude saves, and Concentration.
3. **Dexterity**: Recalculate Initiative, AC (including size and natural armor), Reflex saves, Dex-based skills, and Weapon Finesse attack rolls.
4. **Strength**: Recalculate melee attack rolls (non-Finesse), damage rolls, and Str-based skills.
5. **Intelligence & Wisdom**: Recalculate Int-based skills, Will saves, and Wis-based skills.
6. **Save DCs**: Recalculate DCs for remaining base special abilities using `10 + 1/2 monster HD + key ability modifier` (do not include class-level HD unless specified). Key ability mapping:
   - **Strength**: Force, crushing, binding, constriction.
   - **Dexterity**: Movement restrictions, missile hits, entanglement, webs.
   - **Constitution**: Bodily effects, poison, breath weapons.
   - **Intelligence**: Illusion effects.
   - **Wisdom**: Mental or perception effects (except charms/compulsions).
   - **Charisma**: Spell-like abilities, gaze attacks, charms, compulsions, energy drain, and any DC normally based on a nonability (such as Constitution for undead).
7. **New Traits & CR**: Add new special attacks, special qualities, racial skill bonuses, bonus feats, and update CR.

## Multiple Templates

### The Type Pyramid (Base to Top)

When applying multiple templates, the last template applied determines the creature's type **unless** the creature's current type is higher on the Type Pyramid:

1. **Tier 1 (Base)**: Animal, Humanoid, Vermin
2. **Tier 2**: Magical Beast, Monstrous Humanoid
3. **Tier 3**: Fey, Giant
4. **Tier 4**: Dragon, Humanoid (Shapechanger)
5. **Tier 5**: Aberration
6. **Tier 6**: Elemental, Ooze, Plant
7. **Tier 7 (Top)**: Construct, Outsider, Undead

Once a creature becomes Construct, Outsider, or Undead, its type cannot be changed by subsequent templates (except specialized spells/templates such as *incarnate construct*).

### Application Order & Eligibility

- Apply templates sequentially, one at a time. After each template, verify that the resulting creature still meets all type, alignment, and ability score prerequisites for the next template.
- **Physical Scores**: Undead and constructs lack Constitution scores and cannot take templates requiring a living creature or Constitution score.
- **Mental Nonabilities**: A creature lacking Intelligence (e.g., an ooze or vermin) can take templates that do not specify a minimum Intelligence requirement (e.g., Celestial), but cannot take templates that require a minimum Intelligence (e.g., Half-Celestial requires Int 4+).
- **Halves Become Quarters**: Combining two half-templates (e.g., Half-Celestial + Half-Dragon) produces a quarter-celestial/quarter-dragon creature.
- **Subtypes**: The pyramid governs creature **type**, not subtypes. A creature may have multiple subtypes (generally one humanoid subtype, up to two alignment subtypes, one elemental/energy subtype, and any number of descriptor subtypes such as aquatic, incorporeal, or reptilian).

### Notes on Specific Templates

- **Celestial / Fiendish**: Base creature must be living (cannot be applied to undead or constructs); can be applied to outsiders.
- **Ghost / Ghost Brute / Spectral / Umbral / Wraith**: Base creature Ex abilities that depend on physical attacks no longer function except against ethereal creatures; Su and Sp abilities function normally unless they require physical contact (breath weapons cease functioning). Spectral, Umbral, and Wraith creatures are not spawn of spectres/shadows/wraiths unless the base creature is humanoid; otherwise they are independent incorporeal undead.
- **Half-Celestial / Half-Dragon / Half-Fiend**: Retain wings if another template is layered on top (if both grant wings, half-celestial/half-fiend wings take precedence over half-dragon wings).
- **Lycanthrope**: Applies only to humanoids. If another template changes the type away from humanoid, a lycanthrope with that template must be a natural lycanthrope. Other templates affect only the lycanthrope's humanoid (true) form.
- **Multiheaded**: Retains multiple heads if additional templates are applied.
- **Reptilian**: If combined with a desert template, gains burrow speed equal to half land speed and loses swim speed; if combined with a cold template, Reptilian Climate/Terrain takes precedence.
