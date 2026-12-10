# Epic Magic & Mythals (Lost Empires of Faerûn)

- **Source**: *Lost Empires of Faerûn*, pp. 43–50

## Mystra's Ban & Epic Spellcasting Classes (pp. 43–44)
- True spells of 10th level and higher are banned; Improved Spellcasting Capacity grants slots above 9th level only for metamagic-enhanced 9th-level or lower spells, while Epic Spellcasting (*Epic Level Handbook*) remains permitted.
- **Elven High Mage** (*Races of Faerûn*): Caster level increases by +1 per two levels (each level of spell progression).
- **Netherese Arcanist** (*Player's Guide to Faerûn*): Caster level increases by +1 per prestige class level.

## Epic Spell (p. 43)
### Ioulaum's Longevity
- **Source**: *Lost Empires of Faerûn*, p. 43
- **School**: Transmutation | **Spellcraft DC**: 152
- **Components**: V, S | **Casting Time**: 1 round | **Range**: 12,000 ft. | **Area**: 120-ft. radius
- **Duration**: Instantaneous (age extension is permanent) | **Saving Throw**: Fortitude half | **Spell Resistance**: Yes
- **To Develop**: 1,368,000 gp; 27 days; 54,720 XP. Seeds: *destroy* (DC 29), *fortify* (DC 17). Factors: target to area (+10), area to 20-ft. radius (+2), increase area by 3,600% (+144). Mitigating: 1d6 backlash (–10), burn 4,000 XP (–40).
- **Mechanics**: Deals 20d6 damage to every creature in area; living targets reduced to –10 or fewer hp (or constructs/objects/undead reduced to 0 hp) are utterly destroyed as if disintegrated. Extends the caster's current age category by 1 year per living creature slain.

## Epic Spell Seeds (p. 44)
### Seed: Mythal
- **School**: Evocation | **Spellcraft DC**: 25
- **Components**: V, S | **Casting Time**: 10 minutes | **Range**: 30 ft. | **Area**: 100-ft.-radius emanation
- **Duration**: Permanent | **Saving Throw**: None | **Spell Resistance**: No
- **Mechanics**: Creates a persistent magical field supporting up to 1 effect per caster level across four categories (prevalent spells, arointed spells, vanguard spells, prevalent powers). Cannot be dispelled, disjoined, or suppressed by nonepic spells; epic dispelling requires a CL check (`DC 21 + caster level`). *Antimagic field* suppresses only the overlapping portion.

### Seed: Shadow
- **School**: Illusion (Shadow) | **Spellcraft DC**: 23
- **Components**: V, S | **Casting Time**: 1 minute | **Range**: 0 ft. | **Target**: One duplicated creature, object, or spell
- **Duration**: 1 hour (12 hours for simple objects) | **Saving Throw**: Will disbelief | **Spell Resistance**: Yes
- **Mechanics**:
  - **Creature**: Duplicates any creature up to CR 5 (+2 DC per +1 CR) as an average specimen under absolute command; cannot advance or improve, and dissolves if slain. Naming a unique creature adds +20 DC (retains full hp, class levels, skills, knowledge, personality).
  - **Object**: Duplicates any nonmagical, unliving, unattended object up to 10 cu. ft. (+1 DC per additional cu. ft.; Craft check required for complex items); dissolves immediately if used as a material component or epic development resource.
  - **Spell**: Duplicates spells up to 1st level from one school (+5 DC per spell level above 1st, +2 DC per additional school, +10 DC for both arcane and divine); caster pays any XP cost.

## Raising a Mythal (pp. 45–50)
- **DC Formula**: `25 + (total component cost / 1,000)` + [epic spell factors](../mechanics/epic-spellcasting.md#table-2-2-epic-spell-factors-p-91), then apply mitigating factors. Does not pay the ×5 permanent duration factor.
- **Component Categories**:
  - **Prevalent Spells**: Always active on creatures in the mythal (no instantaneous spells). *Renewable* prevalent spells (e.g., *stoneskin*) refresh 24 hours after first expenditure.
  - **Arointed Spells**: Automatically fail when cast inside or targeting creatures/objects within the mythal.
  - **Vanguard Spells**: Activated by any creature inside with a command word as a standard action.
  - **Prevalent Powers**: Non-spell effects categorized as minor (1st–3rd level equivalent), medium (4th–6th), or major (7th–9th).

### Table 2–9: Mythal Component Costs
| Component | Cost | Component | Cost |
| :--- | :--- | :--- | :--- |
| Prevalent spell base | `SL × CL × 100` | Arointed school | `20,000` |
| Duration in rounds | `Base × 4` | Vanguard spell, at will | `SL × CL × 100` |
| Duration in minutes | `Base × 2` | Vanguard spell, 3/day | `SL × CL × 50` |
| Duration in 10 minutes | `Base × 1.5` | Vanguard spell, 1/day | `SL × CL × 25` |
| Renewable prevalent spell | `Base × 1/2` | Prevalent power, minor | `5,000` |
| Arointed spell | `SL × min CL × 50` | Prevalent power, medium | `20,000` |
| Arointed energy type | `10,000` | Prevalent power, major | `50,000` |
| Arointed descriptor/subschool | `15,000` | | |

- **Cost Modifiers**: **Keyed power** (restricted to specific creatures, tokens, or attuned initiates) `× 2`; **Spell trigger only** `× 1/2`; **Limited area** (<=25% of mythal area) `× 1/2`.

### Table 2–10: Special Mitigating Factors & Integrity Checks (pp. 47, 50)
| Factor | Adjustment | Mechanics |
| :--- | :--- | :--- |
| Caster dies | –50 DC | No resurrection possible. |
| Capstone | –20 DC | Physical focus; destroying it destroys the mythal. |
| Corruptible | × 3/4 DC | Base duration 100 years (+2 DC per +100% duration, applied after ×3/4); then annual Spellcraft integrity check using original caster's modifier (`initial DC = final DC - 20`, +1 per 10 years past 100, +1 per prior failure, +2 per anchor-damaging event). Rejuvenation epic spell base DC = 1/2 pre-mitigated raise DC. |
| Anchored | × 3/4 DC | Tied to local Weave; major physical/magical/spiritual disruption (e.g., city destruction or hostile outsider with HD > mythal CL for 24+ hours) triggers an integrity check. |

### Table 2–11: Mythal Integrity Failure
| d% | Effect |
| :--- | :--- |
| 01–30 | No effect, but counts as a failed integrity check. |
| 31–65 | Delete one randomly determined component. |
| 66–85 | Replace one component with a similar-theme effect of the same school at least 1 spell level lower. |
| 86–95 | Restrict a randomly chosen keyed component's key (or add a key to an unkeyed component). |
| 96–99 | Broaden a randomly chosen keyed component's key to a less restrictive category. |
| 100 | Replace one component with an unrelated effect antithetical to the original intent. |
