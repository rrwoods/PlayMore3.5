# Epic Spellcasting Mechanics (Epic Level Handbook)

- **Source**: *Epic Level Handbook*, pp. 71–74, 88–92, 102

## Acquiring and Preparing Epic Spells (pp. 71–72)

- **Prerequisite**: Only spellcasters who have mastered 9th-level spells and possess the **Epic Spellcasting** feat may acquire, develop, and cast epic spells. The DM has final authority over which epic spells are allowed in the campaign.
- **Two-Step Procedure**: Using epic spells requires (1) **development** and (2) **casting**.
- **No Spellbook Needed**: Once developed, an epic spell becomes an indelible part of the caster; wizards prepare it without a spellbook. Spontaneous casters (e.g., sorcerers) cast any known epic spell using an open epic spell slot. Divine casters (clerics, druids, etc.) prepare epic spells using epic spell slots.
- **Epic Spell Slots per Day**: A caster has a number of daily epic spell slots equal to `Knowledge ranks / 10` (rounded down), using:
  - `Knowledge (arcana)` for arcane epic spells.
  - `Knowledge (religion)` or `Knowledge (nature)` for divine epic spells.
  - Arcane and divine epic spell slots are tracked separately (e.g., 24 ranks in `Knowledge (arcana)` and 31 ranks in `Knowledge (religion)` grant 2 arcane and 3 divine epic spell slots per 24-hour period).
- **Rest and Recovery**: Rest requirements to regain epic spell slots match standard spell preparation rest rules. Unused epic spell slots remain available regardless of rest.

## Casting Epic Spells (pp. 72–74)

- **Spellcraft Check**: Casting an epic spell requires a Spellcraft check against the spell's **Spellcraft DC**.
  - **Success**: The spell is cast and uses one epic spell slot.
  - **Failure**: The spell fizzles and the epic spell slot is expended for the day.
  - **Take 10 / Take 20**: A caster can **take 10** when casting an epic spell, but cannot **take 20**.
  - **Capability Threshold**: A spell with a final Spellcraft DC greater than `20 + Spellcraft modifier` is beyond the caster's ability; a DC higher than `10 + Spellcraft modifier` is risky.
- **Specialist / Prohibited School Modifier (p. 74)**: A wizard gains a `+5` bonus on the Spellcraft check if the epic spell's base seed matches their arcane specialty school (or primary psionic discipline), and takes a `-15` penalty if the base seed is from a prohibited arcane school.
- **Effective Spell Level**: Epic spells have no fixed level, but are treated as **10th-level spells** for Concentration checks, spell resistance, and all other determinations where spell level matters.
- **Saving Throw DC**: Base saving throw DC against an epic spell is `20 + relevant ability score modifier` (can be increased further via factors).
- **Metamagic and Magic Items**: Metamagic feats and epic feats that manipulate normal spells cannot be used with epic spells. Characters cannot craft magic items (spell completion, spell trigger, command word, or use-activated) that cast epic spells; only major artifacts can contain epic spells.
- **Dispelling and Antimagic Field (p. 73)**:
  - Epic spells can be dispelled normally (e.g., *greater dispelling*); their only advantage is high caster level.
  - Epic spells using the *dispel* seed use `1d20 + specified modifier` vs. `DC 11 + target caster level`.
  - *Antimagic field* does not automatically suppress epic spells; each time an epic spell is subject to an *antimagic field*, make a dispel check as a 20th-level caster (`1d20 + 20`) vs. `DC 11 + epic spell's caster level`. Success suppresses the epic spell; failure allows it to function normally.
- **Variant: Spellcraft Key Ability (p. 72)**: Nonwizard spellcasters may be allowed to substitute their spellcasting key ability modifier (Charisma for sorcerers, Wisdom for clerics/druids) for Intelligence on Spellcraft checks to cast epic spells (and psionic characters may do so for Psicraft).

## Developing Epic Spells (pp. 72, 74, 88–90)

- **Existing vs. Custom Spells**: Developing a listed epic spell requires paying its stated gp, days, and XP cost (with DM approval). Characters with 24+ ranks in `Knowledge (religion)` or `Knowledge (nature)` may develop spells containing the *heal* or *life* seeds.
- **Final Spellcraft DC**: Sum the base Spellcraft DCs of all chosen **seeds**, then apply all **factors** (including `×` multipliers before mitigating factors), and finally apply **mitigating factors** last.
- **Resource Cost**: `9,000 gp × final Spellcraft DC`.
- **Development Time**: `1 day per 50,000 gp` of resource cost, rounded up to whole days.
- **XP Cost**: `1/25` of the gp resource cost (`360 XP × final Spellcraft DC`).
- **Arcane vs. Divine**: Epic spells developed by arcane casters are arcane; those developed by divine casters are divine. Casters able to cast both choose, except any spell using *heal* or *life* is always divine.
- **Combining Seeds (p. 89)**:
  - **Adding Seed DCs**: Add base Spellcraft DCs of all seeds together.
  - **School**: Caster chooses the school from among the included seeds.
  - **Descriptors**: All descriptors from every included seed apply.
  - **Components & Casting Time**: Almost all epic spells have V, S components and a 1-minute casting time; spells with *heal* or *life* also have DF components.
  - **Range, Target, Area, Effect**: Designate one **base seed** (most important to the spell's purpose); it determines range, target, area, or effect. Other seeds apply only their specific effects.
  - **Duration**: Shortest duration among included seeds governs. If any seed is dismissible, the spell is dismissible.
  - **Saving Throw**: Single saving throw only. If seeds share a save type, use it; if different, choose the most appropriate.
  - **Spell Resistance**: If any included seed allows SR, the finished spell allows SR.

## Table 2-1: Epic Seeds (p. 88)

| Seed | Base DC | Seed | Base DC |
| :--- | :--- | :--- | :--- |
| Afflict | 14 | Energy | 19 |
| Animate | 25 | Foresee | 17 |
| Animate dead | 23 | Fortify | 17 |
| Armor | 14 | Heal* | 25 |
| Banish | 27 | Life* | 27 |
| Compel | 19 | Reflect | 27 |
| Conceal | 17 | Reveal | 19 |
| Conjure | 21 | Slay | 25 |
| Contact | 23 | Summon | 14 |
| Delude | 14 | Transform | 21 |
| Destroy | 29 | Transport | 27 |
| Dispel | 19 | Ward | 14 |

*\*Spellcasters without at least 24 ranks in `Knowledge (religion)` or `Knowledge (nature)` may not use *heal* or *life* seeds.* (Note: [Table 2-1](#table-2-1-epic-seeds-p-88) prints Foresee as 11 in error; the [Foresee seed description](../content/spells/epic/epic-seedcon-sp.md#seed-foresee) and *[Damnation](../content/spells/epic/epic-a-dragonk.md#damnation)*/*[Nailed to the Sky](../content/spells/epic/epic-m-seedcom.md#nailed-to-the-sky)*/*Table 2-5* use DC 17.)

## Table 2-2: Epic Spell Factors (p. 91)

Unless stated otherwise, the same factor can be applied more than once.

| Category | Factor | DC Modifier |
| :--- | :--- | :--- |
| **Spell School** | Seed within specialist school | `-5` |
| | Seed within banned school | `+15` |
| **Casting Time** | Reduce casting time by 1 round (min 1 round) | `+2` |
| | 1-action casting time | `+20` |
| | Quickened spell (limit one quickened action/round) | `+28` |
| | Contingent on specific trigger (1) | `+25` |
| **Components** | No verbal component | `+2` |
| | No somatic component | `+2` |
| **Duration (2)** | Increase duration by 100% | `+2` |
| | Permanent duration (apply after other factors, before mitigating) | `×5` |
| | Dismissible by caster (if not already) | `+2` |
| **Range** | Increase range by 100% | `+2` |
| **Target (3)** | Add extra target within 300 ft. | `+10` |
| | Change from target to area (pick area option below) | `+10` |
| | Change from personal to area (pick area option below) | `+15` |
| | Change from target to touch or ray (300-ft. range) | `+4` |
| | Change from touch or ranged touch attack to target | `+4` |
| **Area (4)** | Change area to bolt (`5 ft. × 300 ft.` or `10 ft. × 150 ft.`) | `+2` |
| | Change area to cylinder (10-ft. radius, 30 ft. high) | `+2` |
| | Change area to 40-ft. cone | `+2` |
| | Change area to four 10-ft. cubes | `+2` |
| | Change area to 20-ft. radius | `+2` |
| | Change area to target | `+4` |
| | Change area to touch or ray (close range) | `+4` |
| | Increase area by 100% | `+4` |
| **Saving Throw** | Increase spell's saving throw DC by +1 | `+2` |
| **Spell Resistance** | Gain +1 bonus on caster level check to overcome SR | `+2` |
| | Gain +1 on caster level check to beat foe's dispel effect | `+2` |
| **Other** | Recorded onto stone tablet (5) | `×2` |
| | Increase damage die by one step (`d20` maximum) | `+10` |

- **(1)** Each contingent spell in use counts as a slot used from the caster's daily epic spell slots.
- **(2)** Seeds with instantaneous or permanent duration cannot have duration increased.
- **(3)** Changing a targeted or area seed to a touch or ranged attack removes the save if it deals damage (requires attack roll instead). Nondamaging seeds (e.g., *compel*, *slay*) still allow a save. Area spells changed to touch/ranged affect only the hit creature.
- **(4)** Changing a touch or ranged attack seed to a targeted seed removes the attack roll if it deals damage (allows save for half damage instead). Area seeds changed to targeted affect only the target; DM determines save type.
- **(5)** Must be inscribed on stone tablets or equally hard substances. Another epic spellcaster can learn the inscribed spell without development, destroying the tablet permanently (cannot be mended).

## Table 2-3: Epic Spell Mitigating Factors (p. 91)

Mitigating factors are always applied **after** all increasing epic spell factors.

| Mitigating Factor | DC Modifier |
| :--- | :--- |
| Backlash `1d6` points of damage (max `d6` = caster HD × 2) (1) | `-1` |
| Burn 100 XP during casting (max 20,000 XP) | `-1` |
| Increase casting time by 1 minute (max 10 minutes) (2) | `-2` |
| Increase casting time by 1 day (max 100 days) (2) | `-2` |
| Additional participants (ritual) | See [Table 2-4](#rituals--table-2-4-additional-participants-in-rituals-pp-9192) |
| Decrease damage die by one step (`d4` minimum) | `-5` |
| Change from target, touch, or area to personal | `-2` |

- **(1)** Caster cannot avoid or become immune to backlash damage. For non-instantaneous spells, backlash damage is dealt **per round**. If backlash kills the caster, no spell or method (not even *wish*, *true resurrection*, *miracle*, or epic spells) can return life without costing 1 level; spells that normally cost 1 level (e.g., *raise dead*) cost **2 levels**.
- **(2)** Must exhaust the full 10-minute increase (`-20` DC) before adding days (`-2` per day, up to 100 days).

## Rituals & Table 2-4: Additional Participants in Rituals (pp. 91–92)

- **Ritual Rules**: An epic spell developed as a ritual specifies an exact number of additional participants and exact spell slot levels to contribute. If the exact number or slot levels are not met, the spell automatically fails.
- **Contribution**: Each participant readies an action to contribute raw spell energy when the primary caster begins. Each participant contributes **one** spell slot (arcane or divine; treated as cast). Wizards may contribute prepared uncast slots or open unprepared slots.
- **Disruption**: For casting times longer than 1 action, all participants must stand as if casting for the full duration. If attacked, a participant makes a Concentration check as if casting a spell of the contributed slot's level. If disrupted, the spell does not necessarily fail, but that participant's DC reduction is lost.

| Spell Slot Contributed | DC Reduction | Spell Slot Contributed | DC Reduction |
| :--- | :--- | :--- | :--- |
| 1st | `-1` | 6th | `-11` |
| 2nd | `-3` | 7th | `-13` |
| 3rd | `-5` | 8th | `-15` |
| 4th | `-7` | 9th | `-17` |
| 5th | `-9` | Epic slot | `-19` |

## Variant: Epic Psionic Seeds (p. 102)

- **Epic Manifestation**: Requires 24 ranks in `Psicraft`, 24 ranks in `Knowledge (psionics)`, and ability to manifest 9th-level powers. Epic powers cost no power points; daily uses = `Knowledge (psionics) ranks / 10` (rounded down).
- **Psionic Modifiers**: Seed within primary discipline: `-5` Psicraft DC. Hide visual display (substitutes one Vi display for V and S components): `+4` Psicraft DC.
- **Base Psicraft DCs**: Same as [Table 2-1](#table-2-1-epic-seeds-p-88) except *Foresee* (`17`), *Heal* (`50`, Psychometabolism), and *Life* (`55`, Metacreativity).
