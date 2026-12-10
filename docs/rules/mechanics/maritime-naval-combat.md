# Stormwrack: Narrative Naval Combat

## Initiative and Advantage
- **Source**: *Stormwrack*, p. 25
- Individual characters act on normal initiative; ships update relative positions at the end of each round in the **movement step**:
  1. Check for advantage, if necessary.
  2. Opposing ship declares heading and speed.
  3. Advantaged ship declares heading and speed.
  4. Ships move; adjust range based on declared headings and speeds.
  5. Opposing ship resolves special maneuvers, if any.
  6. Advantaged ship resolves special maneuvers, if any.
  7. Round ends.
- **Ship vs. Monster**: For ships moving >10 ft./round against swimming monsters, treat the ship as stationary on the battle mat and move all creatures in the water astern by the ship's speed once per round at initiative count 0.

### The Advantage
- **Source**: *Stormwrack*, p. 25
- **Determining Advantage**: At combat start, commanders make opposed advantage checks: `Profession (sailor)` + [vessel's shiphandling bonus](vehicles.md#vehicle-statistics--maneuverability). Higher check modifier wins ties.
- **Keeping Advantage**: Advantage persists until a new advantage check is triggered by any of:
  - Advantaged commander fails to spend a standard action to command the vessel.
  - Advantaged vessel is holed.
  - Advantaged vessel has a rigging section destroyed.
  - Disadvantaged vessel succeeds on a *come about* special maneuver.
  - Advantaged vessel fails an attempt to *grapple*, *ram*, or *shear*.

## Actions
- **Source**: *Stormwrack*, p. 26
- **Captain / Commander**: Must spend a **standard action** each round to direct movement/maneuvers (no skill check). Failure prevents directing heading/speed changes or special maneuvers and grants the opposing captain a new advantage check (if the opposing captain spent a standard action commanding).
- **Helmsman**: Must spend a **standard action** each round to steer; failure prevents heading changes in the movement step.
- **Oarsmen**: Minimum required rowers must spend **full-round actions** rowing; failure drops rowed speed to 0 and prevents heading changes.
- **The Watch**: Minimum required watch sailors must spend **standard actions** trimming sails/rigging; failure prevents speed changes.

## Maneuvering

### Range, Heading, and Speed
- **Source**: *Stormwrack*, pp. 26–27
- **Default Opening Range**: `(2d6 + 2) × 100` feet.
- **Headings**:
  - **Closing**: Pointed toward enemy; forward-bearing weapons can fire; enemy attacks hit bow.
  - **Holding**: Maintaining position; choose bow, stern, port, or starboard to face enemy (weapons on that facing fire; enemy attacks hit that facing).
  - **Opening**: Pointed away from enemy; aft-bearing weapons can fire; enemy attacks hit stern.
- **Speed**:
  - **Oared Vessels**: May set any speed up to current maximum each round. May **sprint** (+50% speed) for up to 10 rounds, after which rowers are fatigued and ship speed is halved while fatigued.
  - **Sailing Vessels**: May change speed by at most **10 feet per round** (up to current maximum based on wind/current).

### Movement
- **Source**: *Stormwrack*, p. 27
- **Table 1–5: Narrative Movement**:

| Advantaged Heading | Opp: Close | Opp: Hold | Opp: Open |
| :--- | :--- | :--- | :--- |
| **Close** | Minus sum | Minus adv. speed | +/– difference |
| **Hold** | Minus 1/2 opp. speed | No change | Plus 1/2 opp. speed |
| **Open** | +/– difference | Plus adv. speed | Plus sum |

- **+/– Difference**: If faster ship is closing on slower ship, reduce range by difference; if faster ship is opening on slower ship, increase range by difference.
- **Passing (Range ≤ 0)**: Advantaged ship may attempt a *ram*, *grapple*, or *shear*. If not ramming, negative range means the faster ship passes the other. If negative distance exceeds ship length, the ships have passed completely: any ship that was closing is now opening, and any overtaken ship that was opening is now closing.

### Special Maneuvers
- **Source**: *Stormwrack*, p. 27
- A ship may attempt **one** special maneuver per round during the movement step:
- **Come About**: Reduce speed by 10 ft. and choose a new heading. If disadvantaged, a **DC 15 Profession (sailor)** check forces an immediate advantage check.
- **Grapple**: Requires advantage and range ≤ 20 ft. Automatic if opponent accepts; otherwise opposed `Profession (sailor) + shiphandling` check (tie succeeds). On success, both ships drop to 0 speed and are adjacent on the next movement step.
- **Escape a Grapple**: Opposed `Profession (sailor)` check (maintaining captain gains **+4**, escaping captain takes **–4**). On success, escaping ship is free, gains +10 ft. speed, and assumes chosen heading.
- **Ram**: Requires advantage and range ≤ 0 ft. (or would pass opponent). Automatic if opponent accepts; otherwise opposed `Profession (sailor) + shiphandling` check (tie succeeds). Deals ship's ramming damage by speed (e.g., 3d6 per 10 ft. of speed). If target has an opening heading, halve damage dealt and taken. Ramming ship takes half damage dealt if equipped with a ram, or full damage dealt otherwise. Both ships drop to 0 speed and are grappled.
- **Shear**: Requires advantage and range ≤ 10 ft. (or would pass opponent) against an oared vessel. Automatic if opponent accepts; otherwise opposed `Profession (sailor) + shiphandling` check (tie succeeds). Shears off oars: target's speed drops to 0 and it cannot change speed until putting out new oars (**3 full rounds**).

## Attacking Ships
- **Source**: *Stormwrack*, p. 28
- **Overall AC vs. Section AC**: Firing at overall AC hits a randomly determined hull/rigging section. Firing at a specific section uses that section's higher AC.
- **Damage to Ship Sections**:

| Attack Form | Damage |
| :--- | :---: |
| Melee weapon, piercing | Half |
| Melee weapon, other | Full |
| Ranged weapon, Small or Medium | None |
| Ranged weapon, Large | Half |
| Siege engine, ballista | Half |
| Siege engine, other | Full |
| Acid | Half |
| Cold | Quarter |
| Electricity | Half |
| Fire | Half |
| Force | Full |
| Sonic | Full |

- **Siege Engines** (*Stormwrack*, p. 28): Cannot be fired if the ship is taking heavy rolls or green water over the decks.
  - **Direct Fire**: Standard ranged attack roll.
  - **[Indirect Fire](wilderness-and-urban.md#table-326-siege-engines)**: Check (`d20 + BAB + Int mod + range increment mod + cumulative previous-shot bonus`) vs. **DC 15 + target AC (+5 if firing ship moving, +5 if target ship moving)**. Any heading or speed change by either ship resets the cumulative previous-shot bonus. If targeting a section, a failed check that still beats overall AC hits a missed square: roll 1d8 (1 = short toward attacker, 2–8 clockwise) and count `1d4` squares per range increment.

## Magic in Naval Combat
- **Source**: *Stormwrack*, pp. 29–30
- Ships count as unattended objects (no saving throws; magical augmentations save at `2 + 1/2 caster level`). Damaging spells affect all hull sections in their area; targeted hull sections must be visible.
- **Notable Spell Interactions**:
  - *Acid fog / solid fog*: Stationary; reduces ship speed to 5 ft./round while any part is inside.
  - *Animate objects*: Animated ship cannot attack creatures aboard it.
  - *Animate rope*: Mucks rigging, reducing enemy ship speed by 5 ft. for duration.
  - *Cloudkill / incendiary cloud*: Stationary unless ship is opening at 10 ft./round.
  - *Control water*: Enemy ship cannot move for duration and must make a seaworthiness check (DC = caster level) or founder.
  - *Control winds*: Stationary; does not persist long enough to force a foundering check.
  - *Earthquake*: No effect in open waters.
  - *Evard's black tentacles*: Do not attack ships, but attack crew within reach.
  - *Flaming sphere*: Can start fires; moving it across open water requires a **DC 22 Spellcraft** check or it is extinguished.
  - *Gust of wind*: On own ship, grants Severe wind (×3 speed with **DC 15 Profession (sailor)** check) for 2 movement steps; on enemy ship, creates an impassable headwind for 2 movement steps. Does not force a foundering check.
  - *Heat metal*: Can start a fire in rounds 3–5.
  - *Invisibility sphere*: Conceals a vessel of Huge size or smaller and all aboard.
  - *Otiluke's freezing sphere*: Ice touching ≥50% of one side's length (or surrounding ship) drops speed to 0 for duration.
  - *Passwall*: Holes 1 hull section (counts as destroyed until spell ends).
  - *Polymorph any object*: Cannot affect vessels of Huge size or larger.
  - *Repel wood*: Does not affect ship caster stands on; repels wooden vessels within 60 ft.
  - *Reverse gravity*: Affects vessel only if completely enclosed; ship must make a foundering check (`DC 10 + 2 per 10 ft. fallen`) on return.
  - *Rusting grasp*: Holes 1 hull section of an iron-hulled vessel.
  - *Wall of force*: Ship striking it drops to 0 speed and takes collision damage.
  - *Fire-starting spells*: *Fireball, fire seeds, flame arrow, flame blade, flaming sphere, heat metal (rounds 3–5), lightning bolt, meteor swarm, produce flame*. *Do not start fires*: *Fire storm, flame strike, incendiary cloud, prismatic spray, scorching ray, wall of fire*.
  - *Ineffective against ships*: *Ironwood* (too large), *magic missile*, *shatter*, *warp wood* (area too small).

## Attacks on the Crew & Fires
- **Source**: *Stormwrack*, p. 31
- **Crew Cover**: Main deck gunwales grant cover (**+4 AC, +2 Reflex**) against outside attacks; sterncastle, forecastle, ports, hatches, or windows grant improved cover (**+8 AC, +4 Reflex**).
- **Crew Losses**:
  - **Rowers**: Below minimum rowers = half rowed speed; below half minimum = 5 ft./round.
  - **Watch**: Below minimum watch = **–4** shiphandling; below half minimum = **–8** shiphandling, cannot change speed, and loses 10 ft. speed per heading change.
- **Fires**: Make an unmodified d20 **fire check** (success = no fire; **+4** if ship prepared for battle with wet sails/lines and sand/water buckets):
  - DC 5 (flaming arrow), DC 8 (alchemist's fire/firebomb), DC 15 (firespout), DC `10 + spell level` (ongoing fire spell/effect), Save DC (monster fire aura/breath/ability).
  - On failure, half of exposed squares (min 1) ignite. Burning squares deal **2d6 damage/round** to the hull section and any creature entering. Each round roll d%: `01–10` 1 square dies out; `11–75` no change; `76–100` spreads to 1 adjacent square per 4 burning squares.
  - **Extinguishing**: Full-round action in adjacent square: **DC 10 Strength** extinguishes 1 square (**DC 20** extinguishes 2). *Create water* extinguishes 1 square per 4 gallons (min 1); *quench* extinguishes all in area.

## Damage, Sinking, and Repair
- **Source**: *Stormwrack*, pp. 31–32
- **Damage States**:
  - **Damaged** (1 hull section ≤50% hp): –5 ft. base speed.
  - **Severely Damaged** (2+ hull sections ≤50% hp): –10 ft. base speed (does not stack with Damaged).
  - **Holed** (1 hull section at 0 hp): All adjacent hull sections drop to 50% normal hp on the following round (cascading if already damaged; ship is Severely Damaged). Triggers a **sinking check**.
  - **Demolished** (≥25% of sections destroyed): Sinks immediately (1d6 minutes).
  - **Rigging Damaged** (1 rigging section ≤50% hp): –5 ft. base speed. With 2+ rigging sections damaged, wind counts as one category lighter.
  - **Dismasted** (1 rigging section at 0 hp; does not cascade): 1-masted ship cannot sail; 2–3-masted ship loses 10 ft. base sailing speed (does not stack with Rigging Damaged). Shiphandling penalty: **–4** (missing 1 of 3 masts) or **–8** (missing 1 of 2 or 2 of 3 masts). Completely demasted ships become derelicts.
- **Sinking Check**: Each time holed, commander makes `Profession (sailor) + seaworthiness` check vs. **DC 15 (+4 per hole after the first)**. On success, repeat every 1 hour until repaired or sunk. On failure, ship [begins to sink](maritime-hazards.md#sinking-and-shipwreck) (`d%` minutes, or `1d6` minutes if ≥25% sections lost).
- **Repairs**:
  - **Damaged Section**: 1 minute uninterrupted work + Craft (carpentry for wood, armorsmithing for metal, sailmaking for rigging); restores **1 hp per point above 19** (lead carpenter rolls; others use Aid Another).
  - **Shoring Weakened Section**: 1 minute uninterrupted work + **DC 25 Craft** check; restores half the hp lost from adjacent section's destruction.
  - **Destroyed Section**: Repair cost = `(destroyed sections ÷ total sections) × 1/2 ship cost`. Daily **DC 20 Craft** check repairs **100 gp/day** (200 gp/day at dock/small shop, 500 gp/day at large shipyard).

## Sighting Another Ship & Distinctive Colors
- **Status**: Unarbitrated Domain Specification
- **Source**: *Stormwrack*, p. 25 *(sighting another ship / distinctive colors rules are not present in the source markdown archive)*
