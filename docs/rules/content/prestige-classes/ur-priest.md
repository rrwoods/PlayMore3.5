# Ur-Priest

- **Source**: *Complete Divine*, pp. 70–71
- **Hit Die**: d8
- **Skill Points**: 2 + Int modifier per level
- **Class Skills**: Bluff (Cha), Concentration (Con), Craft (Int), Knowledge (arcana) (Int), Knowledge (the planes) (Int), Knowledge (religion) (Int), Profession (Wis), Spellcraft (Int)
- **Weapon and Armor Proficiency**: Simple weapons; no armor or shield proficiencies gained

## Requirements (p. 70)
- **Alignment**: Any evil
- **Base Save Bonus**: Fort +3, Will +3
- **Skills**: Bluff 6 ranks, Knowledge (arcana) 5 ranks, Knowledge (the planes) 5 ranks, Knowledge (religion) 8 ranks, Spellcraft 8 ranks
- **Feats**: Iron Will, Spell Focus (evil)
- **Special**: Must have no ability to cast divine spells (if previously possessed, e.g., ex-cleric, it is forever forsaken); must be trained by another ur-priest

## Class Progression (Table 2–23, p. 70)

| Level | BAB | Fort | Ref | Will | Special | 0 | 1st | 2nd | 3rd | 4th | 5th | 6th | 7th | 8th | 9th |
| :---: | :---: | :---: | :---: | :---: | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| 1st | +0 | +0 | +0 | +2 | — | 4 | 2 | — | — | — | — | — | — | — | — |
| 2nd | +1 | +0 | +0 | +3 | Rebuke undead | 5 | 3 | 0 | — | — | — | — | — | — | — |
| 3rd | +2 | +1 | +1 | +3 | — | 5 | 3 | 1 | 0 | — | — | — | — | — | — |
| 4th | +3 | +1 | +1 | +4 | Divine spell resistance 15 | 6 | 3 | 2 | 1 | 0 | — | — | — | — | — |
| 5th | +3 | +1 | +1 | +4 | — | 6 | 3 | 3 | 2 | 1 | 0 | — | — | — | — |
| 6th | +4 | +2 | +2 | +5 | Siphon spell power | 6 | 3 | 3 | 3 | 2 | 1 | 0 | — | — | — |
| 7th | +5 | +2 | +2 | +5 | — | 6 | 4 | 3 | 3 | 3 | 2 | 1 | 0 | — | — |
| 8th | +6 | +2 | +2 | +6 | Divine spell resistance 20 | 6 | 4 | 4 | 3 | 3 | 3 | 2 | 1 | 0 | — |
| 9th | +6 | +3 | +3 | +6 | — | 6 | 5 | 4 | 4 | 4 | 4 | 3 | 2 | 1 | 0 |
| 10th | +7 | +3 | +3 | +7 | Steal spell-like ability | 6 | 5 | 5 | 4 | 4 | 4 | 4 | 3 | 2 | 1 |

## Class Features
### Spells per Day (p. 70)
- Prepared divine spellcasting (does not pray for spells, cannot spontaneously cast *cure*/*inflict*, no domain spells/powers, no alignment restrictions on spells), Wisdom-based (min `10 + spell level`; Save DC = `10 + spell level + Wis modifier`).
- At levels showing `0` spells per day for a spell level, gain only bonus spells from high Wisdom.
- **Caster Level**: `ur-priest level + (levels in other spellcasting classes / 2)` (former cleric levels of an ex-cleric do not count).
- **Spell List**: Identical to [`docs/rules/content/spell-lists/cleric.md`](../spell-lists/cleric.md).

### Rebuke Undead (p. 70)
- At 2nd level, rebuke undead as an evil cleric of `ur-priest level`.

### Divine Spell Resistance (Su) (p. 70)
- At 4th level, SR `15` (`20` at 8th level) against divine spells and spell-like abilities of outsiders only.

### Siphon Spell Power (Ex) (p. 70)
- At 6th level, 1/day, sacrifice two or more lower-level spell slots to prepare one additional higher-level spell slot (must be of a level the ur-priest can cast) equal to `floor(sum of sacrificed slot levels * 3 / 4)`.

### Steal Spell-Like Ability (Su) (p. 70)
- At 10th level, 1/day, choose one spell-like ability of a creature within 50 ft. to steal for 24 hours (creature does not lose it).
- Usable as often as the creature can or `3/day`, whichever is less (uses the creature's caster level and save DCs; if the creature's frequency is less than 1/day, e.g. 1/year, that cooldown applies). Fails automatically if the target ability is supernatural or nonexistent.
