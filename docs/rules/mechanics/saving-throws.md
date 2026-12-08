# Saving Throws

- **Source**: *Rules Compendium*, pp. 112–113

A saving throw (save) is a `1d20` roll plus modifiers made to avoid or reduce an unusual or magical attack:

`Saving throw bonus = base save bonus + ability modifier + racial bonus + resistance bonus + other modifiers`

## Saving Throw Types

- **Fortitude**: Applies **Constitution modifier**. Resists effects targeting physical toughness, stamina, metabolism, or physiology.
- **Reflex**: Applies **Dexterity modifier**. Resists effects avoided through physical (or mental) agility, quickness, and reaction time. A creature can make a Reflex save whenever one is called for, though its Dexterity or ability to apply its Dexterity modifier may be altered by the situation.
- **Will**: Applies **Wisdom modifier**. Resists effects targeting willpower, mental stability, determination, and resistance to temptation.

## Success and Failure

- **Success Threshold**: A saving throw succeeds if the roll result equals or exceeds the attack's DC.
- **Sensing Save Results**:
  - A creature that successfully saves against an effect with no obvious physical repercussions feels a hostile force or a tingle, but cannot deduce the exact nature of the attack.
  - If a creature's saving throw succeeds against a targeted effect, the effect's creator senses that the effect has failed.
  - A caster cannot sense when creatures succeed on saves against effect spells, area spells, or similar abilities.
- **Automatic Failure and Success**:
  - A natural `1` on the d20 is always a failure, and the attack may harm exposed items (see [Items Surviving](#items-surviving)).
  - A natural `20` on the d20 is always a success.
- **Voluntarily Failing**: A creature can voluntarily forgo a saving throw and willingly accept a consequence.

### Items Surviving

- Unless the effect's descriptive text specifies otherwise, all items carried or worn by a creature survive a magical attack.
- **Natural `1` Item Harm**: If a creature rolls a natural `1` on its saving throw against a magical attack that can harm objects, one exposed item is harmed:
  1. Determine which four objects carried or worn by the creature are most likely to be affected using the priority order below, then roll randomly among those four.
  2. The randomly determined item makes a saving throw against the attack form and, if it fails, takes whatever damage the attack deals.
- **Unattended Nonmagical Items**: An item that is neither carried nor worn, and is not magical, receives no saving throw and simply takes the appropriate damage.

#### Items Affected by Magical Attacks

Ordered from most likely (1st) to least likely (10th) to be affected:

| Order | Item |
| :--- | :--- |
| 1st | Shield |
| 2nd | Armor |
| 3rd | Magic helmet, hat, or headband |
| 4th | Item in hand (including weapon, wand, or the like) |
| 5th | Magic cloak |
| 6th | Stowed or sheathed weapon |
| 7th | Magic bracers |
| 8th | Magic clothing |
| 9th | Magic jewelry (including rings) |
| 10th | Anything else |

## Saving Throw DCs

### Against Magic Items

- Use the saving throw DC given in the magic item's description. If none is given:
  `Magic item saving throw DC = 10 + (1-1/2 × the level of the spell or effect)`
- **Staffs and Runestaffs**: Treat the saving throw DC as if the wielder had cast the spell, including caster level and all modifiers to the save DC (*Magic Item Compendium*, p. 223).

### Against Special Attacks

- **Extraordinary, Supernatural, and General Special Abilities**:
  `Special ability saving throw DC = 10 + 1/2 the creature's HD + the modifier for the ability score on which the ability is based + other modifiers (often racial)`
- **Spell-Like Abilities**:
  `Spell-like ability saving throw DC = 10 + the level of the spell the ability resembles or duplicates + the creature's Cha modifier + other modifiers (often racial)`
  - Spell level is usually equal to the sorcerer/wizard version of the spell; if no sorcerer/wizard version exists, use the version that makes the most sense for the creature.

### Against Spells

- `Spell saving throw DC = 10 + the level of the spell + the bonus for the spellcaster's relevant ability score`
- Always use the spell level applicable to the spellcaster's class (spell level can vary by class). The relevant ability score varies by spellcasting class.

## Terms for Saves

- **Negates**: The effect has no consequences for a subject that makes a successful saving throw.
- **Partial**: The effect has consequences; a successful saving throw diminishes those consequences as detailed in the spell or ability description.
- **Half**: The effect deals damage, and a successful saving throw halves that damage.
- **None**: No saving throw is allowed.
- **Disbelief**: A successful save lets the subject ignore the effect.
- **(object)**: The effect can be used on objects (and some such effects can be cast on creatures and/or objects).
  - Objects receive saving throws only if they are magical or attended by a creature resisting the effect.
  - An attended object uses the attending creature's saving throw bonus unless its own bonus is greater.
  - A magic item's saving throw bonuses are each equal to `2 + 1/2 the item's caster level`.
- **(harmless)**: The effect is usually beneficial, but a targeted creature can attempt a saving throw if it desires.

## Special Save Abilities

### Evasion and Improved Evasion

- **Evasion**: When subjected to an attack that allows a Reflex save for half damage, a creature with evasion takes no damage on a successful save.
- **Improved Evasion**: Functions like evasion, except that even on a failed saving throw, the creature takes only half damage.
- **Conditions**:
  - Requires room to move; a bound creature or one squeezing through an area cannot use evasion.
  - Reflexive ability: the creature need not know the attack is coming to use it.
  - Armor restrictions apply only if the ability's description explicitly states it cannot be used while wearing medium or heavy armor.

### Mettle

- **Benefit**: When subjected to a magical effect that normally has reduced efficacy on a successful Will or Fortitude saving throw (such as `Will partial` or `Fortitude half`), a creature with mettle negates the effect on a successful saving throw.
- **Conditions**: An unconscious or sleeping creature does not gain the benefit of mettle.
