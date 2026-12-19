# Skypledged

- **Source**: *Races of the Wild*, pp. 126–128, 131
- **Hit Die**: d6
- **Skill Points**: 4 + Int modifier per level
- **Class Skills**: Concentration (Con), Craft (Int), Handle Animal (Cha), Heal (Wis), Intimidate (Cha), Knowledge (nature) (Int), Knowledge (the planes) (Int), Listen (Wis), Profession (Wis), Spellcraft (Int), Spot (Wis), Survival (Wis)
- **Weapon and Armor Proficiency**: No new weapon or armor proficiencies.

## Requirements (p. 126)
- **Race**: Raptoran
- **Spells / Spellcasting**: Ability to cast *summon monster IV* or *summon nature's ally IV*
- **Special**: Flight extraordinary ability

## Class Progression (Table 5–5, p. 127)

| Level | BAB | Fort | Ref | Will | Special | Spellcasting |
| :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| 1st | +0 | +0 | +2 | +2 | Skypledge, divine spellpool I | +1 level of existing divine spellcasting class |
| 2nd | +1 | +0 | +3 | +3 | Beckon breeze | +1 level of existing divine spellcasting class |
| 3rd | +2 | +1 | +3 | +3 | Instant supplication | +1 level of existing divine spellcasting class |
| 4th | +3 | +1 | +4 | +4 | Divine spellpool II | +1 level of existing divine spellcasting class |
| 5th | +3 | +1 | +4 | +4 | Beckon winds | +1 level of existing divine spellcasting class |
| 6th | +4 | +2 | +5 | +5 | Servant supplication | +1 level of existing divine spellcasting class |
| 7th | +5 | +2 | +5 | +5 | Divine spellpool III | +1 level of existing divine spellcasting class |
| 8th | +6 | +2 | +6 | +6 | Beckon gale | +1 level of existing divine spellcasting class |
| 9th | +6 | +3 | +6 | +6 | Assumptive supplication | +1 level of existing divine spellcasting class |
| 10th | +7 | +3 | +7 | +7 | Cyclonic doom | +1 level of existing divine spellcasting class |

## Class Features
### Spellcasting
- At each level, gains new spells per day, caster level, and spells known (if applicable) as if having gained a level in an existing divine spellcasting class.

### Skypledge
- Voluntarily forgo casting any spell with the `[Fire]`, `[Water]`, or `[Earth]` descriptor. Casting a prohibited spell succeeds normally, but makes the character a **pledgebreaker**. Spell completion and spell trigger items reproducing fire, water, or earth effects are not prohibited.

### Divine Spellpool (Su)
- **Calling**: As a full-round action (provokes AoOs), call a spell from the spellpool into an open, unused prepared spell slot of the appropriate level; it arrives at the start of your next turn and fades after `caster level` minutes if uncast.
- **Daily Limit**: Up to `floor(caster level / 2)` (minimum 1) total spell levels per day.
- **Availability**: *Divine spellpool I* (1st–3rd level spells); *II* at 4th (4th–6th level); *III* at 7th (7th–9th level). Includes any *PHB* cleric or druid spell (no 0-level spells, no `[Fire]`/`[Earth]`/`[Water]` spells, no domain-only cleric spells).
- **Debt**: Calling a spell incurs debt equal to its spell level. Repay as a full-round action by sacrificing prepared spell(s) whose levels sum to the debt within `skypledged class level` days, or become a pledgebreaker. Cannot build a positive balance beforehand.

### Beckon Breeze / Winds / Gale (Sp)
- **Beckon Breeze (2nd)**: 1/day, shift wind direction as desired and wind force by 1 category within a 100-ft. radius centered on you (takes 1d4 rounds to shift; lasts `1 minute/level`). Does not function indoors or underground.
- **Beckon Winds (5th)**: Replaces *beckon breeze*; shift wind force by up to 2 categories.
- **Beckon Gale (8th)**: Replaces *beckon winds*; shift wind force by up to 4 categories.

### Instant Supplication (Sp)
- **3rd level**: As an immediate action, cast *feather fall* on a falling creature within sight (including yourself).

### Servant Supplication (Su)
- **6th level**: 1/day as a full-round action, call a [15 HD Large air elemental](../monsters/monsters-adultt-airde.md#advanced-large-air-elemental-cr-7) to serve for 1 hour (lost if pledgebreaker).

### Assumptive Supplication (Su)
- **9th level**: 1/day for 1 minute, assume the form of a Huge air elemental (as 20th-level druid [*wild shape*](../classes/druid.md#wild-shape-su)).

### Cyclonic Doom (Su)
- **10th level**: Usable 10 rounds/day (split as desired; activate/deactivate as free action, not both in same turn, though text also mentions standard action to ask for help).
- Magical cyclone fills all adjacent squares: creatures adjacent at start of their turn or moving adjacent take `15d6` bludgeoning damage; on the ground, Fort save (`DC 20 + Str modifier`) or knocked prone; while flying, Ref save (`DC 20 + Str modifier`) or pushed `2d6 × 10` ft. directly away (as bull rush).

## Pledgebreakers (p. 128)
- Casting a prohibited elemental spell or failing to repay spellpool debt makes the character a pledgebreaker: retains spellcasting, but loses all other skypledged class features until repaying any debt and receiving *atonement* (500 XP cost unless under compulsion; egregious breaches may require a *geas/quest*).
