# Blood Magus

- **Source**: *Complete Arcane*, pp. 26–29
- **Hit Die**: d6
- **Skill Points**: 2 + Int modifier per level
- **Class Skills**: Bluff (Cha), Concentration (Con), Craft (Int), Heal (Wis), Spellcraft (Int)
- **Weapon and Armor Proficiency**: None gained

## Requirements (p. 26)
- **Alignment**: Any except lawful good
- **Skills**: Concentration 4 ranks
- **Feats**: Great Fortitude, Toughness
- **Spells / Spellcasting**: Arcane caster level 5th (spells or spell-like abilities)
- **Special**: Must have been killed, then returned to life

## Class Progression (Table 2-5, p. 27)

| Level | BAB | Fort | Ref | Will | Special | Spells per Day / Spells Known |
| :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| 1st | +0 | +2 | +0 | +0 | Blood component, durable casting, stanch | +1 level of existing arcane spellcasting class |
| 2nd | +1 | +3 | +0 | +0 | Scarification | +1 level of existing arcane spellcasting class |
| 3rd | +1 | +3 | +1 | +1 | *Death knell* | +1 level of existing arcane spellcasting class |
| 4th | +2 | +4 | +1 | +1 | Blood draught | +1 level of existing arcane spellcasting class |
| 5th | +2 | +4 | +1 | +1 | Homunculus | — |
| 6th | +3 | +5 | +2 | +2 | Bloodseeking spell | +1 level of existing arcane spellcasting class |
| 7th | +3 | +5 | +2 | +2 | Thicker than water | +1 level of existing arcane spellcasting class |
| 8th | +4 | +6 | +2 | +2 | Awaken blood | +1 level of existing arcane spellcasting class |
| 9th | +4 | +6 | +3 | +3 | Infusion | +1 level of existing arcane spellcasting class |
| 10th | +5 | +7 | +3 | +3 | Bloodwalk | — |

## Class Features
### Spells per Day / Spells Known
- At each level except 5th and 10th, gain new spells per day (and spells known, if applicable) as if gaining a level in a prior arcane spellcasting class (no other class benefits).

### Blood Component (Su)
- As a free action during casting, substitute a drop of blood for a spell's material components (costly components > 1 gp must still be provided; usable even on spells without material components).
- Deals 1 point of damage to the blood magus (damage reduction does not apply) and raises the spell's caster level by `+1`.

### Durable Casting (Ex)
- When making a Concentration check to cast, concentrate on, or direct a spell while distracted by damage (or continuous damage), subtract your blood magus class level from the damage dealt by each source for determining the Concentration DC. You still take full damage.
- Damage from Blood Component and Bloodseeking Spell never forces a Concentration check.

### Stanch (Ex)
- Automatically stabilize when hit points drop below 0 (still die at `-10` hp or lower).

### Scarification (Ex)
- At 2nd level, gain [Scribe Scroll](../feats/feats-sap-scribes.md#scribe-scroll) using your own skin (no damage to inscribe; heals when cast). Same rules, XP costs, and expenses apply; only you can decipher your scars. Maximum 6 inscribed scars at one time.

### Death Knell (Sp)
- At 3rd level, use *death knell* 1/day as the spell.

### Blood Draught (Ex)
- At 4th level, store spells of up to 3rd level in your blood, functioning as [Brew Potion](../feats/feats-brach-bur.md#brew-potion) with the same rules, XP costs, and expenses, except:
  - Maximum stored draughts: `blood magus level + Con score`. All are ruined if slain (even if returned to life), though not lost to blood loss or blood-draining attacks.
  - Self-consumption: standard action provoking attacks of opportunity (like drinking a potion).
  - Shared consumption: another creature drinks 1 ounce of blood as a full-round action (requires an open wound; the drinker can inflict 1 damage to create one as part of the action). Blood cannot be stored in a container (loses potency within 1 round).

### Homunculus (Su)
- At 5th level, create one [homunculus](../monsters/monsters-hom-hor.md#homunculus-cr-1) in 1 hour without meeting prerequisites by permanently sacrificing 1 hp.
- Touching the homunculus (standard action provoking attacks of opportunity) transfers up to `1 hp/level` of your wounds to it.
- Homunculus gains `+1` HD per blood magus level gained (maximum 6 HD at 9th level; see [Improving Monsters](../../mechanics/improving-monsters.md#improving-monsters)). Its destruction deals `2d10` damage to you; your death kills it. Maximum one homunculus at a time.

### Bloodseeking Spell (Su)
- At 6th level, as a free action during casting, take 3 damage (damage reduction does not apply) to imbue a hp-damaging spell with `+1d6` extra damage to each damaged target.
- Creatures without blood (constructs, elementals, oozes, plants, undead, etc.) are immune.

### Thicker Than Water (Su)
- At 7th level, gain damage reduction `1/bludgeoning`.

### Awaken Blood (Su)
- At 8th level, 1/day on a successful melee touch attack, deal `10d10` instantaneous damage (a missed touch attack does not expend the daily use).
- Creatures without blood (constructs, elementals, oozes, plants, undead, etc.) are immune.

### Infusion (Ex)
- At 9th level, gain a permanent `+2` increase to Constitution from a one-time blood infusion.

### Bloodwalk (Su)
- At 10th level, 1/day as a standard action (no attacks of opportunity), enter any living creature with blood of at least your size (melee touch attack if unwilling; missed touch does not expend daily use) and teleport to any other living creature on the same plane in 1 round (cannot use yourself as entry creature).
- Designate direction and distance, or a named individual if carrying a preserved vial of its blood. Exit in an adjacent square.
- Optional bloody exit: deal `10d6` damage to the destination creature unless it succeeds on a Fortitude save (DC `10 + blood magus class level + Con modifier`); you must succeed on a DC 15 Fortitude save or be stunned for 1 round.
