# Tainted Scholar

- **Source**: *Heroes of Horror*, pp. 113–116
- **Hit Die**: d6
- **Skill Points**: 2 + Int modifier per level
- **Class Skills**: Concentration (Con), Craft (Int), Decipher Script (Int), Intimidate (Cha), Knowledge (all skills, taken individually) (Int), Spellcraft (Int)
- **Weapon and Armor Proficiency**: No additional proficiencies gained.

## Requirements (p. 113)
- **Skills**: Concentration 8 ranks, Knowledge (arcana) 4 ranks
- **Spellcasting**: Ability to cast 1st-level arcane spells or use least invocations (warlock)
- **Taint**: Moderate or greater depravity.

## Class Progression (Table 5–8, p. 115)

| Level | BAB | Fort | Ref | Will | Special | Spellcasting |
| :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| 1st | +0 | +0 | +0 | +2 | Blood component, level advancement, tainted spellcasting, taint suppression | +1 level of existing arcane spellcasting class |
| 2nd | +1 | +0 | +0 | +3 | Secret | +1 level of existing arcane spellcasting class |
| 3rd | +1 | +1 | +1 | +3 | Lore | +1 level of existing arcane spellcasting class |
| 4th | +2 | +1 | +1 | +4 | Secret | +1 level of existing arcane spellcasting class |
| 5th | +2 | +1 | +1 | +4 | Outré lore | +1 level of existing arcane spellcasting class |
| 6th | +3 | +2 | +2 | +5 | Secret | +1 level of existing arcane spellcasting class |
| 7th | +3 | +2 | +2 | +5 | Aberrant lore | +1 level of existing arcane spellcasting class |
| 8th | +4 | +2 | +2 | +6 | Secret | +1 level of existing arcane spellcasting class |
| 9th | +4 | +3 | +3 | +6 | Heretical lore | +1 level of existing arcane spellcasting class |
| 10th | +5 | +3 | +3 | +7 | Secret | +1 level of existing arcane spellcasting class |

## Class Features

### Spellcasting
- Advances spells per day, caster level, and spells known (if applicable) of an existing arcane spellcasting class at every level (1st–10th).

### Blood Component (Su)
- **1st level**: Free action while casting to take 1 point of damage (not reduced by DR) to substitute blood for non-costly material components (or enhance a spell with no material component or with a costly component > 1 gp, which must still be provided) and raise the spell's caster level by `+1`.

### Level Advancement
- **1st level**: Before 10th level of tainted scholar, advancing a level in any other class requires a Will save (DC `10 + depravity score`); on failure, the character must advance in tainted scholar instead. At 10th level, can advance in other classes freely.

### Tainted Spellcasting (Su)
- **1st level**: Replaces normal spellcasting ability score with taint scores:
  - Minimum depravity score `>= spell level` to cast.
  - Bonus spells based on `10 + depravity score`.
  - Spell save DC = `10 + spell level + 1/2 corruption score`.
- Each time an arcane spell is cast, Will save (DC `10 + spell level`) or depravity score increases by 1. All arcane spells cast are `[evil]` spells.

### Taint Suppression
- **1st level**: Depravity manifests normally; any physical corruption symptom can be replaced with the internal corruption symptom. In a tainted area, external physical symptoms immediately return and persist for `1d4` days after leaving. Otherwise, external appearance reveals no corruption.

### Secret
- **2nd, 4th, 6th, 8th, 10th level**: Choose one secret (each usable once) requiring `tainted scholar class level + depravity score >= Min.`:
  - **Blooded Metamagic (Min. 1)**: Apply a known metamagic feat without using a higher-level spell slot by taking Con damage equal to the metamagic slot adjustment (cannot exceed highest castable spell level; unusable without a Con score).
  - **Stanch (Ex) (Min. 2)**: Automatically stabilize when hp drop below 0 (still die at `-10` hp or below).
  - **Death Knell (Sp) (Min. 3)**: Use [*death knell*](../spells/spells-deathb-dee.md#death-knell) 1/day.
  - **Clarity of True Madness (Su) (Min. 4)**: 1/day (declared before rolling), add depravity score as a bonus on one Wis-based skill check or Will save.
  - **Wholesome Corruption (Su) (Min. 5)**: 1/day (declared before rolling), add corruption score as a bonus on one Concentration check or Fortitude save.
  - **Bloodseeking Spell (Su) (Min. 6)**: Free action while casting an hp-damaging spell to take 3 points of damage (not reduced by DR) and deal `+1d6` damage to each damaged target (constructs, elementals, oozes, plants, undead, and bloodless creatures immune).
  - **Thicker Than Water (Su) (Min. 7)**: Gain DR `1/piercing and slashing`.
  - **Tainted Knowledge (Min. 8)**: Gain a bonus [tainted feat](../../mechanics/feats.md#5-tainted-feats) (*HoH*, p. 119).
  - **Forbidden Arcana (Min. 9)**: Gain 1 additional 1st-level spell/day.
  - **Greater Forbidden Arcana (Min. 10)**: Gain 1 additional 2nd-level spell/day.

### Lore
- **3rd level**: Functions as [bardic knowledge](../classes/bard.md#bardic-knowledge) using `tainted scholar level + Int modifier` (may use depravity score instead of Int modifier for supernatural, horrific, tainted, or forbidden subjects at DM discretion).

### Outré Lore (Sp)
- **5th level**: [*Contact other plane*](../spells/spells-constru-controlp.md#contact-other-plane) 1/day. If Int and Cha temporarily decrease, Will save (DC `Int check DC + 10`) or depravity score increases by 1.

### Aberrant Lore
- **7th level**:
  - Full-round action concentrating on a creature, object, or site within 60 ft. determines if it carries/transmits taint (and for creatures, whether higher taint score is mild, moderate, or severe).
  - Spending 1 hour examining an object or location reveals magic properties as [*identify*](../spells/spells-icew-impla.md#identify); for nonmagical tainted locations, grants a vision of the tainting event.

### Heretical Lore
- **9th level**: 1/day, call upon evil planar entities to grant [*limited wish*](../spells/spells-lightofl-locateci.md#limited-wish) with no XP cost; increases corruption and depravity by `1d3` points each and imposes a [*geas/quest*](../spells/spells-fus-ghorustothsma.md#geasquest) requiring an evil act in repayment.
