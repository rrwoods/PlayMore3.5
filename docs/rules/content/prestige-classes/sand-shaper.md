# Sand Shaper

- **Source**: *Sandstorm*, pp. 76–81
- **Hit Die**: d6
- **Skill Points**: 4 + Int modifier per level
- **Class Skills**: Climb (Str), Concentration (Con), Craft (Int), Diplomacy (Cha), Handle Animal (Cha), Heal (Wis), Intimidate (Cha), Jump (Str), Knowledge (nature) (Int), Listen (Wis), Profession (Wis), Ride (Dex), Search (Int), Sense Motive (Wis), Spellcraft (Int), Spot (Wis), Survival (Wis)
- **Weapon and Armor Proficiency**: None gained

## Requirements (p. 76)
- **Alignment**: Any neutral
- **Skills**: Knowledge (nature) 4 ranks, Survival 4 ranks
- **Feats**: Touchstone (City of the Dead)
- **Spells / Spellcasting**: Arcane caster level 5th

## Class Progression (Table 3–4, p. 77)

| Level | BAB | Fort | Ref | Will | Special | Spellcasting |
| :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| 1st | +0 | +0 | +0 | +2 | Desert insight, dust magic, sand shape | — |
| 2nd | +1 | +0 | +0 | +3 | Sandform | +1 level of existing arcane spellcasting class |
| 3rd | +1 | +1 | +1 | +3 | Sand stride | +1 level of existing arcane spellcasting class |
| 4th | +2 | +1 | +1 | +4 | Improved sand shape | +1 level of existing arcane spellcasting class |
| 5th | +2 | +1 | +1 | +4 | Improved dust magic 3/day | +1 level of existing arcane spellcasting class |
| 6th | +3 | +2 | +2 | +5 | — | +1 level of existing arcane spellcasting class |
| 7th | +3 | +2 | +2 | +5 | Desert slumber, improved dust magic 4/day | +1 level of existing arcane spellcasting class |
| 8th | +4 | +2 | +2 | +6 | — | +1 level of existing arcane spellcasting class |
| 9th | +4 | +3 | +3 | +6 | Greater dust magic 5/day | — |
| 10th | +5 | +3 | +3 | +7 | Desert shroud | +1 level of existing arcane spellcasting class |

## Class Features
### Spellcasting
- At each level except 1st and 9th, gains new spells per day, caster level, and spells known (if applicable) as if gaining a level in a previously held arcane spellcasting class (no other class benefits).

### Dust Magic (Ex)
- When casting arcane spells in any waste terrain, effective caster level increases by `+1`.
- Also applies in nonwaste environments while carrying `15 lb.` or more of sand as equipment.

### Desert Insight
- Gains knowledge of additional spells (available to prepare for prepared casters or added to spells known for spontaneous casters once able to cast spells of that level; `†` indicates spells in *Sandstorm* Ch. 5):
  - **1st**: *bear's endurance*, *bull's strength*, *cat's grace*, *endure elements*, *parching touch*†, *speak with animals*, *summon desert ally I*†
  - **2nd**: *eagle's splendor*, *fox's cunning*, *heat metal*, *owl's wisdom*, *resist energy*, *summon desert ally II*†, *summon swarm*
  - **3rd**: *control sand*†, *desiccate*†, *dispel magic*, *dominate animal*, *haboob*†, *slipsand*†, *summon desert ally III*†, *sunstroke*†, *tormenting thirst*†, *wind wall*
  - **4th**: *blast of sand*†, *summon desert ally IV*†, *wall of sand*†, *wither*†
  - **5th**: *choking sands*†, *flaywind burst*†, *flesh to salt*†, *summon desert ally V*†, *transmute sand to stone*†, *transmute stone to sand*†
  - **6th**: *awaken sand*†, *mummify*†, *sandstorm*†, *summon desert ally VI*†
  - **7th**: *mass flesh to salt*†, *summon desert ally VII*†
  - **8th**: *summon desert ally VIII*†, *whirlwind*
  - **9th**: *summon desert ally IX*†

### Sand Shape (Sp)
- Sculpts waste soil (sand, dust, gravel) into a solid mundane object (no liquids, gases, or living matter) via a caster level check (may take 10). Casting time is `DC minutes`.
- Base DC by volume: `<=1 cu. ft.` (`-5`), `1.1–2.0` (`0`), `2.1–4.0` (`5`), `4.1–8.0` (`10`), `8.1–12.0` (`15`), `12.1–16.0` (`20`), `16.1–24.0` (`25`), `24.1–30.0` (`30`).
- Complexity DC modifiers (cumulative): Fine details (`+2`), Functioning tool (`+2`), Functioning armor/weapon (`+5`), Multiple parts (`+5`), Masterwork version (`+10`), Moving parts (`+10`).
- Objects persist for `10 minutes per class level` regardless of distance, have no magical properties (radiate faint transmutation), and have hardness `5` and hp by size: Fine `1`, Diminutive `2`, Tiny `3`, Small `5`, Medium `8`, Large `10`, Huge `15`, Gargantuan `20`, Colossal `25`.
- May maintain up to class level objects simultaneously (creating another reverts the oldest to sand); items created from [*shapesand*](../items/mundane/items-quickfr-si.md#shapesand-jug) do not count against this limit.

### Sandform (Sp)
- At 2nd level and higher, `1/day` transforms body and gear into animated sand for up to `1 minute + 1 round per class level`, as [*sandform*](../spells/spells-rusti-scald.md#sandform).

### Sand Stride (Sp)
- At 3rd level and higher, `1/day` flies as *overland flight*. Must begin and end flight on a square of waste terrain; crossing nonwaste terrain ends the flight immediately, dropping the caster safely to the ground.

### Improved Sand Shape (Sp)
- At 4th level and higher, sculpts waste soil (`3 cu. ft.` unless noted) into an animate creature via a caster level check (may take 10); casting time is `DC minutes`. Duration is `1 minute + 1 round per class level` (unless noted), regardless of distance.
- Created creatures have `DR 5/—`, are destroyed at `0 hp`, and share the maintained limit (class level) with *sand shape*.
  - **Desert Eagle (DC 20)**: Identical to [normal eagle](../monsters/monsters-dwarfn-earthelementalg.md#eagle-cr-12); responds to mental commands; as a full-round action, see from its perspective using its Spot modifier.
  - **Dust Jackal (DC 15)**: Identical to [small dog](../monsters/monsters-displacers-dol.md#dog-cr-13).
  - **Golden Camel (DC 15)**: Requires `10 cu. ft.` of soil; persists `10 minutes per class level`; identical to [camel](../monsters/monsters-bur-cameld.md#camel-cr-1) equipped with saddle, tack, and harness; responds only to mental commands.
  - **Mirage Hound (DC 15)**: Identical to [small dog](../monsters/monsters-displacers-dol.md#dog-cr-13); attacks only if it can remain within 20 feet of creator.
  - **Sand Scorpion (DC 20)**: Requires `1 cu. ft.` of soil; identical to [Tiny monstrous scorpion](../monsters/monsters-monstrousscorpionl-monstrousspiders.md#monstrous-scorpion-tiny-cr-14); responds to mental commands.
  - **Sun Steed (DC 15)**: Requires `10 cu. ft.` of soil; identical to [light warhorse](../monsters/monsters-warforgedscou-was.md#warhorse-light-cr-1) equipped with saddle, tack, and harness.

### Improved Dust Magic (Ex)
- At 5th level, `3/day` (`4/day` at 7th, `5/day` at 9th shared with greater dust magic) when casting an arcane spell in waste terrain, may apply Empower, Enlarge, Extend, Silence, or Still Spell without using a higher-level spell slot (prepared casters decide on the fly; [spontaneous casters increase casting time](../../mechanics/spontaneous-casting.md#4-spontaneous-metamagic-spells)). Does not stack with the metamagic feat of the same name.

### Desert Slumber (Ex)
- At 7th level and higher, `1/day` while lying in waste soil deep and wide enough to cover all but the face, regrows severed body members, mends broken bones, and restores ruined organs as *regenerate*.

### Greater Dust Magic (Ex)
- At 9th level, `5/day` (shared pool with improved dust magic) when casting arcane spells in waste terrain, may apply Maximize or Widen Spell without using a higher-level spell slot (spontaneous casting time rule applies). Does not stack with the same metamagic feat, but may combine with a different metamagic feat or improved dust magic.

### Desert Shroud (Ex)
- At 10th level, if deceased remains lie completely covered in waste soil (based on size when restored) for `10 minutes` within `100 years` of death, restored to life as *resurrection*.
