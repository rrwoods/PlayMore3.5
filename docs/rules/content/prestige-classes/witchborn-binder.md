# Witchborn Binder

- **Source**: *Magic of Incarnum*, pp. 162–168
- **Hit Die**: d6
- **Skill Points**: 4 + Int modifier per level
- **Class Skills**: Concentration (Con), Craft (Int), Escape Artist (Dex), Knowledge (arcana) (Int), Knowledge (religion) (Int), Listen (Wis), Profession (Wis), Ride (Dex), Search (Int), Sense Motive (Wis), Spellcraft (Int), Spot (Wis), Survival (Wis), Use Rope (Dex)
- **Weapon and Armor Proficiency**: None gained

## Requirements (p. 163)
- **Skills**: Knowledge (religion) 4 ranks, Search 4 ranks, Sense Motive 2 ranks, Survival 2 ranks, Use Rope 2 ranks
- **Feats**: Alertness, Track
- **Special**: Meldshaper level 6th; may not possess any arcane spellcasting class levels

## Class Progression (Table 6–10, p. 163)

| Level | BAB | Fort | Ref | Will | Special | Meldshaping |
| :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| 1st | +0 | +0 | +0 | +2 | Detect magic, meldshield, royal purse 1/level | +1 level of existing meldshaping class |
| 2nd | +1 | +0 | +0 | +3 | Dispelling orb, essentia +1 | — |
| 3rd | +2 | +1 | +1 | +3 | — | +1 level of existing meldshaping class |
| 4th | +3 | +1 | +1 | +4 | Mage shackles | — |
| 5th | +3 | +1 | +1 | +4 | — | +1 level of existing meldshaping class |
| 6th | +4 | +2 | +2 | +5 | Word of abrogation, essentia +1 | — |
| 7th | +5 | +2 | +2 | +5 | — | +1 level of existing meldshaping class |
| 8th | +6 | +2 | +2 | +6 | Spiritflay | — |
| 9th | +6 | +3 | +3 | +6 | — | +1 level of existing meldshaping class |
| 10th | +7 | +3 | +3 | +7 | Grim integument, royal purse 1/year | +1 level of existing meldshaping class |

## Class Features
### Essentia Investment & Meldshaping
- [Essentia capacity](../../subsystems/incarnum/overview.md#essentia-capacity-table-21-p-19) for witchborn binder class features depends on character level.
- **1st, 3rd, 5th, 7th, and 9th levels**: Increase meldshaper level, soulmelds shaped, chakra binds, and essentia pool as if gaining a level in an existing meldshaping class (does not grant new chakra bind tiers or other class features).

### Detect Magic (Sp)
- Use [*detect magic*](../spells/spells-detectgo-devilseg.md#detect-magic) at will.

### Meldshield
- Gain an insight bonus equal to `invested essentia` on all saving throws against spells and spell-like abilities.

### Royal Purse
- Draw `500 gp × witchborn binder level` from the royal treasury (vaults, paychests, or IOUs in the monarch's name); usable once per witchborn binder level (1st–9th; unused draws lost on leveling up) and 1/year at 10th level.

### Dispelling Orb (Su)
- **2nd level**: As a standard action, make a ranged touch attack (range 30 ft.) functioning as a targeted *dispel magic* (CL equals meldshaper level) with a `+1` insight bonus on dispel checks per point of invested essentia; after resolution, invested essentia returns to your pool.

### Essentia
- Gain `+1` essentia at 2nd and 6th levels.

### Mage Shackles (Su)
- **4th level**: At will as a standard action (max 1 active set), make a melee touch attack (subject to SR via meldshaper level check) against a creature within one size category that can cast arcane spells or use spell-like abilities.
- Bound target is entangled, barred from planar movement (as *dimensional anchor*), and must succeed on a caster level check (DC `10 + meldshaper level + invested essentia`) to cast an arcane spell or use a spell-like ability.
- Cannot be damaged except by effects that unshape soulmelds; victim can escape with Escape Artist DC 35. Automatically unshapes after 24 hours unless you remain within 1 mile (or unshape as a free action).

### Word of Abrogation (Sp)
- **6th level**: Ready an action to counterspell a chosen target within 60 ft.; when it casts a spell or uses a spell-like ability, negate the effect as an immediate action with a meldshaper level check (DC `11 + enemy CL`), gaining `+1` per point of invested essentia.

### Spiritflay (Su)
- **8th level**: Target an arcane spellcaster or creature with spell-like abilities within 60 ft. (immune if it has no prepared arcane spells, unused arcane spell slots, or available spell-like abilities); Fortitude save (DC `10 + witchborn binder level + Con modifier`) or take `1d8 × invested essentia` damage and be nauseated for 1 round (half damage and no nausea on save).

### Grim Integument (Su)
- **10th level**: `1 + Con modifier` times per day (minimum 1/day) as a full-round action (provokes AoOs), enclose a foe within 30 ft. (Reflex negates, DC `10 + invested essentia + Con modifier`; subject to SR via meldshaper level check; successful save grants 24-hour immunity).
- Trapped subject is rooted and unable to move (arms bound), has total cover and total concealment (opaque, unlimited air), and can speak or use SLAs, psionics, or verbal-only spells—but takes `1d6 × invested essentia` damage (Fortitude half, DC `10 + invested essentia + Con modifier`) each time it attempts an arcane spell or SLA.
- Has hardness `10 × invested essentia` and `20 × invested essentia` hp (burst with Strength DC `20 + invested essentia`); persists while you remain within 30 ft. If destroyed or unshaped by another, invested essentia is lost for 24 hours and you become fatigued (voluntary unshaping as a full-round action or escape without destruction incurs no penalty).
