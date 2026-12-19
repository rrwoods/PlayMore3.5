# Combat Trapsmith

- **Source**: *Complete Scoundrel*, pp. 34–37; *Complete Scoundrel Errata*, p. 1
- **Hit Die**: d6
- **Skill Points**: 6 + Int modifier per level
- **Class Skills**: Appraise (Int), Balance (Dex), Climb (Str), Concentration (Con), Craft (Int), Disable Device (Int), Escape Artist (Dex), Hide (Dex), Jump (Str), Knowledge (architecture and engineering) (Int), Listen (Wis), Move Silently (Dex), Open Lock (Dex), Profession (Wis), Search (Int), Spot (Wis), Tumble (Dex), Use Rope (Dex)
- **Weapon and Armor Proficiency**: None gained

## Requirements (p. 34)
- **Skills**: Craft (trapmaking) 8 ranks, Disable Device 6 ranks, Search 6 ranks
- **Special**: Trapfinding

## Class Progression (Table 2–5, p. 34)

| Level | BAB | Fort | Ref | Will | Special | Combat Traps Known |
| :---: | :---: | :---: | :---: | :---: | :--- | :---: |
| 1st | +0 | +2 | +2 | +0 | Combat trapping, trap sense +1 | 2 |
| 2nd | +1 | +3 | +3 | +0 | Skill Focus (Craft \[trapmaking\]) | 3 |
| 3rd | +2 | +3 | +3 | +1 | Trap sense +2 | 4 |
| 4th | +3 | +4 | +4 | +1 | Improvised materials | 5 |
| 5th | +3 | +4 | +4 | +1 | Expert trapsetter, trap sense +3 | 6 |

## Class Features
### Combat Trapping (Ex)
- Learn 2 traps from Table 2–6 at 1st level, plus 1 per level thereafter (max 6). When gaining a new level in this class, you may replace one previously learned trap with a new trap.
- **Placement & Trigger**: Requires solid ground (not walls, ceilings, air, or water); place in any square adjacent to you. Triggered by any Tiny or larger creature entering the trapped square (flying or incorporeal creatures do not trigger). Functions once; lasts 1 hour or until triggered.
- **Crafting**: Full-round action (provokes AoOs) with a Craft (trapmaking) check against the trap's DC. Failure wastes the action and materials. Requires a combat trapsmith's kit (100 gp, 10 lb., components for 10 traps); traps cannot be cannibalized or recovered if untriggered. A character need not be a spellcaster or have an alchemical kit to use Craft (alchemy) to create combat traps.
- **Detection, Disabling, & DCs**:
  - Save DC (when allowed): `10 + combat trapsmith level + Int modifier`.
  - Search, Disable Device, or Spot DC (Spot works even without trapfinding): `20 + combat trapsmith level + Int modifier`. You automatically find and disable your own combat traps.
  - All combat traps produce extraordinary effects (unaffected by *dispel magic* or spell resistance). Unless otherwise noted, ongoing effects last for rounds equal to your combat trapsmith level; multiple effects from the same kind of trap do not stack (use longer duration).

#### Table 2–6: Combat Traps

| Trap Name (Craft DC) | Prerequisites | Effect |
| :--- | :--- | :--- |
| Befuddler (15) | — | –2 penalty on Concentration, Int-, Wis-, Cha-based checks |
| Enfeebler (15) | Craft (alchemy) 1 rank | Fatigues target |
| Entangler (17) | Class level 2nd | Entangles target |
| Equalizer (17) | Class level 2nd | Target falls prone |
| Flashbang (19) | Craft (alchemy) 3 ranks, class level 3rd | Blinds and deafens target |
| Footspiker (15) | — | Halves target's speed |
| Glitterburst (15) | Craft (alchemy) 1 rank | Makes invisible target visible |
| Scorcher (15) | Craft (alchemy) 1 rank | Deals 2d6 fire damage |
| Scorcher, great (23) | Craft (alchemy) 5 ranks, class level 5th | Deals 5d6 fire damage in larger area |
| Sleeper (21) | Craft (alchemy) 4 ranks, class level 4th | Target falls asleep |
| Spiderweb (19) | Craft (alchemy) 3 ranks, class level 3rd | *Web* fills small area |
| Stinkburst (21) | Craft (alchemy) 4 ranks, class level 4th | *Stinking cloud* fills trapped square |

- **Combat Trap Descriptions (p. 34)**:
  - **Befuddler**: `–2` penalty on Concentration checks and Int-, Wis-, and Cha-based ability and skill checks (Will negates).
  - **Enfeebler**: Target is fatigued (Fortitude negates).
  - **Entangler**: Holds target as a tanglefoot bag (Reflex negates; or DC 20 Str or Escape Artist check as a full-round action to break free).
  - **Equalizer**: First creature entering the trapped square falls prone (Reflex negates).
  - **Flashbang**: Creatures in the trapped square or any adjacent square are blinded and deafened (Fortitude lessens to dazzled).
  - **Footspiker**: Fills the square with [caltrops](../items/mundane/items-barr-candlem.md#caltrops).
  - **Glitterburst**: Target in the trapped square takes a `–20` penalty on Hide checks and, if invisible, is visibly outlined for the duration (no save).
  - **Scorcher**: Deals `2d6` fire damage to each creature in the trapped square (Reflex half).
  - **Scorcher, Great**: Deals `5d6` fire damage to each creature in the trapped square and all adjacent squares (Reflex half).
  - **Sleeper**: Target falls asleep (Fortitude lessens to fatigued).
  - **Spiderweb**: Duplicates *web*, filling only the trapped square and all adjacent squares.
  - **Stinkburst**: Duplicates *stinking cloud* in the trapped square only (Fortitude negates; new save each round remaining in the cloud).

### Trap Sense (Ex)
- **1st level**: (`+1`) 3rd (`+2`), and 5th (`+3`), functions as the [barbarian ability](../classes/rogue.md#trap-sense-ex). If you already have trap sense, this class feature stacks for the purpose of determining the total bonus.

### Skill Focus
- **2nd level**: Gain Skill Focus (Craft \[trapmaking\]) as a bonus feat (or any feat for which you meet the prerequisites if you already have it).

### Improvised Materials (Ex)
- **4th level**: Craft combat traps from raw materials at hand without a combat trapsmith's kit by increasing the Craft (trapmaking) DC by `+5`.

### Expert Trapsetter (Ex)
- **5th level**: Set a combat trap as a standard action without provoking attacks of opportunity.
