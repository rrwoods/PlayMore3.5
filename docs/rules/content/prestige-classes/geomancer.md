# Geomancer

- **Source**: *Complete Divine*, pp. 41–44
- **Hit Die**: d6
- **Skill Points**: 4 + Int modifier per level
- **Class Skills**: Climb (Str), Concentration (Con), Craft (any) (Int), Diplomacy (Cha), Handle Animal (Cha), Heal (Wis), Knowledge (arcana) (Int), Knowledge (geography) (Int), Knowledge (nature) (Int), Scry (Int), Spellcraft (Int), Survival (Wis), Swim (Str) (see [Removed 3.0e Skills](../../mechanics/skills/overview.md#7-removed-and-superseded-30e-skills))
- **Weapon and Armor Proficiency**: None gained

## Requirements (p. 41)
- **Skills**: Knowledge (arcana) 6 ranks, Knowledge (nature) 6 ranks
- **Spells / Spellcasting**: Able to cast 2nd-level arcane spells and 2nd-level divine spells

## Class Progression (Table 2–11, p. 42)

| Level | BAB | Fort | Ref | Will | Special | Spellcasting |
| :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| 1st | +0 | +2 | +0 | +2 | Drift 1, spell versatility 0 | +1 level of existing class |
| 2nd | +1 | +3 | +0 | +3 | Drift 1, ley lines +1, spell versatility 1 | +1 level of existing class |
| 3rd | +2 | +3 | +1 | +3 | Drift 2, spell versatility 2 | +1 level of existing class |
| 4th | +3 | +4 | +1 | +4 | Drift 2, spell versatility 3 | +1 level of existing class |
| 5th | +3 | +4 | +1 | +4 | Drift 3, spell versatility 4 | +1 level of existing class |
| 6th | +4 | +5 | +2 | +5 | Drift 3, ley lines +2, spell versatility 5 | +1 level of existing class |
| 7th | +5 | +5 | +2 | +5 | Drift 4, spell versatility 6 | +1 level of existing class |
| 8th | +6 | +6 | +2 | +6 | Drift 4, spell versatility 7 | +1 level of existing class |
| 9th | +6 | +6 | +3 | +6 | Drift 5, spell versatility 8 | +1 level of existing class |
| 10th | +7 | +7 | +3 | +7 | Drift 5, ley lines +3, spell versatility 9 | +1 level of existing class |

## Class Features
### Spellcasting
- Each level grants new spells per day (and spells known, if applicable) as if gaining a level in one prior spellcasting class (arcane or divine; no other class benefits such as wild shape or bonus feats). Choose which class to advance at each level.

### Spell Versatility
- When casting any spell of level `<= spell versatility score` (`class level - 1`), may mix and match spellcasting parameters from any of his classes:
  - Cast arcane spells with no arcane spell failure from armor (druidic metal armor prohibition still applies).
  - Use Wisdom modifier for arcane spell save DCs, or Int/Cha modifier (whichever is normally used for arcane spells) for divine spell save DCs.
  - Use either an arcane material component or a divine focus when a spell requires either.
  - A cleric/geomancer with wizard, sorcerer, or bard levels may spontaneously convert any prepared arcane or divine spell (except domain spells) of an eligible level into a *cure* or *inflict* spell of equal or lower level (must be able to cast the latter as a cleric).

### Ley Lines
- **2nd level**: Choose one terrain: aquatic, desert, forest, hills, marsh, mountains, or plains. Effective caster level for all spells increases by `+1` in that terrain.
- **6th and 10th levels**: Either choose a new terrain at `+1` or increase the caster level bonus in an already-chosen terrain by `+1` (up to `+3` in one terrain).

### Drift (Ex)
- Gains one drift per geomancer level. First two drifts must be from Stage 1; thereafter, may choose from stage `N` only after acquiring at least two drifts from stage `N-1` (may always choose from lower stages).
- Stage 1 drifts have no game effect (purely cosmetic). Stage 2+ drifts grant permanent extraordinary abilities. Natural attacks add Str bonus on damage (except poison/acid); listed damages are for Medium size:

| Small | Medium | Large |
| :---: | :---: | :---: |
| 1d2 | 1d3 | 1d4 |
| 1d3 | 1d4 | 1d6 |
| 1d4 | 1d6 | 1d8 |
| 1d6 | 1d8 | 2d6 |
| 1d6 | 2d4 | 2d6 |

- **Stage 1 (no game effect)**: Leopard spots; cat's tail; feathers (no wings); green bushy eyebrows; vine hair; downy fur; green scaly skin; touch wilts flowers; doglike intelligible voice; zebra stripes.
- **Stage 2**:
  - Camel's hump: go without water up to 5 days.
  - Polar bear fur: `+8` Hide in snowy areas.
  - Sticky lizard feet: `+4` Climb.
  - Elk's swiftness: `+5 ft.` land speed.
  - Dryad's comeliness: `+4` Diplomacy.
  - Cat's grace: `+4` Balance.
  - Photosynthetic leaves: subsist on 1 hour/day sunlight instead of food (still needs water).
  - Sap blood: progressive damage (e.g., wounding, *decomposition*) affects you at half speed.
  - Rat's eyes: low-light vision.
  - Octopus skin: `+4` Hide.
- **Stage 3**:
  - Deer antlers: gore attack (`1d6`).
  - Body thorns: unarmed attacks deal piercing damage; attackers hitting you with natural weapons take `1d3` piercing per hit.
  - Snake constriction: `1d3` damage on successful grapple check vs. creature of your size or smaller.
  - Spider web: snare prey as monstrous spider (*MM*), cannot attack with it.
  - Fish gills: breathe both water and air.
  - Eagle's eyes: `+4` Spot in daylight.
  - Owl's eyes: `+4` Spot in dusk and darkness.
  - Hawklike talons: Weapon Finesse; 2 claw attacks (`1d3` each).
  - Crocodile jaw: bite attack (`1d6`).
  - Lionlike toe claws: 2 rake attacks (`1d4` each) when holding target.
- **Stage 4**:
  - Giant ant stinger: sting (`1d4` piercing + `1d4` acid).
  - [Wolf](../monsters/monsters-witchknifec-woo.md#wolf-cr-1) trip: free-action trip on hit with natural attack.
  - Wolverine rage: when damaged, [rage as 1st-level barbarian](../classes/half-orc-paragon.md#rage-ex), or `+1` effective rage class level (for rage benefits only).
  - Boar's ferocity: fight without penalty while disabled or dying.
  - Bear grab: [improved grab](../../mechanics/natural-attacks.md#improved-grab).
  - Leopard pounce: full attack after leaping on a foe in the first round of combat even after a move action.
  - Gorilla hands: `+2` Str checks to break objects.
  - Weasel jaw: attach on hit with bite, dealing `1d3`/round until unattached (lose Dex to AC while attached).
  - Squid ink cloud: in water, 1/minute as a free action emit 10-ft. cube ink cloud (total concealment and total darkness).
  - Hound's nose: [scent](../../mechanics/senses.md#scent) 30 ft.
- **Stage 5**:
  - Unicorn horn: `+4` Fort saves vs. poison; gore attack (`1d8`).
  - Feathered or batlike wings: fly speed `60 ft.`
  - Hedgehog spines: standard action to curl/uncurl; while curled, `+4` natural armor to AC, cannot move or attack.
  - Pixie grace: `+2` Reflex saves.
  - Earthworm tremorsense: tremorsense 30 ft.
  - Venomous canine teeth: bite delivers poison (Fort `DC 10 + 1/2 character level + Con modifier`; initial `1d2` Dex, secondary `1d4` Dex).
  - Bat's senses: [blindsense](../../mechanics/senses.md#blindsense) 30 ft.
  - Elephantine feet: trample (`2d4` bludgeoning, Reflex `DC 10 + 1/2 character level + Str modifier`).
  - Cheetah's speed: 1/hour, charge at `10×` normal speed.
  - Bark skin: `+1` natural armor to AC.
