# Injury, Healing, and Death

## 1. Lethal Damage
- **Source**: *Rules Compendium*, p. 72
- **Hit Point Loss**:
  - An uninjured creature has its full normal hit points.
  - Subtract lethal damage from hit points to determine current hit points; healing restores current hit points.
  - Damage does not impede a creature until its current hit points reach 0 or fewer.
- **Massive Damage**:
  - If a single attack deals 50 or more points of damage and does not kill the target outright, the target must succeed on a DC 15 Fortitude save or die regardless of current hit points.
  - Taking 50 or more points of damage from multiple attacks does not trigger massive damage unless a single attack deals 50 or more points of damage by itself.
- **Constitution Changes & Hit Points**:
  - **Constitution Increase**: A creature gains 1 hit point per Hit Die for each +1 increase in its Constitution modifier. These hit points are not temporary hit points; they can be healed magically and naturally (if the effect lasts long enough).
  - **Constitution Decrease**: A creature loses 1 hit point per Hit Die for each -1 decrease in its Constitution modifier.
  - **Minimum Normal Hit Points**: Constitution loss cannot reduce a creature's full normal hit points below 1 hit point per Hit Die, though it can reduce a wounded creature's current hit points to 0 or fewer.
  - **Constitution 0**: A creature reduced to 0 Constitution dies regardless of its current hit points.
- **Temporary Hit Points**:
  - When a creature gains temporary hit points, note its current hit point total.
  - If temporary hit points end through a means other than damage, the creature's hit points drop to that noted current hit point total. If the creature has taken damage such that its hit points are equal to or lower than the noted total when the temporary hit points end, all temporary hit points have already been lost and its hit point total does not drop further.
  - **Stacking (Same Effect)**: Temporary hit points from multiple applications of the same effect do not stack; apply only the highest value.
  - **Stacking (Different Sources)**: When temporary hit points from different sources stack, track each source and when it was gained separately. Subtract damage from the oldest effect first, then the next oldest, and so on.
  - Lost temporary hit points cannot be restored like normal hit points, even by magic.

---

## 2. Nonlethal Damage
- **Source**: *Rules Compendium*, pp. 72–75
- **Tracking**: Do not deduct nonlethal damage from current hit points. Keep a running total of accumulated nonlethal damage.
- **Sources**: Certain attacks (such as a normal human's unarmed strike) and environmental hazards (such as a [hot environment](weather.md#exposure-effects-by-band)) deal nonlethal damage.
- **Staggered**:
  - Occurs when a creature's nonlethal damage equals its current hit points (whether from nonlethal damage increasing or current hit points decreasing).
  - A staggered creature can take only a standard action or a move action each round.
  - The staggered condition ends when current hit points once again exceed nonlethal damage.
- **Unconscious**:
  - Occurs when a creature's nonlethal damage exceeds its current hit points (whether from nonlethal damage increasing or current hit points decreasing).
  - An unconscious creature falls to the ground and is helpless.
  - Spellcasters who fall unconscious and recover retain any spellcasting ability they had before going unconscious.

---

## 3. Injury & Hit Point Thresholds
- **Source**: *Rules Compendium*, pp. 72–75

### Disabled (0 Hit Points, or Stable & Conscious at Negative Hit Points)
- **Action Economy**: Can take a single move action or a single standard action each round, but not both. Cannot take full-round actions. Moves at half speed.
- **Strenuous Activity**:
  - Taking move actions does not cause further injury.
  - Performing any standard action (or any other act the DM deems strenuous) deals 1 point of damage after the completion of that act. Unless the act increased the creature's hit points, it now has negative hit points and is dying.
- **Non-Living Creatures**: Constructs, undead, and deathless are destroyed when reduced to 0 hit points.

### Dying (-1 to -9 Hit Points)
- **State**: Unconscious and can take no actions.
- **Stabilization Roll**: On the creature's initiative count each round, starting with the round it dropped below 0 hit points, roll d%:
  - **10% chance**: The creature becomes stable.
  - **90% chance**: The creature loses 1 hit point.
- **Death Threshold**: Reaching -10 hit points kills the creature.

### Dead (-10 Hit Points or Instant Death)
- **Triggers**: Current hit points reduced to -10, Constitution reduced to 0, or killed outright by massive damage or a death-dealing effect. Regardless of how it died, a dead creature has -10 hit points.
- **Effects**:
  - The creature's soul leaves its body.
  - Dead creatures cannot benefit from normal or magical healing, but can be restored to life by magic.
  - When spellcasters die, all prepared spells stored in their mind are wiped away.
  - A dead body decays normally unless magically preserved; magic that restores a creature to life also restores the body to some degree.

### Stable Creatures and Recovery
- **Stabilizing a Dying Creature**:
  - Another creature can stabilize a dying creature (preventing further hit point loss) with a DC 15 Heal check.
  - Any healing that cures a dying creature of even 1 point of damage stops hit point loss and makes it stable.
- **Healing Thresholds**:
  - Healing a dying creature to 0 hit points makes it conscious and disabled.
  - Healing a dying creature to 1 or more hit points makes it fully functional again.
- **Recovering with Help** (tended by a healer or magically healed):
  - One hour after becoming stable, roll d% (10% chance to become conscious and disabled).
  - If still unconscious, roll d% every hour with the same 10% chance to revive and become disabled.
  - Even while unconscious, the creature recovers hit points naturally; it returns to normal when its hit points rise to 1 or higher.
- **Recovering without Help** (stabilized on its own via the 10% dying roll, with no one tending it):
  - Roll d% each hour (10% chance to become conscious and disabled). Each time it fails this hourly roll, it loses 1 hit point and does not recover hit points through natural healing.
  - Once conscious and disabled, an unaided creature still does not heal naturally. Each day (starting with the day it becomes conscious), it has a 10% chance to start healing naturally; otherwise, it loses 1 hit point.
  - Once it starts recovering hit points naturally, it is no longer in danger of losing hit points in this way.

---

## 4. Healing
- **Source**: *Rules Compendium*, pp. 72–75
- **Healing Limit**: A creature can never recover more hit points than it has lost; healing cannot raise current hit points above full normal hit points.
- **Natural Healing**:
  - Getting a full 8 hours of sleep or equivalent rest (depending on race) during a 24-hour period restores 1 hit point per Hit Die or character level, whichever is more.
  - Any significant interruption (such as combat) during the rest prevents healing.
  - **Complete Bed Rest**: Resting in bed for the entire 24 hours doubles this rate (2 hit points per Hit Die or character level, whichever is more). Undertaking even light activity during the 24-hour period prevents this additional healing.
- **Long-Term Care**:
  - A healer can double another creature's hit point recovery rate with a DC 15 Heal check.
  - A healer can tend up to six patients.
  - Providing long-term care counts as light activity and requires medical supplies. You cannot give long-term care to yourself.
- **Healing Nonlethal Damage**:
  - Nonlethal damage heals at 1 point per hour per Hit Die or character level, whichever is more.
  - When a spell or effect cures hit point damage, it also removes an equal amount of nonlethal damage.
- **Magical Healing**: Restores hit points according to the individual spell's or ability's description.
- **Fast Healing** (Ex):
  - Regains hit points at a fixed rate (usually 1 or more hit points per round).
  - Functions like natural healing, except:
    - If the creature has both nonlethal and lethal damage, it heals nonlethal damage first.
    - Does not restore hit points lost from starvation, thirst, or suffocation.
    - Does not allow regrowing lost body parts or reattaching lost body parts (unless otherwise noted in the creature's description).
- **Regeneration** (Ex):
  - **Prerequisite**: A creature must have a Constitution score to have regeneration.
  - **Damage Conversion**: Damage dealt to a regenerating creature is treated as nonlethal damage, and the creature heals nonlethal damage at a fixed rate per round.
  - **Lethal Exceptions**: Certain attack forms (typically fire and acid) deal lethal damage, which regeneration cannot heal. Attack forms that do not deal hit point damage ignore regeneration.
  - **Instant Death & Coup de Grace**: Instant-death attacks (such as an assassin's death attack) threaten death only if delivered with weapons that deal the creature lethal damage. A regenerating creature rendered unconscious by nonlethal damage can be killed with a [coup de grace](helpless-defenders.md#coup-de-grace) only if the attack deals lethal damage to it; otherwise, the coup de grace fails to kill it.
  - **Limitations & Regrowth**: Does not restore hit points lost from starvation, thirst, or suffocation. Can regrow lost body portions and reattach severed limbs or body parts; unattached severed parts die and wither normally.

---

## 5. Death & Revival
- **Source**: *Rules Compendium*, pp. 72–75
- **Soul Departure**: When a living creature (not construct, deathless, or undead) dies, its soul departs its body, travels through the Astral Plane, and goes to its deity's plane (or the plane matching its alignment if it worshiped no deity).
- **Death Attacks**:
  - Usually allow a Fortitude save; failure results in instant death.
  - A death attack's victim cannot be made stable.
  - *Raise dead* does not work on a death attack's victim.
  - *Death ward* protects against death attacks.
- **Determining Cause of Death**:
  - Takes 10 minutes with the Heal skill; retries allowed as often as desired.

| Cause | DC |
| :--- | :--- |
| Physical wounds | 0 |
| Natural hazard or suffocation | 5 |
| Spell with visible effects | 10 |
| Poison | 15 |
| Spell with no visible effects | 20 |

| Condition | DC Modifier |
| :--- | :--- |
| Per day since death | +5 |

### Reviving the Dead
- **Source**: *Rules Compendium*, p. 75
- **General Restrictions**: Constructs, elementals, outsiders, and undead cannot usually be returned to life. Magic cannot bring back a creature that died of old age.
- **Revival Spells**:
  - ***Raise Dead***: Dead up to 1 day/caster level; casting time 1 minute. Body must be whole (does not regenerate missing parts). Returns with hit points equal to Hit Dice. 50% chance to lose each prepared spell (as if cast) or each unused spontaneous spell slot (as if used). Hire cost: 450 gp (9th-level caster) + 5,000 gp diamonds.
  - ***Revivify*** (*Spell Compendium*, p. 176): Cast within 1 round of death; casting time 1 standard action. Same restrictions as *raise dead*, except no level loss, no Constitution loss, and no loss of spells or spell slots. Returns at -1 hit point and stable. Material component: 1,000 gp diamonds.
  - ***Reincarnate***: Dead 1 week or less; casting time 10 minutes. Former body need not be whole; returns in a new body (player has no control over form). Hire cost: 280 gp (7th-level caster) + 1,000 gp oils and unguents. Normal revival consequences apply.
  - ***Resurrection***: Dead up to 10 years/caster level; casting time 10 minutes. Requires at least a small portion of the body. Can resurrect a creature turned into undead and then destroyed. Heals completely. Hire cost: 910 gp (13th-level caster) + 10,000 gp diamonds and holy water. Same level or Constitution loss as *raise dead*.
  - ***True Resurrection***: Dead up to 10 years/caster level; casting time 10 minutes. Requires no part of the body. Can resurrect elementals, outsiders, and creatures turned into undead and then destroyed. Restores completely with no level or Constitution loss. Hire cost: 1,530 gp (17th-level caster) + 25,000 gp diamonds and holy water.
- **Consequences of Revival**:
  - Unless revived by *true resurrection* (or *revivify*), a revived creature loses 1 level (or 1 Hit Die); if 1st level or 1 Hit Die at death, it permanently loses 2 points of Constitution instead.
  - This level or Constitution loss cannot be repaired by any mortal means, even *wish* or *miracle*. Lost levels can be regained through experience; Constitution can be raised via normal level-based ability increases (4th, 8th, 12th, 16th, 20th level).
- **Preventing & Refusing Revival**:
  - Keeping the body prevents *raise dead* and *resurrection*; *trap the soul* prevents any revivification until the soul is released.
  - A soul cannot be returned to life against its will. It knows the name, alignment, and patron deity of the creature attempting to revive it and can refuse on that basis.
