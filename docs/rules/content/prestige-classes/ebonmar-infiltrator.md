# Ebonmar Infiltrator

- **Source**: *Cityscape*, pp. 79–83
- **Hit Die**: d6
- **Skill Points**: 6 + Int modifier per level
- **Class Skills**: Balance (Dex), Bluff (Cha), Climb (Str), Craft (Int), Decipher Script (Int), Diplomacy (Cha), Disable Device (Int), Disguise (Cha), Escape Artist (Dex), Forgery (Int), Gather Information (Cha), Hide (Dex), Jump (Str), Knowledge (nobility and royalty) (Int), Listen (Wis), Move Silently (Dex), Open Lock (Dex), Search (Int), Sense Motive (Wis), Sleight of Hand (Dex), Spot (Wis), Tumble (Dex), Use Rope (Dex)
- **Weapon and Armor Proficiency**: None gained. Can cast Ebonmar infiltrator spells in light armor without arcane spell failure if proficient with light armor; medium/heavy armor or shields incur normal arcane spell failure for spells with somatic components. Multiclass infiltrators still incur normal arcane spell failure for arcane spells from other classes.

## Requirements (p. 79)
- **Skills**: Decipher Script 4 ranks, Hide 8 ranks, Move Silently 8 ranks, Search 4 ranks, Sense Motive 4 ranks
- **Feats**: Any two of Alertness, Deceitful, Investigator, Negotiator, Stealthy
- **Special**: Member of House Ebonmar

## Class Progression (Table 3–1, p. 79)

| Level | BAB | Fort | Ref | Will | Special | 1st | 2nd | 3rd | 4th |
| :---: | :---: | :---: | :---: | :---: | :--- | :---: | :---: | :---: | :---: |
| 1st | +0 | +0 | +2 | +0 | Piercing insight +1, speed reader, spells | 0 | — | — | — |
| 2nd | +1 | +0 | +3 | +0 | Sneak attack +1d6 | 1 | — | — | — |
| 3rd | +2 | +1 | +3 | +1 | Combat anticipation +1 | 2 | 0 | — | — |
| 4th | +3 | +1 | +4 | +1 | Uncanny dodge, piercing insight +2 | 3 | 1 | — | — |
| 5th | +3 | +1 | +4 | +1 | Sneak attack +2d6 | 3 | 2 | 0 | — |
| 6th | +4 | +2 | +5 | +2 | Combat anticipation +2 | 3 | 3 | 1 | — |
| 7th | +5 | +2 | +5 | +2 | Piercing insight +3 | 3 | 3 | 2 | 0 |
| 8th | +6 | +2 | +6 | +2 | Hide in plain sight, sneak attack +3d6 | 3 | 3 | 3 | 1 |
| 9th | +6 | +3 | +6 | +3 | Hyper-awareness | 3 | 3 | 3 | 2 |
| 10th | +7 | +3 | +7 | +3 | Piercing insight +4, shadow in the night | 3 | 3 | 3 | 3 |

## Class Features
### Spellcasting
- Prepares and casts arcane spells as a wizard.
- Casting ability: Intelligence (minimum Int `10 + spell level` to cast; bonus spells and save DCs `10 + spell level + Int modifier`).
- When a level lists `0` spells per day for a spell level (e.g., 1st-level spells at 1st level), you gain only bonus spells from a high Intelligence score for that spell level.
- **Rules Dysfunction** (`text-vs-table-spellcasting`): The first sentence of `Spells` (p. 80) states `"Starting at 2nd level, you gain the ability to cast a small number of arcane spells"`, whereas Table 3–1 (p. 79) grants `spells` at 1st level with `0` base 1st-level spells per day (and the third sentence of `Spells` explicitly cites `"1st-level spells for 1st level"`).
- **Table Ruling Options**:
  - `Ebonmar Infiltrator (Text: 2nd-level spellcasting)`: Spellcasting begins at 2nd level per the opening sentence of `Spells`.
  - `Ebonmar Infiltrator (Table: 1st-level spellcasting)`: Spellcasting begins at 1st level (`0` base 1st-level spells per day plus Int bonus spells) per Table 3–1 and the `Spells` example.
- Spell list: [cityscape ebonmar infiltrator spell list](../spell-lists/ebonmar-infiltrator.md).

### Piercing Insight (Ex)
- **1st level**: `+1` bonus on Search, Sense Motive, and Spot checks; increases by `+1` every 3 levels past 1st (`+2` at 4th, `+3` at 7th, `+4` at 10th).

### Speed Reader (Ex)
- Read a single page of text as a full-round action (applies even to text read with *comprehend languages* or via Decipher Script).

### Sneak Attack (Ex)
- **2nd level**: `+1d6` sneak attack damage (as [rogue](../classes/savant.md#sneak-attack)); increases to `+2d6` at 5th level and `+3d6` at 8th level. Stacks with sneak attack from other sources.

### Combat Anticipation (Ex)
- **3rd level**: `+1` dodge bonus to AC, `+1` bonus on Reflex saves, and `+1` bonus on initiative checks; increases to `+2` at 6th level.
- AC and Reflex bonuses apply only against humanoids, monstrous humanoids, and giants.
- Functions only when wearing light or no armor.

### Uncanny Dodge (Ex)
- **4th level**: Cannot be caught flat-footed and reacts to danger before senses would normally allow (as [barbarian](../classes/warblade.md#uncanny-dodge-ex)). If you already have uncanny dodge from another source, gain improved uncanny dodge instead.

### Hide in Plain Sight (Ex)
- **8th level**: Use the Hide skill in natural terrain even while being observed (as [ranger](../classes/ranger.md#camouflage-ex--hide-in-plain-sight-ex)).

### Hyper-Awareness (Su)
- **9th level**: Gain darkvision 30 ft. and blindsense 5 ft.

### Shadow in the Night (Sp)
- **10th level**: Once per day become ethereal for up to `1 + Int modifier` rounds; otherwise functions as *ethereal jaunt*.
