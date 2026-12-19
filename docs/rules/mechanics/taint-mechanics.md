# Taint Mechanics (Corruption & Depravity)

- **Source**: *Heroes of Horror*, pp. 62–63, 67–68, 125

## Core Taint Rules (p. 62)
- **Two Axes**: Physical taint (**corruption**, resisted by Fortitude save) and mental taint (**depravity**, resisted by Will save), each measured in points.
- **Prolonged Exposure**: Typically 1–3 points on initial exposure, plus 1 point per 24 hours of prolonged exposure.
- **Overload Shock**:
  - Acquiring more corruption at once than current Con modifier: Fortitude save (DC `15 + points acquired`); success = `sickened` for `1d4` rounds, failure = `nauseated` for `1d4` rounds.
  - Acquiring more depravity at once than current Wis modifier: Will save (DC `15 + points acquired`); success = `dazed` for `1d4` rounds, failure = `stunned` for `1d4` rounds.
- **Immunity & Effective Scores**: Undead and creatures with the `[Evil]` subtype are immune to negative taint effects. They automatically have effective corruption and depravity scores equal to `1/2 Cha score` (`+1` for undead, `+2` for evil outsiders) for qualifying for feats and prestige classes.

## Taint Thresholds (Table 4–1, p. 63)
Compare corruption against **Constitution** and depravity against **Wisdom**:

| Con or Wis | None | Mild | Moderate | Severe | Dead / Insane |
| :---: | :---: | :---: | :---: | :---: | :---: |
| 1–4 | 0 | 1 | 2–5 | 6–13 | 14+ |
| 5–8 | 0 | 1–3 | 4–11 | 12–27 | 28+ |
| 9–12 | 0 | 1–5 | 6–17 | 18–41 | 42+ |
| 13–16 | 0 | 1–7 | 8–23 | 24–55 | 56+ |
| 17–20 | 0 | 1–9 | 10–29 | 30–69 | 70+ |
| 21–24 | 0 | 1–11 | 12–35 | 36–83 | 84+ |
| 25–28 | 0 | 1–13 | 14–41 | 42–97 | 98+ |
| 29–32 | 0 | 1–15 | 16–47 | 48–111 | 112+ |
| 33–36 | 0 | 1–17 | 18–53 | 54–125 | 126+ |

- **Crossing Thresholds**:
  - **Mild**: Must receive *restoration*, *heal*, or *greater restoration* reducing taint to 0 within 24 hours, or permanently manifest 1 mild symptom (only *miracle* or *wish* can remove it and return taint to 0).
  - **Moderate**: Must receive *heal* or *greater restoration* reducing taint to mild within 24 hours, or permanently manifest 1 moderate symptom (retaining mild symptoms; only *miracle* or *wish* can remove it and return taint to mild).
  - **Severe**: Must receive *greater restoration* reducing taint to moderate within 24 hours, or permanently manifest 1 severe symptom (only *miracle* or *wish* can remove it and return taint to moderate).
  - **Exceeding Severe**: Corruption > severe threshold kills the character, who rises in `1d6` hours as a [tainted minion](../content/templates/templates-t-vampire.md#tainted-minion-acquired). Depravity > severe threshold drives the character permanently insane with the [tainted raver template](../content/templates/templates-t-vampire.md#tainted-raver-acquired).

## Taint and Bonus Feats (p. 67)
- Reaching **moderate** taint and reaching **severe** taint each grant 1 bonus feat (must meet prerequisites).
- Characters retain tainted feats when taint rises to a higher tier, but lose access if taint drops below the feat's prerequisite tier (regained if taint rises again).

## Resisting Taint (Table 4–4, p. 67)
- Natural taint-absorbing items (100 gp each) absorb taint before the carrier takes it, decomposing as they absorb. Carrying multiple items causes all to decompose together:
  - 1 item: 7 pts | 2 items: 12 pts | 3 items: 15 pts | 4 items: 16 pts | 5 items: 15 pts | 6 items: 12 pts | 7 items: 1 pt.

## Alignment & Codes of Conduct (p. 67)
- Characters with moderate or greater taint register as evil to *detect evil*.
- Good-aligned clerics with severe taint lose all spells and class features until atoning and reducing taint to moderate or lower (except Eberron). Paladins with moderate taint lose all paladin spells/abilities and cannot advance as paladins until atoning and reducing taint to mild or lower.

## Cleansing Taint (pp. 67–68)
- **Consent**: Taint cannot be removed unless the character is willing.
- **Threshold Lock**: Crossing a threshold locks taint at or above that threshold unless treated within 24 hours or via *atonement*, *miracle*, or *wish*.
- **Spells (outside tainted areas; max 1 reduction per specific spell per day)**:
  - *Atonement*: Requires quest + 500 XP; reduces corruption and depravity by up to caster level (can cross thresholds).
  - *Heal*: Reduces corruption and depravity by `1 per 3 caster levels` (can cross mild/moderate within 24 hours).
  - *Miracle* / *Wish*: Reduces taint to the highest value of the next lower taint level regardless of elapsed time.
  - *Remove Curse*: Reduces depravity by 1.
  - *Remove Disease*: Reduces corruption by 1.
  - *Restoration*: Reduces corruption and depravity by `1 per 4 caster levels` (can cross mild within 24 hours).
  - *Greater Restoration*: Reduces corruption and depravity by `caster level` (can cross any threshold within 24 hours).
- **Good Deeds**: Guided ritual + 1 week of daily non-adventuring good deeds (or 1 week of deity quest) reduces depravity by 1 point.
- **Sacred Springs**: Resting/cleansing for 1 full day (no other strenuous activity) reduces corruption by 1 point per day.

## Variant: Evil Spells and Taint (p. 125)
- Casting any `[evil]` spell requires a Will save (DC `10 + spell level`) or depravity increases by 1.
