# Vitality and Wound Points

- **Source**: *Unearthed Arcana*, pp. 115–119

## Vitality Points (p. 116)

- Characters gain vitality points each level by rolling their class Vitality Die and adding their Constitution modifier (minimum **1 vitality point** per level).
- At 1st level, a character receives the maximum Vitality Die result plus Constitution modifier.

### Table 4–6: Vitality Points (p. 116)

| Class | Vitality Points at 1st Level | Vitality Die |
| :--- | :--- | :---: |
| Barbarian | 12 + Con mod | d12 |
| Bard | 6 + Con mod | d6 |
| Cleric | 8 + Con mod | d8 |
| Druid | 8 + Con mod | d8 |
| Fighter | 10 + Con mod | d10 |
| Monk | 8 + Con mod | d8 |
| Paladin | 10 + Con mod | d10 |
| Ranger | 8 + Con mod | d8 |
| Rogue | 6 + Con mod | d6 |
| Sorcerer | 4 + Con mod | d4 |
| Wizard | 4 + Con mod | d4 |

## Wound Points (p. 116)

- A character's wound points equal their **current Constitution score**.
- Damage reduces wound points only after all vitality points are depleted, or when struck by a critical hit.

## Critical Hits (pp. 116–117)

- Critical hits deal **normal damage** (no damage multiplier), applied directly to **wound points** instead of vitality points.
- Any critical hit automatically **overcomes a creature's damage reduction**, regardless of weapon type or material.
- Weapons with a critical multiplier greater than `x2` expand their threat range instead:

| Standard Multiplier | New Threat Range |
| :---: | :---: |
| `x3` | `19–20` |
| `x4` | `18–20` |
| `x5` | `17–20` |

- **Optional Rule (p. 117)**: Reduce bonus damage dice on critical hits (such as *flaming* weapons or sneak attack) to **1 point per die** (noncritical hits deal normal bonus dice).

## Injury and Death (pp. 116–117)

- **No Lethal/Nonlethal Distinction**: Attacks and effects that normally deal nonlethal damage reduce vitality points (or wound points on a critical hit).
- **0 Vitality Points**: Excess damage reduces wound points.
- **Wound Damage Effects**:
  - The first time a character takes any wound damage, they become **fatigued** (cannot run or charge; `-2` penalty to Strength and Dexterity) until they rest for 8 hours or all wound damage is healed. Additional wound damage does not cause exhaustion.
  - Each time an attack deals wound damage, the target must succeed on a **Fortitude save (`DC 5 + wound points lost`)** or be **stunned** for `1d4` rounds. Another character may spend a standard action to help a stunned character recover, ending the stunned condition.
- **0 Wound Points**: Wound points cannot drop below `0`. Upon reaching `0` wound points, attempt a **DC 15 Fortitude save**:
  - *Success*: **Disabled**.
  - *Failure*: Unconscious and **dying**.
- **Disabled**: Conscious, moves at half speed, and may take only a single move action or standard action per turn (no full-round actions). Move actions carry no risk; taking any standard action (or strenuous action, including quickened spells) worsens condition to **dying** unless the action involves healing.
- **Dying**: Unconscious and near death. Each round on their turn, attempt a **Fortitude save (`DC 10 + 1 per turn after the first`)**:
  - *Failure*: **Dead**.
  - *Succeed by less than 5*: Still dying; continue saving each round.
  - *Succeed by 5–9*: **Stable** (unconscious).
  - *Succeed by 10 or more*: Conscious and **disabled**.
  - Another character can stabilize a dying character with a **DC 15 Heal check** as a standard action (provokes attacks of opportunity).
- **Stable and Recovery**:
  - Every hour, a stable unconscious character attempts a **Fortitude save (`DC 10 + 1 per hour after the first`)**: failure = dying; succeed by `<5` = still stable; succeed by `5+` = conscious and disabled.
  - An unaided stable conscious character at `0` wound points has a **10% chance per day** to begin recovering wound points naturally (ending the danger of dying).
  - A dying character stabilized via a Heal check has a **10% chance per hour** (starting 1 hour after stabilization) to regain consciousness (becoming disabled). While unconscious, they still recover wound points naturally, becoming conscious and able to act normally at `1+` wound points.

## Constitution Damage & Special Damage (p. 117)

- **Constitution Damage**: Each `1` point of Constitution damage reduces wound points by `1`; each `2` points of Constitution damage reduces vitality points by `1` per Hit Die. At `0` Constitution, the character dies even if wound points remain.
- **Coup de Grace**: Automatically hits and scores a critical hit (damage applied to wound points). If the defender survives, they must succeed on a **Fortitude save (`DC 10 + damage dealt`)** or die.
- **Massive Damage**: The standard massive damage rule does not apply.

## Healing (pp. 117–118)

- **Natural Healing**:
  - *Vitality Points*: Recover **1 vitality point per hour per character level**.
  - *Wound Points*: Recover **1 wound point per character level** with a full night's rest (minimum `1`), or **2x** that amount with 24 hours of complete bed rest. Significant interruption prevents healing that night.
  - *Assisted Healing*: Long-term care (Heal skill, *Player's Handbook*, p. 75) doubles natural recovery of both vitality and wound points.
- **Magical Healing**:
  - *Die-roll healing spells* (e.g., *cure moderate wounds*): The die roll restores **vitality points**, and any fixed modifier (such as caster level) restores **wound points**.
  - *Fixed-amount healing* (e.g., *heal*): Restores lost **wound points** first, then applies remaining healing to **vitality points**.

## NPCs and Monsters (pp. 118–119)

- **NPC Classes**: Adept, aristocrat, commoner, expert, and warrior grant **no vitality points**. Such characters have wound points equal to their Constitution score, and all damage reduces wound points.
- **Monsters**:
  - *Vitality Points*: Equal to standard hit points based on Hit Dice, type, and Constitution score.
  - *Wound Points*: Current Constitution score multiplied by size factor:

| Size | Wound Point Multiplier |
| :--- | :---: |
| Fine | `x 1/8` |
| Diminutive | `x 1/4` |
| Tiny | `x 1/2` |
| Small | `x 1` |
| Medium | `x 1` |
| Large | `x 1` |
| Huge | `x 2` |
| Gargantuan | `x 4` |
| Colossal | `x 8` |

- **Creatures Without Constitution Scores**: Have **no vitality points**; wound points equal normal hit points based on Hit Dice and type. Never fatigued or stunned by wound damage.
- **Bonus Hit Points**: Racial bonus hit points (e.g., constructs) and permanent hit point bonuses (e.g., Toughness) become **bonus wound points**.
- **Fast Healing**: Restores vitality points at the listed rate (or wound points if the creature has no Constitution score; grants no benefit to creatures with a Constitution score that lack vitality points).
- **Regeneration**: All damage dealt (including critical hits) is vitality damage, healed at the listed rate per round. At `0` vitality points, the creature becomes fatigued; excess damage does not reduce wound points. Attack forms that bypass regeneration (typically fire and acid) deal wound damage unless the creature succeeds on a **Fortitude save (`DC 10 + damage dealt`)** to convert it to vitality damage.
- **Monster Challenge Ratings (p. 119)**:
  - Increase CR by **`+1`** for Gargantuan and Colossal creatures with a Constitution score.
  - Move fractional CRs up to the next highest fraction (e.g., CR `1/4` -> `1/3`; CR `1/2` -> `1`).
