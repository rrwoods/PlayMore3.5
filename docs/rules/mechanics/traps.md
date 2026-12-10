# Traps

- **Source**: *Dungeon Master's Guide*, pp. 67–76

## 1. Trap Categories & Detection (pp. 67–68)
- **Mechanical Traps**: Constructed with Craft (trapmaking).
  - Base Search DC 20 (simple: snare, tripwire, pit) or DC 21+ (complex: pressure plates, door mechanisms, weight/air/vibration triggers; requires trap sense class feature to detect if DC >= 21).
  - Base Disable Device DC 20.
- **Magic Traps**: Divided into **spell traps** (*fire trap*, *glyph of warding*, etc.) and **magic device traps** (Craft Wondrous Item + required spells).
  - Search DC `25 + highest spell level` (only characters with trap sense can attempt).
  - Disable Device DC `25 + highest spell level` (only characters with trap sense can attempt).
  - Saving throw DC: `10 + spell level + caster's ability modifier` (spell trap) or `10 + (1-1/2 × spell level)` (magic device trap).

## 2. Trap Elements (pp. 68–70)
- **Trigger**: Location (specific square), Proximity (distance; flying creatures trigger; magic uses *alarm* limited to trap area or alignment *detect* spell), Sound (*clairaudience*, Listen `+15`, defeated by Move Silently/*silence*), Visual (*arcane eye* unlimited LoS Spot `+20`; *clairvoyance* preselected location Spot `+15`; *true seeing* 120 ft. LoS Spot `+30`; add *darkvision* for 60 ft. dark sight), Touch, Timed, Spell.
- **Reset**: No Reset, Repair (Craft [trapmaking] DC = build DC; raw materials = 1/5 market price), Manual (~1 minute), Automatic (immediate or timed).
- **Bypass**: Lock (Open Lock DC 30), Hidden Switch (Search DC 25), Hidden Lock (Search DC 25 + Open Lock DC 30).
- **Pits**: Covered pits require DC 20 Search (when actively examining) and DC 20 Reflex save (no save if running/moving recklessly). Spring-loaded trapdoors require DC 13 Strength check to hold open. Fall damage: `1d6` per 10 ft. depth. Pit spikes: `1d4` dagger attacks per victim (`+10` melee, `1d4 + 1 per 10 ft. depth [max +5]`; does not add to average damage for CR).
- **Never Miss & Onset Delay**: Traps with no attack roll and no save (e.g., gas, liquid, crushing walls) must have an onset delay.
- **Poison**: Only injury, contact, and inhaled poisons can be used in traps (not ingested).

## 3. Designing a Trap & CR (pp. 74–75)
- **Base CR**: Mechanical = `0` (minimum final CR 1); Magic = `1`.
- **Average Damage**: Round average hit point damage to nearest multiple of 7 (round up halves, e.g., `10.5` -> `14`). For magic traps, apply either highest spell level OR average damage modifier, whichever is larger.
- **Multiple Dependent Traps**: Calculate CR and cost separately.
- **Multiple Independent Traps**: Combine CRs into Encounter Level via Table 3–1; sum costs.

### Table 3–13 & 3–14: Trap CR Modifiers (pp. 74–75)
- **Search / Disable Device DC** (mechanical only): `<= 15`: `-1`; `25–29`: `+1`; `30+`: `+2`.
- **Reflex Save DC** (mechanical pit/save trap): `<= 15`: `-1`; `16–24`: `0`; `25–29`: `+1`; `30+`: `+2`.
- **Attack Bonus** (mechanical): `<= +0`: `-2`; `+1 to +5`: `-1`; `+6 to +14`: `0`; `+15 to +19`: `+1`; `+20 to +24`: `+2`.
- **Average Damage**: `+1` per 7 points of average damage.
- **Magic Trap Highest Spell**: `+ spell level` (or `+1` per 7 average damage, whichever is larger).
- **Miscellaneous** (mechanical): Alchemical device (`+ spell level mimicked`), Liquid (`+5`), Multiple target (`+1`, or `0` if never miss), Onset delay (`1 rd: +3`, `2 rds: +2`, `3 rds: +1`, `4+ rds: -1`), Pit spikes (`+1`), Touch attack (`+1`), Poison (`+1` black adder/bloodroot/blue whinnis/carrion crawler brain juice/greenblood oil/small centipede; `+2` medium spider; `+3` giant wasp/large scorpion/malyss root/sassone leaf/shadow essence/ungol dust; `+4` insanity mist/nitharit/purple worm; `+5` deathblade/terinav root/wyvern; `+6` burnt othur/dragon bile; `+8` black lotus extract).

## 4. Trap Costs & Craft DCs (pp. 75–76)
- **Mechanical Trap Market Price**: `(1,000 gp + modifiers) × CR + extra costs` (minimum `CR × 100 gp`).
  - **Trigger**: Location/Touch `0`; Touch (attached) `-100 gp`; Proximity/Timed `+1,000 gp`.
  - **Reset**: No reset `-500 gp`; Repair `-200 gp`; Manual `0`; Automatic `+500 gp` (`0` if timed trigger).
  - **Bypass**: Lock `+100 gp`; Hidden switch `+200 gp`; Hidden lock `+300 gp`.
  - **Search / Disable DC**: `<= 19`: `-100 gp × (20 - DC)`; `20`: `0`; `>= 21`: `+200 gp × (DC - 20)`.
  - **Reflex Save DC**: `<= 19`: `-100 gp × (20 - DC)`; `20`: `0`; `>= 21`: `+300 gp × (DC - 20)`.
  - **Attack Bonus**: `<= +9`: `-100 gp × (10 - bonus)`; `+10`: `0`; `>= +11`: `+200 gp × (bonus - 10)`.
  - **Damage Bonus**: `+100 gp × bonus` (max `+4` ranged, max `+8` melee).
  - **Misc**: Never miss `+1,000 gp`; Poison / Alchemical item = item cost (`× 20` if automatic reset).
- **Magic Device Trap Cost** (1 day per 500 gp):
  - **One-Shot**: `+50 gp × CL × spell level` and `+4 XP × CL × spell level` per spell (plus material components, plus `XP components × 5 gp`).
  - **Automatic Reset**: `+500 gp × CL × spell level` and `+40 XP × CL × spell level` per spell (plus `material components × 100`, plus `XP components × 500 gp`). (*Alarm* trigger is free unless NPC-cast.)
- **Craft (Trapmaking) DC** (p. 76): Base DC `20` (CR 1–3), `25` (CR 4–6), `30` (CR 7–10); `+5` for proximity trigger; `+5` for automatic reset.
