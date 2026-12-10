# Combat Variants: Health, Injury, and Damage

- **Source**: *Unearthed Arcana*, pp. 113–115, 119–122

## Variant: Injury (pp. 113–115)

Replaces hit points with an injury save system:

- **Damage Value**: `ceil(damage dealt / 5)`.
- **Fortitude Save**: Whenever a creature takes damage, it makes a **Fortitude save (`DC 15 + Damage Value`)**:
  - *Natural 20*: Automatic success. *Natural 1*: Treated as failing by `10` or more.

| Save Result | Lethal Damage | Nonlethal Damage |
| :--- | :--- | :--- |
| Success | No effect | No effect |
| Failed by 1–9 | Hit (cumulative `-1` on injury saves) | Nonlethal Hit (cumulative `-1` on nonlethal injury saves) |
| Failed by 10+ | Disabled | Staggered |

- **Condition Rules**:
  - **Hit / Nonlethal Hit**: Each hit imposes a cumulative `-1` penalty on future Fortitude saves to resist injury of that type (lethal hits apply to lethal injury saves and dying stabilization saves; nonlethal hits apply only to nonlethal injury saves).
  - **Disabled**: Conscious, half speed, single move or standard action per turn (no full-round actions). Performing a standard or strenuous action worsens condition to **dying** (unless healing). Removed by `5+` points of magical healing. Suffering another hit or disabled result causes **dying**.
  - **Staggered**: Functions as disabled, except worsening/additional nonlethal hit/staggered result causes **unconscious** instead of dying. Removed by `5+` points of magical healing. A character can be both disabled and staggered (neither worsens the other; `5+` points of healing removes both).
  - **Unconscious**: Helpless; additional nonlethal hits have no effect. Regains consciousness upon recovering `1` nonlethal hit.
  - **Dying**: Unconscious; each round make a **Fortitude save (`DC 10 + 1 per turn after the first`)**, including hit penalties: fail = **dead**; succeed by `<5` = still dying; succeed by `5–9` = **stable** (unconscious); succeed by `10+` = conscious and **disabled**. Ally **DC 15 Heal check** (standard action, provokes AoO) stabilizes. Taking a hit or disabled result while dying kills the creature.
- **Healing**:
  - *Natural*: Full night's rest heals `1` lethal hit per `2` character levels (minimum `1`); 24 hours complete bed rest heals lethal hits equal to character level. Nonlethal hits heal at `1` per hour per `2` character levels (minimum `1/hour`, or prorated).
  - *Magical*: Every `5` points of magical healing removes `1` lethal hit and `1` nonlethal hit.
  - *Fast Healing / Regeneration*: Fast healing removes `1` lethal and `1` nonlethal hit per round per `5` points of fast healing (minimum `1` each) and adds its value to dying stabilization saves. Regeneration treats non-bypassing damage as nonlethal and removes `1` nonlethal hit per round per `5` points (minimum `1`).
- **Special Defenses & Targets**:
  - *Bonus HP / DR / Energy Resistance*: Grant `+1` on injury Fortitude saves per `5` points (round up) that apply to the attack (Constitution-based HP do not add extra beyond Constitution's normal Fortitude bonus).
  - *Objects*: Unattended nonmagical base Fort `+0`; magic item base Fort `2 + floor(CL / 2)`; attended items use bearer's save if better. Add hardness and `+1` per inch of thickness beyond the first; magic weapons/armor/shields add enhancement bonus. Disabled = broken/destroyed. Immune to nonlethal.
  - *No Constitution Score*: `+4` bonus on injury Fortitude saves; disabled = destroyed; immune to nonlethal.
  - *Coup de Grace*: Save result is treated as one category worse (success -> `1` hit; fail by `<10` -> disabled/staggered; fail by `10+` -> dying/unconscious).
  - *Massive Damage*: Does not apply (optional: failing injury save by `20+` renders target dying/unconscious).

### House Rule: Slower Magical Healing

- Magical healing converts damage into **nonlethal damage** rather than removing it; characters recover nonlethal damage normally via rest, and magic cannot heal nonlethal damage.

## Variant: Reserve Points (p. 119)

- Each character has a pool of **reserve points** equal to their full normal hit point total.
- When injured, reserve points automatically convert to hit points at **1 point per minute** of nonstrenuous activity (resting, walking; not climbing, swimming, or fighting).
- **Nonlethal Damage**: Each reserve point converted to a hit point also reduces nonlethal damage by `1`. As a standard action (or move action if the character has Endurance, at DM option), a character may spend reserve points up to their Hit Dice to reduce nonlethal damage by an equal amount.
- **Replenishing**: Reserve points heal naturally at the same rate as hit points. Magical healing restores hit points first; excess healing restores reserve points up to maximum.
- **Constitution Changes**: Adjust reserve points with Constitution modifier changes; if a Constitution drop reduces reserve points below `0`, deduct the excess from current hit points.

## Variant: Massive Damage (pp. 119–121)

- **Alternate Thresholds** (triggers DC 15 Fortitude save):
  - *Constitution-Based*: Current Constitution score (apply all effects of the hit, such as poison Con damage, before checking threshold).
  - *HD-Based*: `25 + (2 x Hit Dice)`.
  - [*Size-Based*](combat-variants.md#variant-massive-damage-based-on-size-p-26): `50 +/- 10` per size category larger or smaller than Medium.
  - *Combined*: Con + HD (`Con + [2 x HD]`); HD + Size (`floor(size base / 2) + [2 x HD]`).
- **Alternate Save Failure Results**:
  - *Dying*: Reduced to `-1` hp (unconscious and dying) instead of instant death.
  - *Near-Death*: Reduced to `-8` hp instead of instant death.
  - *Variable*: Roll `1d10` to set negative hp (`1–9` = `-1` to `-9` hp and dying; `10` = `-10` hp and dead).
- **Scaling the Saving Throw**: Increase the Fortitude save DC by **`+2` for every 10 points of damage** above the threshold (e.g., 50–59 = DC 15, 60–69 = DC 17, 70–79 = DC 19).

## Variant: Death and Dying (pp. 121–122)

- Characters cannot drop below **0 hit points** (no automatic death at `-10` hp).
- **0 Hit Points**: When reduced to `0` hp, attempt a **Fortitude save (`DC 10 + 2 per 10 points of damage dealt`)**:
  - *Success*: **Disabled**.
  - *Failure*: Unconscious and **dying**.
  - *Failure by 10 or more*: **Dead** (natural 1 is dying unless numeric result misses DC by 10+, in which case dead).
- **Disabled**: Conscious, half speed, single move or standard action per turn (no full-round actions). Taking a standard or strenuous action requires repeating the same DC Fortitude save to remain disabled, or become dying after completing the action. Any further lethal damage forces a new `DC 10 + 2/10 dmg` save (anything other than dead = dying). Nonlethal damage exceeding `0` hp causes unconsciousness without dying.
- **Dying**: Each round on turn, **Fortitude save (`DC 10 + 1 per turn after first`)**: fail = dead; succeed by `<5` = still dying; succeed by `5–9` = **stable** (unconscious); succeed by `10+` = conscious and disabled. Ally **DC 15 Heal check** (standard action, provokes AoO) stabilizes.
- **Stable**: Unconscious; each hour **Fortitude save (`DC 10 + 1 per hour after first`)**: fail = dying; succeed by `<5` = still stable; succeed by `5+` = conscious with `1` hp. An ally tending for 10 minutes with a DC 15 Heal check grants a `+2` bonus on this save.
- **Healing**: Any healing raising hp above `0` restores full consciousness and normal function.
- **Massive Damage Interaction**: On a failed massive damage Fortitude save, hp drop to `0` and the character immediately attempts the second Fortitude save (`DC 10 + 2 per 10 damage`) to determine dead, dying, or disabled.
