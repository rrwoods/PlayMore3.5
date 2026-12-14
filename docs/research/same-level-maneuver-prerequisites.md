# Research: Same-Level Maneuver Prerequisites in D&D 3.5e

## Summary

1. **Primary-source text (*Tome of Battle*)**: *Tome of Battle* has **no explicit clause** stating whether a maneuver learned at level $L$ can satisfy the prerequisite of another maneuver learned at the same level $L$. However, it states that you must meet a maneuver's prerequisite *to learn it* (*ToB*, pp. 9, 15, 21, 44), and **3 of the 4** 1st-level Tiger Claw maneuvers/stances (*Sudden Leap*, *Blood in the Water*, *Hunter's Sense*) require `"One Tiger Claw maneuver"`, leaving only *Wolf Fang Strike* with no prerequisite (*ToB*, pp. 86, 88–90).
2. **Core 3.5e precedent (*Player's Handbook*) & Errata/FAQ**: *PHB* p. 87 explicitly permits same-level prerequisite fulfillment for feats (*"A character can gain a feat at the same level at which he or she gains the prerequisite"*). No official *Tome of Battle* errata or FAQ alters or restricts this for maneuvers.
3. **Community consensus**: Standard D&D 3.5e community consensus (GiantITP, StackExchange, character optimization handbooks) treats 1st-level / same-level selection sequentially or as a pool where a prerequisite-free maneuver (such as *Wolf Fang Strike*) satisfies `"One Tiger Claw maneuver"` for another maneuver selected at the same level (such as *Sudden Leap*).
4. **PlayMore35 repo alignment**: Both [0017-level-snapshots-and-item-dependent-prerequisites.md](file:///c:/Users/rickr/programming-projects/PlayMore35/docs/adr/0017-level-snapshots-and-item-dependent-prerequisites.md) and [0018-unified-progression-choice-validation.md](file:///c:/Users/rickr/programming-projects/PlayMore35/docs/adr/0018-unified-progression-choice-validation.md) explicitly establish **intra-level co-visibility** for both `Feat` and `Subsystem` choices. Currently, `CharacterSession.ValidateProgressionChoice` / `SubsystemEngine.ValidateChoice` excludes all slots sharing the same `GrantSlot` (e.g., `Class("Warblade", 1)`), which causes same-class same-level maneuvers like *Wolf Fang Strike* to be hidden when validating *Sudden Leap*.

---

## 1. Primary Sources (`rules-md/`)

### *Tome of Battle: The Book of Nine Swords*

- **Class Maneuver Learning** (*ToB*, pp. 9, 15, 21; `Tome of Battle\Chapter 1 - Disciples of the Sword.md`):
  > "You must meet a maneuver's prerequisite to learn it. See Table 3–1, page 39, to determine the highest-level maneuvers you can learn."
- **Prerequisite Rule** (*ToB*, p. 44; `Tome of Battle\Chapter 3 - Blade Magic.md`):
  > "In addition to meeting the class and level requirements before you can learn a maneuver, you must meet a certain set of requirements to be able to choose that maneuver as one you know. Stances are considered maneuvers for the purpose of meeting a prerequisite to learn a new maneuver. You can't learn a maneuver unless you gain a level in a martial adept class, a level in a prestige class that grants maneuvers known, or you take the Martial Study feat. Maneuvers Known: Some of the more powerful maneuvers require you to learn one or more other maneuvers in the same discipline before they can be selected."
- **Stances Counting as Maneuvers** (*ToB*, p. 43; `Tome of Battle\Chapter 3 - Blade Magic.md`):
  > "Stances are considered maneuvers for the purpose of fulfilling prerequisites for learning higher-level maneuvers, or qualifying for prestige classes or feats. For example, if a Stone Dragon maneuver requires you to know one Stone Dragon maneuver, and you know the stonefoot stance (a 1st-level Stone Dragon stance), you qualify to take the higher-level maneuver."
- **1st-Level Tiger Claw Powers** (*ToB*, pp. 86, 88–90; `Tome of Battle\Chapter 4 - Maneuvers and Stances.md`):
  - **Wolf Fang Strike** (p. 90, Swordsage 1 / Warblade 1): **No prerequisite**.
  - **Sudden Leap** (p. 89, Swordsage 1 / Warblade 1): **`Prerequisite: One Tiger Claw maneuver`**.
  - **Blood in the Water** (p. 86, Swordsage 1 / Warblade 1): **`Prerequisite: One Tiger Claw maneuver`**.
  - **Hunter's Sense** (p. 88, Swordsage 1 / Warblade 1): **`Prerequisite: One Tiger Claw maneuver`**.
- **Sample Characters** (*ToB*, Ch. 1, 5, 6, 8):
  - None of the sample statblocks demonstrate a 1st-level build taking *Wolf Fang Strike* + *Sudden Leap* (e.g., the 5th-level sample Warblade knows 2nd-level *rabid wolf strike* and 1st-level *sudden leap*, which could have been acquired at different levels).

### *Player's Handbook* (Core 3.5e Precedent)

- **Same-Level Prerequisite Fulfillment for Feats** (*PHB*, p. 87; `Player's Handbook\Chapter 5 - Feats.md`):
  > "Your character must have the indicated ability score, class feature, feat, skill, base attack bonus, or other quality designated in order to select or use that feat. A character can gain a feat at the same level at which he or she gains the prerequisite. For example, at 3rd level, Krusk, the half-orc barbarian, could spend 1 skill point on the Ride skill (gaining his first rank in Ride) and select the Mounted Combat feat at the same time."

---

## 2. Official Errata / FAQ & Community Consensus

- **Official Errata / FAQ**: Wizards of the Coast never published an official *Tome of Battle* errata or FAQ entry altering maneuver prerequisite timing.
- **Community Consensus** (Giant in the Playground, StackExchange):
  - A character gaining multiple maneuvers at 1st level (or at any level-up) selects them sequentially within that level: picking *Wolf Fang Strike* (no prerequisite) first satisfies `"One Tiger Claw maneuver"`, allowing *Sudden Leap*, *Blood in the Water*, or *Hunter's Sense* to be selected with another 1st-level slot at the same level.
  - Prerequisites are checked only at the moment a maneuver is learned; if a prerequisite maneuver is later swapped out (e.g., at Warblade 4), the dependent maneuver remains known and usable.

---

## 3. PlayMore35 Architecture & Current Behavior

- **Documented Design Intent**:
  - [docs/adr/0017-level-snapshots-and-item-dependent-prerequisites.md](file:///c:/Users/rickr/programming-projects/PlayMore35/docs/adr/0017-level-snapshots-and-item-dependent-prerequisites.md): Establishes **intra-level co-visibility** at acquisition level $L$ (rejecting sequential slot order dependencies at the same level).
  - [docs/adr/0018-unified-progression-choice-validation.md](file:///c:/Users/rickr/programming-projects/PlayMore35/docs/adr/0018-unified-progression-choice-validation.md): Explicitly applies intra-level co-visibility to both `ProgressionChoiceDomain.Feat` and `ProgressionChoiceDomain.Subsystem`.
  - [docs/rules/subsystems/maneuvers.md](file:///c:/Users/rickr/programming-projects/PlayMore35/docs/rules/subsystems/maneuvers.md): Documents stance-as-maneuver and initiator-level formulas, but currently has no explicit entry on same-level maneuver prerequisites.
- **Why the UI currently blocks *Sudden Leap***:
  - In `CharacterSession.ValidateProgressionChoice` (`PlayMore35/Global/CharacterSession.cs`) and `SubsystemEngine.ValidateChoice` (`PlayMore35/Subsystems/SubsystemEngine.cs`), validation excludes all entries sharing the same `GrantSlot` (`ProgressionSlotKey.Class("Warblade", 1)`). Because *Wolf Fang Strike* and *Sudden Leap* are both in `Warblade 1` slots, *Wolf Fang Strike* is excluded when validating *Sudden Leap* in the picker, even though sheet-level `SubsystemEngine.Validate()` counts it.
