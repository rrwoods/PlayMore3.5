# Monster Classes

General rules for monster classes (*Savage Species*, pp. 25–28; *Libris Mortis*, pp. 33–35). Individual monster class progressions live in [`docs/rules/content/monster-classes/`](../content/monster-classes/).

## Core Rules (*Savage Species*, pp. 25–27)
- **Starting ECL & Max Levels**: A monster class has a maximum number of levels equal to the creature's starting ECL (`Racial HD + LA`). When taking levels in a monster class, ignore level adjustment; it is replaced by monster class levels. At maximum class level, the character has all powers and abilities of the base creature.
- **Entry & Multiclassing**: Only a creature of that monster kind may take levels in its monster class. A monster character cannot multiclass into another class until it completes the full progression of its monster class. A monster class counts as a character class (favored class for that monster) for multiclass XP penalties.
- **Type & Subtypes**: Gained at 1st level. Alignment subtypes are retained regardless of actual alignment; spells/effects use actual alignment or subtype, whichever produces the worse result.
- **Size & Speed**: Monster characters start at Medium size at largest and grow to Large or larger at specified class levels. Do not adjust natural armor or ability scores separately on size change—all adjustments are built into the class table. Higher land speeds on the table replace prior land speed.
- **Skill Points & Class Skills**: `1st-level` skill points are multiplied by `4`. Base creature's *Monster Manual* skills are class skills.
- **Natural Attacks**: Proficient with all natural weapons; using them does not provoke attacks of opportunity. No iterative attacks with natural weapons on a full attack unless specified. Any natural weapon can be used as a secondary attack at `–5` (`–2` with Multiattack), but a secondary natural attack cannot be used as a primary attack.
- **Monsters Below 1 HD**: If a monster finishes its full class progression with `< 1` HD, do not roll the Hit Die for its first non-monster class level—take the maximum possible result.
- **Level-Dependent Benefits**: Gain feats and ability score increases per total character level / ECL (Table 2–5) as noted on each class table.
- **Reading Class Tables**: Ability score increases are cumulative (`+2 Str` at multiple levels adds each time). Natural armor bonuses on the table are **totals** (do not add them together).

## Undead Monster Class Rules (*Libris Mortis*, pp. 33–35)
- **1st-Level Creation**: Choose a base race; undead type (and associated subtypes) replaces the base race's type at 1st level. Roll ability scores normally (including Con), then treat Con as `—`.
- **Entering Mid-Career**: When a living character is transformed into one of these undead, he loses 1 class level (and all features thereof) and gains 1st level in the undead monster class. If he has no class levels, he simply gains 1st level in the undead monster class.
- **Multiclassing Lock**: Once a character takes a level in an undead monster class, he must complete its full progression before taking levels in any other class (including another monster class). A character may interrupt a normal monster class to take an undead monster class, then must finish the undead class and return to finish the normal monster class. A character cannot have levels in more than one undead monster class.
- **Class Retention**: Retains all normal class abilities, except a cleric who becomes undead loses turn undead and gains rebuke undead.
- **No LA**: Level adjustment is built into the class progression.

---

## Example Monster Class: Minotaur (*Savage Species*, pp. 27–28)

- **Source**: *Savage Species*, pp. 27–28
- **Hit Die**: d8 (at levels granting Hit Dice)
- **Skill Points**: `(2 + Int mod) × 4` at 1st level; `2 + Int mod` at levels granting HD
- **Class Skills**: Craft (Int), Intimidate (Cha), Jump (Str), Listen (Wis), Search (Int), Spot (Wis). (`–4` size penalty on Hide at Large size.)
- **Favored Class**: Minotaur

### Racial Traits
- **Starting Ability Score Adjustments**: `+2 Str, +2 Dex, –4 Int, –2 Cha`.
- **Speed**: 30 ft.
- **Darkvision**: 60 ft.
- **Automatic Languages**: Giant (bonus languages: Common, etc.).

### Class Progression (Table 3–1, p. 28)

| Level | Hit Dice | BAB | Fort | Ref | Will | Skill Points | CR | Special |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| 1st | 1d8 | +1 | +0 | +2 | +2 | (2 + Int mod) × 4 | 1 | Gore 1d4, feat, +2 natural armor |
| 2nd | 2d8 | +2 | +1 | +3 | +3 | 2 + Int mod | 1 | +2 Str, keen senses (+1), natural cunning (cannot become lost) |
| 3rd | 2d8 | +2 | +1 | +3 | +3 | — | 2 | +2 Con, +3 natural armor, gore 1d6 |
| 4th | 3d8 | +3 | +1 | +3 | +3 | 2 + Int mod | 2 | +2 Str, scent 10 ft., keen senses (+2), natural cunning (track enemies), feat |
| 5th | 3d8 | +3 | +1 | +3 | +3 | — | 3 | +4 natural armor, +2 Con |
| 6th | 4d8 | +4 | +1 | +4 | +4 | 2 + Int mod | 3 | +2 Str, –2 Dex, scent 20 ft., Large size, reach 10 ft., keen senses (+3) |
| 7th | 5d8 | +5 | +1 | +4 | +4 | 2 + Int mod | 4 | +5 natural armor, natural cunning (never flat-footed, immune to *maze*), gore 1d8 |
| 8th | 6d8 | +6/+1 | +2 | +5 | +5 | 2 + Int mod | 4 | Scent 30 ft., keen senses (+4), feat |

### Class Features
- **Weapon and Armor Proficiency**: Proficient with all simple and martial weapons, light and medium armor, and shields.
- **Feats**: Gains 1 feat at 1st, 4th, and 8th level; thereafter per ECL (Table 2–5).
- **Keen Senses (Ex)**: Racial bonus on Listen, Search, and Spot checks: `+1` at 1st, `+2` at 4th, `+3` at 6th, `+4` at 8th level.
- **Natural Cunning (Ex)**: 2nd level: never becomes lost. 4th level: track creatures by smell via scent. 7th level: immune to *maze* spells and never flat-footed.
- **Scent (Ex)**: Detects opponents within listed range (`2×` upwind, `1/2` downwind); move-equivalent action to determine direction; pinpoints within `5 ft.`
- **Large Size**: At 6th level, becomes Large (`10 ft.` reach, standard Large penalties).
- **Gore**: Natural weapon (`1d4 + Str` at 1st, `1d6 + Str` at 3rd, `1d8 + Str` at 7th). On a charge, deals `2d6` (from 1d4), `2d8` (from 1d6), or `4d6` (from 1d8) plus `1.5 × Str` modifier. Can follow up a full attack with manufactured melee weapons using gore as a secondary natural attack at `–5` (no iterative gore attacks).
