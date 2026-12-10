# Savage Species: Advancing a Monster

- **Source**: *Savage Species*, pp. 105–110

## Advancement Methods (pp. 105–107)
- **By Character Class**:
  - Monsters with `1 HD` or less: class level replaces racial HD (`CR = total class levels`).
  - Monsters with `> 1 HD`: add class levels to existing racial HD (`CR = base creature CR + total class levels`).
  - **Monk Unarmed/Natural Attacks**: Monsters with natural attacks taking monk levels can deal natural weapon damage at the monk's unarmed attack rate or monk unarmed damage, whichever is higher.
- **By Type (Hit Dice)**:
  - Required if `Int < 3`. Gains `+1` ability score increase per `4` additional HD, `+1` feat per `3` additional HD, and skill points per additional HD (improving existing class skills).
- **Changing Size** (p. 106):
  - Adjust Str, Dex, Con first; recalculate HP, Fort save, AC (adjusted natural armor bonuses are not cumulative—use the new value), initiative, Ref save, attack bonuses (including new size modifier), and damage (`1.5 × Str` for single melee attack; `1 × Str` primary / `0.5 × Str` secondary for multiple attacks).
- **By Template** (p. 107):
  - Add template's CR adjustment to base creature's CR. Grants no additional HD (though HD die type may change).

## Advancement and CR Estimation (pp. 107–108)
- **Quick and Dirty Method** (advancing as monster):
  - Odd base HD: `+1 CR` for 1st added HD, then `+1 CR` per `2` added HD thereafter.
  - Even base HD: `+1 CR` per `2` added HD.
  - Add `+1 CR` if advancement grants a feat or ability score increase.
- **Detailed Method** (advancing as monster):
  1. Compute **Effective Hit Dice (EHD)** = `new total hit points / 4.5`.
  2. Look up base CR in Table 9–1.
  3. Add `+1` to base CR for each combat-usable special ability (or each ability that can be activated and "left on" with duration longer than instantaneous/concentration, or useful pre-combat like *invisibility*). Non-combat abilities do not add to CR.

### Table 9–1: CR Estimation (p. 107)

| Effective Hit Dice | Base CR | Effective Hit Dice | Base CR |
| :--- | :---: | :--- | :---: |
| 3 or fewer | 1/2 | 32–34 | 11 |
| 3–5 | 1 | 35–37 | 12 |
| 6–8 | 2 | 38–40 | 13 |
| 9–10 | 3 | 41–43 | 14 |
| 11–13 | 4 | 44–46 | 15 |
| 14–16 | 5 | 47–49 | 16 |
| 17–19 | 6 | 50–53 | 17 |
| 20–22 | 7 | 54–56 | 18 |
| 23–25 | 8 | 57 | 19 |
| 26–28 | 9 | per +2 EHD | +1 |
| 29–31 | 10 | | |

- **Testing the New CR** (p. 108):
  - Compare `10 + monster's best total attack bonus` vs. NPC Fighter AC of level = CR (if lower, `–1 CR`).
  - Compare `10 + NPC Fighter's best attack bonus` vs. monster AC (if it cannot hit, `+1 CR`).
  - Compare `10 + best NPC save` (Paladin Fort, Rogue Ref, Cleric/Druid Will) vs. monster special ability save DC (if higher than DC, `–1 CR`).
