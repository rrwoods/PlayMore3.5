# Eldritch Disciple

- **Source**: *Complete Mage*, pp. 53–56
- **Hit Die**: d8
- **Skill Points**: 2 + Int modifier per level
- **Class Skills**: Bluff (Cha), Concentration (Con), Craft (Int), Diplomacy (Cha), Heal (Wis), Intimidate (Cha), Knowledge (arcana) (Int), Knowledge (nature) (Int), Knowledge (religion) (Int), Knowledge (the planes) (Int), Profession (Wis), Sense Motive (Wis), Spellcraft (Int)
- **Weapon and Armor Proficiency**: None gained

## Requirements (p. 53)
- **Skills**: Knowledge (religion) 8 ranks, Knowledge (the planes) 4 ranks
- **Spells / Spellcasting**: Able to cast 2nd-level divine spells
- **Invocations**: Able to use least invocations
- **Special**: Ability to turn or rebuke undead; must worship a chaotic or evil deity

## Class Progression (Table 3–2, p. 54)

| Level | BAB | Fort | Ref | Will | Special | Spellcasting / Invocations |
| :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| 1st | +0 | +2 | +0 | +2 | Gift of the divine patron, turn/rebuke undead | +1 level of existing invocation-using class |
| 2nd | +1 | +3 | +0 | +3 | — | +1 level of existing divine spellcasting class and +1 level of existing invocation-using class |
| 3rd | +2 | +3 | +1 | +3 | — | +1 level of existing divine spellcasting class and +1 level of existing invocation-using class |
| 4th | +3 | +4 | +1 | +4 | Gift of the divine patron | +1 level of existing divine spellcasting class and +1 level of existing invocation-using class |
| 5th | +3 | +4 | +1 | +4 | Eldritch spellweave | +1 level of existing divine spellcasting class and +1 level of existing invocation-using class |
| 6th | +4 | +5 | +2 | +5 | — | +1 level of existing divine spellcasting class and +1 level of existing invocation-using class |
| 7th | +5 | +5 | +2 | +5 | Gift of the divine patron | +1 level of existing divine spellcasting class and +1 level of existing invocation-using class |
| 8th | +6 | +6 | +2 | +6 | — | +1 level of existing divine spellcasting class and +1 level of existing invocation-using class |
| 9th | +6 | +6 | +3 | +6 | — | +1 level of existing divine spellcasting class and +1 level of existing invocation-using class |
| 10th | +7 | +7 | +3 | +7 | Gift of the divine patron, timeless body | +1 level of existing divine spellcasting class and +1 level of existing invocation-using class |

## Class Features
### Invocations (p. 53)
- At each level, advance invocations known, caster level, and *eldritch blast* of one existing invocation-using class.

### Spellcasting (p. 53)
- At each level beyond 1st, advance spells per day, caster level, and spells known (if applicable) of one existing divine spellcasting class.

### Gift of the Divine Patron (Su) (pp. 53–54)
- Choose one gift at 1st, 4th, 7th, and 10th level. Spend 1 turn/rebuke undead attempt as a swift action to activate:
  - **Corrupting Blast**: Replace eldritch essence; imposes penalty on target's next Will save equal to `max(1, floor(class level / 2))` (fades if no Will save attempted before end of your next turn).
  - **Damage Reduction**: Temporary `DR floor(class level / 2)/cold iron` (min `1`, stacks with warlock DR) for `max(1, 3 + Cha modifier)` rounds.
  - **Fearful Glare**: Living creature within `30 ft.` (HD `<= character level`) shaken for `1` round (Will negates, `DC 10 + class level + Cha modifier`).
  - **Fiendish Resistance**: Requires evil deity. Acid and fire resistance `10 + class level` (stacks with warlock energy resistance) for `max(1, 3 + Cha modifier)` rounds.
  - **Healing Blast**: Requires non-evil deity. Replace eldritch essence; heals living creatures for normal *eldritch blast* damage (damages undead normally; no effect on constructs or objects).
  - **Protective Aura**: Requires good deity. *Magic circle against evil* centered on you for `max(1, 3 + Cha modifier)` rounds.
  - **Strength of Will**: Gain `+max(1, floor(class level / 2))` bonus on next save vs. mind-affecting spell or ability for `max(1, 3 + Cha modifier)` rounds (ends once save attempted).
  - **Wild Frenzy**: Requires chaotic deity. Gain `+2` attack and damage with melee weapons and *eldritch blasts*, plus `2 × class level` temporary hp for `max(1, 3 + Cha modifier)` rounds.

### Turn/Rebuke Undead (p. 54)
- Eldritch disciple levels stack with other class levels for turning/rebuking undead.

### Eldritch Spellweave (Su) (p. 54)
- At 5th level, `max(1, 3 + Cha modifier)` times per day: apply a known eldritch essence invocation (excluding *greatreach blast* or *spellblast*) to a divine spell targeting a creature or requiring a melee/ranged touch attack (spell level must be `>= essence equivalent level`; essence modifying damage only applies to damaging spells; uses essence's normal save DC).
- Casting time increases to `1` full-round action (or `+1` full-round action if already `1` full round or longer). For multi-target/multi-attack spells, only one chosen target is affected by the essence.

### Timeless Body (Ex) (p. 54)
- At 10th level, you no longer age (*Player's Handbook*, p. 37).
