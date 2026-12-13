# Incantations

- **Source**: *Unearthed Arcana*, pp. 174–178

## Core Mechanics

- **No Spell Slots / Preparation**: Incantations do not use spell slots, need not be prepared ahead of time, can be cast an unlimited number of times per day, and can be cast by nonspellcasters.
- **Discovering Incantations**: In a well-stocked magical library:
  - Finding instructions for a specific incantation requires a **Knowledge (arcana)** check at `Casting DC - 10`.
  - Being aware of an incantation's existence requires a **Knowledge (arcana)** check at `Casting DC - 15`.
- **Casting & Skill Checks**:
  - Unless otherwise specified, the caster makes a skill check every **10 minutes** during the casting time.
  - If checks involving multiple skills are required, they may be made in any order.
  - Failing one check wastes 10 minutes; failing **two skill checks in a row** causes the incantation to fail and triggers its failure consequence (on the character who failed the second check).
  - Casting consumes all components (including expensive material components and XP) even if the incantation fails.
- **Saves & Spell Resistance**:
  - Save DC: `10 + Effective Level + Caster's Cha modifier` (unless specified otherwise).
  - Spell Resistance check effective caster level: `floor(Skill Check DC / 2)` (e.g., DC 23 rolls `1d20 + 11`).
- **Interruptions**: Casting an incantation does **not** provoke attacks of opportunity. A caster may pause the ritual to fight, cast a spell, or take another action; each round of interruption increases the DC of all subsequent skill checks by **+1**, and interrupted rounds do not count toward casting time.
- **Taking 10 / Taking 20**: May take 10 if not threatened or distracted. Incantations with Backlash components or similarly harmful aspects count as threats that prevent taking 10. May **never** take 20.
- **Secondary Casters (SC)**: Required for some incantations; cannot use Aid Another to help the primary caster's checks. Bystanders may step in if the primary or a secondary caster is killed or disabled. For checks involving any skill other than Knowledge (arcana), any secondary caster with a higher modifier than the primary caster may make that check.
- **Backlash (B)**: Suffered by the caster at the conclusion of the casting regardless of success or failure.

## Failure Categories

- **Source**: *Unearthed Arcana*, p. 176
- **Attack**: Calls a creature to battle the caster (and bystanders/secondary casters).
- **Augment**: Empowers or heals the intended target instead of weakening/damaging it.
- **Betrayal**: Subject (or rarely caster) undergoes an alignment shift to the extreme opposite over 1d6 minutes (Neutral shifts randomly to LG, LE, CG, or CE).
- **Damage**: Caster or target takes damage.
- **Death**: Caster or target dies (some allow a saving throw).
- **Delusion**: Caster believes the incantation succeeded, but it had no effect or a different one.
- **Falsehood**: Delivers false results to the caster, who believes they are true.
- **Hostile Spell**: Targets the caster with a specific harmful spell.
- **Mirrorcast**: Produces the opposite of the intended effect.
- **Reversal**: Affects the caster instead of the intended target.

## Sample Incantations

### Call Forth the Dweller
- **Source**: *Unearthed Arcana*, p. 176
- **School / Effective Level**: Divination | **Effective Level**: 6th
- **Skill Check**: Knowledge (arcana) DC 20, 6 successes
- **Failure**: Falsehood (the Dweller lies)
- **Components**: V, S, M, F, XP, B
- **Casting Time**: 60 minutes | **Range**: Personal | **Target**: You
- **Duration**: Instantaneous | **Saving Throw**: None | **Spell Resistance**: No
- **Mechanics**:
  - Contacts the Dweller on the Threshold across an open doorway; it truthfully answers questions about a particular door (passwords, trap disarming, guardian weaknesses, room beyond).
  - 42 mystic symbols are inscribed around the doorway; one symbol fades per word spoken by the Dweller, and it disappears when all 42 are gone. Non-door questions provoke an insult (also consuming 1 symbol per word).
  - *Option*: `+4` bonus on Knowledge (arcana) checks if using a doorway previously asked about.
  - **Material Component**: Materials costing 500 gp to inscribe the 42 symbols.
  - **Focus**: Open doorway large enough for a Medium creature.
  - **XP Component**: 400 XP.
  - **Backlash**: Caster is exhausted after speaking with the Dweller.

### Fires of Dis
- **Source**: *Unearthed Arcana*, pp. 176–177
- **School / Effective Level**: Conjuration | **Effective Level**: 6th
- **Skill Check**: Knowledge (arcana) DC 23, 6 successes; Knowledge (religion) DC 23, 2 successes; Knowledge (the planes) DC 23, 1 success
- **Failure**: Death of the character who failed the second consecutive skill check
- **Components**: V, S, M, XP, SC, B
- **Casting Time**: 90 minutes | **Range**: Touch | **Effect**: 80-ft.-radius burst centered on caster
- **Duration**: Instantaneous | **Saving Throw**: Reflex half (`DC 19 + caster's Cha modifier`) | **Spell Resistance**: Yes
- **Mechanics**:
  - Deals 18d6 fire damage (Reflex half) to all creatures and objects in an 80-ft.-radius spread around the caster's former location, and [ignites all flammable objects](../../mechanics/natural-hazards.md#catching-on-fire).
  - In the following round, a pit fiend emerges through the rift before it closes.
  - **Material Component**: Rare unguents and dark alchemical concoctions worth 5,000 gp.
  - **XP Component**: 1,000 XP.
  - **Extra Casters**: 6 secondary casters required.
  - **Backlash**: Caster is knocked unconscious and transported to Dis.

### Hrothgar's Journey
- **Source**: *Unearthed Arcana*, p. 177
- **School / Effective Level**: Conjuration (Teleportation) | **Effective Level**: 6th
- **Skill Check**: Knowledge (arcana) DC 20, 2 successes; Perform (oratory) DC 20, 4 successes
- **Failure**: 5d6 fire damage to caster
- **Components**: V, S, M, SC, B
- **Casting Time**: 60 minutes | **Range**: Touch | **Target**: Caster plus 4 to 12 other creatures
- **Duration**: Instantaneous | **Saving Throw**: Will negates (harmless) (`DC 16 + caster's Cha modifier`) | **Spell Resistance**: Yes
- **Mechanics**:
  - Cast only during the Winter Solstice inside a newly built windowless thatched hut in a forest with a central bonfire.
  - Upon completion, transports the caster and 4–12 listeners one-way to the Plain of Ida on [Ysgard](../../mechanics/great-wheel.md#3-outer-planes-pp-158167).
  - **Material Component**: Windowless thatched hut in a forest.
  - **Extra Casters**: 4 secondary casters required.
  - **Backlash**: [Severe heat](../../mechanics/weather.md#exposure-effects-by-band); affects all targets as well as the caster (Fortitude save every 10 minutes inside the hut).

## Creating New Incantations

- **Source**: *Unearthed Arcana*, p. 178
- **Step 1 — Determine School & Base DC**: Choose primary school for Base DC and baseline parameters; additional schools add `1/3` of their Base DC:
  - **Abjuration**: DC 32; Close; 1+ creatures within 30 ft.; Minutes; Will negates; SR Yes.
  - **Conjuration**: DC 30; Close; 1 creature; Hours (Instantaneous for Teleportation); Will negates (harmless); SR Yes (harmless).
  - **Divination**: DC 30; Long; Personal; Minutes; None; SR No.
  - **Enchantment**: DC 32; Close; 1 living creature; Minutes; Will negates; SR Yes.
  - **Evocation**: DC 34; Medium; 5-ft.-wide bolt or 20-ft.-radius burst; Instantaneous; Reflex half; SR Yes.
  - **Illusion**: DC 32; Touch; 1 living creature or 20 cu. ft. of matter; Minutes; Will disbelief; SR No.
  - **Necromancy**: DC 34; Close; 1+ creatures or corpses; Instantaneous; None; SR No.
  - **Transmutation**: DC 32; Medium; 1 creature or 20 cu. ft. of matter; Rounds; Fortitude half (often harmless); SR Yes.
- **Step 2 — Modify DC**:

| Factor | Check DC Modifier |
| :--- | :---: |
| Requires checks involving >1 skill | -1 |
| Requires a skill not on wizard class skill list | -1 |
| 1 hour between checks | -1 |
| Casting time restricted (e.g., full moon) | -4 |
| Casting time severely restricted (e.g., lunar eclipse) | -8 |
| Range: Touch <-> Close / Close <-> Medium / Medium <-> Long | +2 / -2 |
| Area: Doubling / halving area | +3 / -3 |
| Unwilling target must be helpless | -2 |
| Limited targets (by HD, creature type, etc.) | -3 |
| Single target to multiple targets | +4 |
| Duration: Rounds <-> Minutes | +2 / -2 |
| Duration: Minutes <-> Hours | +4 / -2 |
| Duration: Hours <-> Days | +6 / -2 |
| Duration: Days <-> Permanent or Instantaneous | *\[OCR missing\]* |
| Expensive material component | -1 / -2 / *\[OCR: E\]* (25,000 gp) |
| Expensive focus | -1 / -2 (25,000 gp) |
| XP component: Per 100 XP (max 1,000 XP) | -1 |
| Extra casters: 1–10 / 11–100 / 101+ secondary casters | -2 / -6 / -10 |
| Backlash: Per 2d6 damage | -1 |
| Backlash: Caster exhausted | -2 |
| Backlash: Per negative level | -2 |
| Backlash: Caster reduced to -1 hp | -3 |
| Backlash: Caster infected with disease | *\[OCR: E\]* |
| Backlash affects secondary casters too | -1 |

- **Step 3 — Set Effective Level (6th–9th)**:
  - **Total Successes Required**: Equal to effective level.
  - **Save DC**: `10 + effective level + caster's Cha modifier`.
  - **Caster Level (for Duration & Range)**: `2 * effective level`.
