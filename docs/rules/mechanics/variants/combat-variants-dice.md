# Combat Variants: Dice and Resolution

- **Source**: *Unearthed Arcana*, pp. 129, 132–134

## Variant: Variable Modifiers (pp. 129, 132)

- Replaces static modifiers higher than `+1` or lower than `-1` on **d20 rolls only** (not damage, hit point, or percentile rolls) with variable dice.
- **Pattern above 10**: Repeats every `10` points (`+13` = `+(1d20 + 1d6)`; `-15` = `-(1d20 + 1d10)`).
- **Taking 10 and Taking 20**: Use normal static modifiers instead of variable modifiers when Taking 10 or Taking 20.

### Variable Bonuses and Penalties

| Static Modifier | Variable Bonus Dice | Variable Penalty Dice |
| :---: | :--- | :--- |
| +/-1 | `+1` | `-1` |
| +/-2 | `+1d4` | `-1d4` |
| +/-3 | `+1d6` | `-1d6` |
| +/-4 | `+1d8` | `-1d8` |
| +/-5 | `+1d10` | `-1d10` |
| +/-6 | `+1d12` | `-1d12` |
| +/-7 | `+2d6` | `-2d6` |
| +/-8 | `+3d4` | `-3d4` |
| +/-9 | `+2d8` | `-2d8` |
| +/-10 | `+1d20` | `-1d20` |
| +/-11 | `+(1d20 + 1)` | `-(1d20 + 1)` |
| +/-12 | `+(1d20 + 1d4)` | `-(1d20 + 1d4)` |
| +/-13 | `+(1d20 + 1d6)` | `-(1d20 + 1d6)` |
| +/-14 | `+(1d20 + 1d8)` | `-(1d20 + 1d8)` |
| +/-15 | `+(1d20 + 1d10)` | `-(1d20 + 1d10)` |
| +/-16 | `+(1d20 + 1d12)` | `-(1d20 + 1d12)` |
| +/-17 | `+(1d20 + 2d6)` | `-(1d20 + 2d6)` |
| +/-18 | `+(1d20 + 3d4)` | `-(1d20 + 3d4)` |
| +/-19 | `+(1d20 + 2d8)` | `-(1d20 + 2d8)` |
| +/-20 | `+2d20` | `-2d20` |

## Variant: The Bell Curve (3d6) (pp. 132–133)

- Roll **`3d6`** instead of `1d20` for all d20 rolls, applying modifiers normally.
- **Automatic Successes and Failures**: Natural `18` is an automatic success; natural `3` is an automatic failure.
- **Taking 16 and Taking 18**: Taking 20 is replaced by **Taking 16** (10x normal time; 1 minute for a standard-action check) and **Taking 18** (100x normal time; 10 minutes for a standard-action check), under the same conditions as Taking 20. Taking 10 is unchanged.
- **Threat Ranges**:

| Standard Threat Range | Bell Curve Threat Range |
| :---: | :---: |
| `20` | `16–18` |
| `19–20` | `15–18` |
| `18–20` | `14–18` |
| `17–20` | `14–18` |
| `15–20` | `13–18` |

- **Monster Challenge Ratings**: Reduce CR by `1` for monsters encountered in groups of **4 or more** (fractional CRs step down to the next lowest fraction, e.g., CR `1/2` -> `1/3`).
- **Luck Domain (p. 133)**:
  - *Granted Power*: Reroll by rolling `4d6` and dropping the lowest die.
  - *Domain Spells*: Replace *protection from energy* (3rd) with *auspicious odds*, and *break enchantment* (5th) with *mass auspicious odds*.
- **Auspicious Odds** (Evocation; Level: Luck 3; Components: V, S, M \[a copper piece\], DF; Casting Time: 1 standard action; Range: Touch; Target: Creature touched; Duration: 1 minute/level \[D\]; Save: Will negates; SR: Yes): Subject rolls `4d6` and drops the lowest die instead of `3d6` on attack rolls, saving throws, ability checks, and skill checks. If all four dice roll `1`, the spell immediately ends.
- **Auspicious Odds, Mass** (Evocation; Level: Luck 5; Range: Close \[`25 ft. + 5 ft./2 levels`\]; Target: 1 creature/3 levels, no two >30 ft. apart; Duration: 1 round/level): As *auspicious odds*, except multiple targets and shorter duration; if all four dice roll `1` for a subject, the spell ends for that subject only (or for everyone if rolled by the caster).

## Variant: Players Roll All the Dice (pp. 133–134)

- **Attacking and Defending**:
  - PCs roll attacks against enemy AC normally.
  - Enemies do not roll attacks; instead, each enemy has an **Attack Score (`11 + enemy's attack modifier`)**.
  - When attacked, the PC rolls a **Defense Check (`1d20 + character's AC modifiers`, i.e. `1d20 + AC - 10`)**. If Defense Check >= Attack Score, the attack misses.
  - *Natural 1 on Defense Check*: Enemy scores a critical threat; make a second Defense Check, and if it fails to avoid the attack, the enemy scores a critical hit.
- **Saving Throws and Magic Checks**:
  - Enemies do not roll saves; each creature has **Fortitude, Reflex, and Will Scores (`11 + save modifier`)**.
  - When a PC forces a save, the PC rolls a **Magic Check (`1d20 + spell level + ability modifier + other DC modifiers`)**. If Magic Check >= target's Save Score, the target is affected as if it failed its save; otherwise, as if it succeeded.
  - *Natural 20 on Magic Check*: Target's equipment may take damage as if it had [rolled a natural 1 on a save](../saving-throws.md#items-surviving).
- **Spell Resistance**:
  - PCs roll caster level checks (`1d20 + CL`) against enemy SR normally.
  - For incoming spells against a PC with SR, the PC rolls a **Spell Resistance Check (`1d20 + PC's SR - 10`)** against the attacker's **Caster Level Score (`11 + attacker's CL + modifiers`)**. If SR Check >= Caster Level Score, the spell fails to penetrate SR.
