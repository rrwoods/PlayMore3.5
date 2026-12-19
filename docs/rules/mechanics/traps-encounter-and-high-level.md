# Dungeonscape Trap Mechanics & Creation Rules

- **Source**: *Dungeonscape*, pp. 120–121, 125–126, 128–138

## Encounter Traps (pp. 120–121, 125–126)

### Format & Resolution
- **Initiative**: Triggered encounter traps roll initiative and act on their initiative count for a set duration or until defeated.
- **Search**: Exceeding Search DC by ≥10 reveals a specific attack source (allowing pre-trigger disarming).
- **Disable Device**: Disarming a single attack source takes 1 round; disarming a central location takes 1d4 rounds.
- **Destruction**: Attack sources can be attacked from any square they affect or adjacent squares.
- **Dispel**: *Dispel magic* (DC 11 + CL) shuts down one attack source (or central location if present). Area *dispel magic* tests against each source until one succeeds.

### Table 6–1: Encounter Traps

| Feature | Base | Upgrades (pick one per Disadvantage) |
| :--- | :--- | :--- |
| Type | Mechanical or magic | — |
| Detection | Search DC 15 + CR | DC 20 + CR |
| Trigger | Location, detection, touch, or timed | — |
| Initiative modifier | +1/2 CR | +CR |
| Effect: Melee attacks | Atk +CR, avg dmg CR × 2.5 | +2 Atk or +CR avg dmg |
| Effect: Elemental effects | Avg dmg CR × 3.5, save DC 10 + CR | +2 save DC or +CR avg dmg |
| Effect: Spell attack | Avg dmg CR × 3.5, save DC 10 + (spell lvl × 1.5) | +2 save DC or +CR avg dmg |
| Effect: Spell effect | Spell lvl = CR/2, save DC 10 + (spell lvl × 1.5) | +2 save DC or cumulative spell effect |
| Duration | 3 rounds + 1 round/CR | +4 rounds |
| Destruction: Location | AC 10 + CR; hp CR × 2.5 (or weapon stats) | +2 AC, +CR avg hp, or +CR hardness |
| Destruction: Whole trap | AC 10 + (CR × 1.5); hp CR × 4.5 | — |
| Disarm (mechanical): Location | DC 15 + CR | +2 DC |
| Disarm (mechanical): Whole trap | DC 15 + (CR × 2) | — |
| Disarm (magic): Location / Whole | DC 25 + spell level | +2 DC (location) |
| Dispel (magic trap) | DC 11 + CL | +2 DC |

- **Advantages** (pick one instead of an Upgrade): (1) Surprise round attack (Spot or Listen DC 15 + CR allows action); (2) *Dispel magic* suppresses for only 1d4 rounds (magic only); (3) Disable Device checks take 2× normal time.
- **Disadvantages** (must pick one per Upgrade or Advantage): (1) Central disarm location shuts down whole trap; (2) Central destruction location shuts down whole trap; (3) Central dispel shuts down whole trap; (4) Each attack targets an area > 5×5 ft.; (5) –5 Search or Disable Device DC, or –2 save DC; (6) Does not attack every square each round; (7) Does not reset.

## High-Level Mechanical Traps (pp. 128–131)

- **Multiple Traps**: Linking independent traps to one trigger uses standard [Encounter Level rules](encounters-and-treasure.md#1-challenge-ratings-and-encounter-levels-pp-4849) for combined threats.
- **Invisible Traps**: *Invisibility* + *permanency* imposes –20 Search, –10 Disable Device, and denies targets Dex to AC. Normal *invisibility* ends when the trap attacks (+1 CR); *greater invisibility* + *permanency* (2,000 XP) persists on melee attack traps (+2 CR).
- **Increased Weapon Size**: Traps use one-handed Strength damage (never 1.5× Str) and require minimum attack bonus and open space:

| Weapon Size (Table 6–3) | Ranged Str (Min/Max) | Melee Str (Min/Max) | Min. Attack | Min. Space Required |
| :--- | :---: | :---: | :---: | :---: |
| Diminutive | +0 / +0 | +0 / +0 | +0 | 1 ft. × 1 ft. |
| Tiny | +0 / +1 | +0 / +2 | +0 | 2 ft. × 2 ft. |
| Small | +0 / +2 | +0 / +4 | +0 | 5 ft. × 5 ft. |
| Medium | +0 / +4 | +0 / +8 | +0 | 5 ft. × 5 ft. |
| Large | +2 / +6 | +4 / +12 | +3 | 5 ft. × 10 ft. |
| Huge | +4 / +8 | +8 / +16 | +6 | 5 ft. × 15 ft. |
| Gargantuan | +6 / +10 | +12 / +20 | +8 | 10 ft. × 20 ft. |
| Colossal | +8 / +12 | +16 / +24 | +8 | 10 ft. × 25 ft. |

- **Magic Weapons**: Ranged traps enchant the launcher, not ammunition. Minimum attack bonus = weapon size min + enhancement bonus. Non-damage weapon qualities add +1 CR per +2 bonus equivalent (damage qualities count only toward average damage). Removing the weapon breaks it and destroys both weapon and trap magic.
- **Multiple Attacks**: Melee traps can make `floor(Attack Bonus / 7)` attacks (max 4) at cumulative –5 penalties. Poison applies only to the first hit until reset. Adds +2 CR (count weapon damage once for CR/cost).
- **Special Weapon Materials**: Adamantine, cold iron, or alchemical silver add no CR; ranged cost covers 50 pieces of ammunition.
- **Skill DCs**: Search and Disable Device DCs > 20 do not increase CR (guideline DC ≥ CR + 10).

### Table 6–2: Greater Poisons

| Name | Type & Save | Initial Damage | Secondary Damage | Trap CR | Cost |
| :--- | :--- | :--- | :--- | :---: | :---: |
| Bonespear poison fusion (*FF*) | Injury DC 25 | 2d4 Str + 2d4 Dex | 2d4 Str + 2d4 Dex | +6 | 3,100 gp |
| Centipede poison, Colossal | Injury DC 23 | 2d6 Dex | 2d6 Dex | +4 | 900 gp |
| Conflagration ooze essence (*MM3*) | Contact DC 19 | 1d4 Con + 2d4 fire* | 1d4 Con + 2d4 fire* | +4 | 850 gp |
| Greensickness (*MM3*) | Inhaled DC 33 | 2d6 Str + 1d4 Con | 2d6 Str + 1d4 Con | +7 | 4,000 gp |
| Megapede poison (*MM2*) | Injury DC 44 | 2d6 Con + 1d4 Dex | 2d6 Con + 1d4 Dex | +11 | 24,000 gp |
| Pit fiend venom | Injury DC 27 | 1d6 Con | Death | +9 | 30,000 gp |
| Purple worm poison, Colossal | Injury DC 27 | 1d6 Str | 2d6 Str | +5 | 1,400 gp |
| Scorpion venom, Gargantuan | Injury DC 23 | 1d8 Con | 1d8 Con | +5 | 3,300 gp |
| Scorpion venom, Colossal | Injury DC 33 | 1d10 Con | 1d10 Con | +8 | 9,900 gp |
| Shrieking terror saliva (*MM3*) | Injury DC 19 | Unable to heal injury** | — | +1 | 5,000 gp |
| Spider venom, Gargantuan | Injury DC 20 | 2d6 Str | 2d6 Str | +4 | 850 gp |
| Spider venom, Colossal | Injury DC 28 | 2d8 Str | 2d8 Str | +6 | 1,900 gp |
| Svaklor venom (*MM3*) | Injury DC 24 | Paralysis | 1d4 Con | +6 | 3,500 gp |
| Svaklor venom, greater (*MM3*) | Injury DC 34 | Paralysis | 1d6 Con | +9 | 8,000 gp |
| Wyvern poison, Huge | Injury DC 19 | 2d6 Con | 2d6 Con | +6 | 4,000 gp |
| Wyvern poison, Gargantuan | Injury DC 21 | 2d6 Con | 2d6 Con | +7 | 5,000 gp |

- `\*` Creatures immune to poison still save vs. fire damage; creatures immune to fire still save vs. Con damage.
- `\*\*` Injury cannot be healed naturally or magically until *neutralize poison* or *heal* (*delay poison* allows magical healing while active).

### Tables 6–4, 6–5 & 6–6: Mechanical Trap Modifiers & Costs

- **CR Modifiers (Table 6–4)**: Attack Bonus (incl. weapon enhancement) +30 to +40 (+3 CR), +41 to +50 (+4 CR); Magic Weapon qualities +1/+2 (+1 CR), +3/+4 (+2 CR), +5 (+3 CR); Invisible ranged/melee (+1 CR); Invisible (greater) melee (+2 CR); Multiple melee attacks (+2 CR); Greater poison (varies).
- **Base Cost Modifiers (Table 6–5)**:
  - *Ranged Damage Bonus*: +0 to +4 (+100 gp × bonus), +5 to +8 (+200 gp × bonus), +9 to +12 (+300 gp × bonus).
  - *Melee Damage Bonus*: +0 to +8 (+100 gp × bonus), +9 to +12 (+200 gp × bonus), +13 to +18 (+300 gp × bonus), +19 to +24 (+400 gp × bonus).
  - *Multiple Melee Attacks*: +100 gp × number of attacks.
  - *Weapon Size*: Large (+100 gp), Huge (+200 gp), Gargantuan (+300 gp), Colossal (+400 gp).
- **Extra Costs (Table 6–6)**: *Invisibility* (+5,510 gp), *Greater invisibility* (+10,730 gp), Magic weapon (market price), Adamantine melee (+3,000 gp), Adamantine ammo (+60 gp, or +1,200 gp if auto reset), Alchemical silver (+180 gp), Cold iron (+50 gp, or +2,000 gp if also magic).

## High-Level Magic, Boon & Psionic Traps (pp. 132, 135–138)

### High-Level Magic Traps
- **Ethereal Traps**: Placed on the Ethereal Plane with a visual trigger and *ethereal jaunt*. Shunts to Material Plane to cast, then returns and resets next round. Found/disabled only by creatures able to see/act on the Ethereal Plane. Minimum CR 8 (+1 CR, min 8).
- **Intelligent Triggers**: Uses [intelligent item rules](intelligent-and-cursed-items.md#1-intelligent-items-pp-268271-288) (min CL 15th). CR modifiers: Empathy (+1), Speech (+2), Telepathy (+3).
- **Metamagic & Multiple Spells**: Metamagic uses adjusted spell slot level for cost. Multiple simultaneous spells use Encounter Level rules for CR.

### Boon Traps
- **Mechanics**: Visual trigger combined with *read magic* targets the nearest creature(s) in line of sight bearing a specific *arcane mark* scribed directly on the body (not gear; living creatures must renew monthly). Invisible marks require *see invisibility* or *true seeing* on the trap. Touch-spell traps are built into the floor.
- **Cost**: Standard magic trap cost + 250 gp and 20 XP (auto reset) or + 25 gp and 2 XP (one-shot) for the *read magic* trigger (or for adding *arcane mark* to a summoning trap).
- **Commandeering**: DC 16 Spellcraft check identifies the *arcane mark* mechanism; removing a boon trap destroys it.

### Psionic Traps
- **Detection & Disarm**: Requires trapfinding. `Search DC = Disable Device DC = 26 + floor(PP / 2)` (counting augmentation). `Save DC = 10 + (power level × 1.5)`.
- **Creation**: Requires Craft Universal Item feat; 1 day per 500 gp. `Base CR = 2 + floor(primary PP / 2)` (including augmentation and metapsionics).
- **Cost (Table 6–8)**:
  - *Synesthete* used in trigger: +0 cost.
  - *One-Shot (per power)*: `+25 gp × PP × (PP + 2)` and `+2 XP × PP × (PP + 2)` + `(total XP × 5 gp)`. (Source text prints `+` before `(PP + 2)` in XP; standard 1/25 GP ratio applies: e.g., 1st-level = 750 gp / 60 XP for auto-reset.)
  - *Automatic Reset (per power)*: `+250 gp × PP × (PP + 2)` and `+20 XP × PP × (PP + 2)` + `(total XP × 500 gp)`.
- **Triggers**: Proximity (*touchsight*), Alignment (*aura sight*), Sound/Touch/Visual (*synesthete*), Fixed location (*clairvoyant sense*), Illusion-proof (*psionic true seeing*), Hostility (*detect hostile intent*, 30 ft.), Psionics (*detect psionics*, 60 ft.), Thought (*read thoughts*, 60 ft., Will negates).
