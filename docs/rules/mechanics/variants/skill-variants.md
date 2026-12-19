# Alternative Skill Systems

- **Source**: *Unearthed Arcana*, pp. 79–86

## 1. Maximum Ranks, Limited Choices (pp. 79–80)

Each skill is either a **known skill** (treated as having the maximum ranks allowable) or an **unknown skill** (0 ranks).

### Learning Skills

- At 1st level, choose a number of known skills equal to the skill points gained at each new level for the starting class plus Intelligence modifier (minimum 1 known skill). Humans add `+1` known skill.
- Note whether each known skill is a **class skill** or **cross-class skill** based on the starting class.
- For classes or monster types not in Table 3-1, assign known skills equal to skill points gained per level/HD plus Intelligence modifier.

#### Table 3-1: Skills by Class (p. 80)

| Class | Number of Skills Known (min 1) |
| :--- | :--- |
| Barbarian | `4 + Int modifier` |
| Bard | `6 + Int modifier` |
| Cleric | `2 + Int modifier` |
| Druid | `4 + Int modifier` |
| Fighter | `2 + Int modifier` |
| Monk | `4 + Int modifier` |
| Paladin | `2 + Int modifier` |
| Ranger | `6 + Int modifier` |
| Rogue | `8 + Int modifier` |
| Sorcerer | `2 + Int modifier` |
| Wizard | `2 + Int modifier` |

### Skill Modifiers and Ranks

- **Class skill modifier**: `character level + 3` (also counts as `character level + 3` ranks for prerequisites).
- **Cross-class skill modifier**: `floor((character level + 3) / 2)` (also counts as `floor((character level + 3) / 2)` ranks for prerequisites).
- Add all other normal modifiers (ability modifiers, racial bonuses, synergy, masterwork tools, etc.).
- **Speak Language**: If chosen as a known class skill, learn 4 new languages at 1st level and 1 per level thereafter. If chosen as a known cross-class skill, learn 2 new languages at 1st level and 1 at each odd-numbered level thereafter.

### Multiclass Characters

Perform both steps each time you gain 1st level in a new class:
1. **Promote cross-class skills**: If any of the new class's class skills are already known as cross-class skills, designate one such skill as a class skill (modifier immediately increases). Each subsequent level gained in the new class lets you convert one more such known cross-class skill to a class skill.
2. **Add new skills**: Compare the new class's base 1st-level skills known to the highest base 1st-level skills known among your existing classes:
   - Equal or lower: Add 1 skill from the new class's list as a known class skill.
   - 1 to 4 higher: Add 2 skills from the new class's list as known class skills.
   - 5 or more higher: Add 3 skills from the new class's list as known class skills.

### Learning New Skills Without Multiclassing

- Increasing your Intelligence modifier grants 1 additional known skill (class or cross-class) from any of your existing classes' class skill lists.
- Alternatively, select the [**Skill Knowledge**](../../content/feats/feats-shriv-skyr.md#skill-knowledge) feat.

## 2. Level-Based Skills (p. 81)

- **Skill Ranks**: Characters do not acquire skill ranks or track skill points.
- **Known Skills**: Includes all class skills from all of the character's classes.

- **Class skill check**: `1d20 + character level + modifiers`
- **Cross-class skill check**: `1d20 + modifiers`
- **Speak Language**: Characters with Speak Language as a class skill learn 4 new languages at 1st level and 1 per level thereafter. Characters without it as a class skill cannot learn new languages without taking **Skill Knowledge** and designating Speak Language as a class skill.
- **Multiclassing**: Combine the class skill lists of all classes; all skills on any of those lists are class skills.

## 3. Complex Skill Checks (pp. 81–86)

- **Core Mechanic**: Achieve a specified number of successful checks at a given DC before accumulating a maximum number of failed checks (default: 3 failures).
- **Duration per Roll**: Each die roll represents at least 1 round of effort (or longer, per the skill or task).
- **Scope**: Ability checks can also be complex; opposed checks rarely use complex checks.

- **Cumulative failure penalty**: At DM option, each failed roll can impose a penalty (e.g., `-2`) on subsequent rolls in the same complex check.
- **Interrupting**: Most complex checks can be interrupted without penalty, though the DM may rule an interruption counts as 1 failed roll or fails the entire check.
- **Aid Another**: Helpers must roll Aid Another for each individual roll in the complex check.
- **Taking 10 and Taking 20**: You can Take 10 on rolls in a complex check when you could normally Take 10. You cannot Take 20 on a complex check.

### Table 3-2: Example Complex Skill Checks

| Successes Required | Complexity | Example |
| :--- | :--- | :--- |
| 2 or 3 | Slight | Training a riding horse (Handle Animal); making a crossbow (Craft \[weaponsmithing\]) |
| 4 to 6 | Ordinary | Bypassing a fiendish trap |
| 7 to 9 | Good | Picking an amazing lock (Open Lock) |
| 10 or more | Amazing | — |

### Complex Skill Use by Skill

- **Not suitable for complex checks** (use multiple simple checks instead): Balance, Climb, Jump, Listen, Profession, Spot, Use Rope.
- **Rarely complex (DM discretion for special cases)**: Appraise (relics/localized value), Concentration (mental barriers), Disguise (extended social infiltration), Escape Artist (long narrow passages), Forgery (multi-stage verification), Heal (virulent disease/poison), Hide/Move Silently (extended urban infiltration), Perform (powerful magic instruments), Ride (lengthy show/race, 1 roll/round), Search (sequential hidden items), Sleight of Hand (lengthy show, 1 roll/15 minutes), Spellcraft (complicated magical effects), Survival (long-term survival in extreme terrain), Tumble (lengthy routine), Use Magic Device (first-time activation of complex multi-function item).
- **Social skills (Bluff, Diplomacy, Intimidate, Sense Motive)**: May resolve extended multi-party social encounters as a single complex check (e.g., DC 30, 5 successes before 3 failures, `-2` cumulative penalty per failure).
- **Gather Information**: Each roll represents 2 hours per lead; successes required equals the number of leads pursued.
- **Craft** (p. 82): Each roll represents 1 day (item value `<= 1 gp`) or 1 week (`> 1 gp`). 3 failures ruin one-third of raw materials. Successes required by Craft DC: `<= 9` = 1; `10–14` = 3; `15–19` = 5; `20–24` = 7; `>= 25` = 10.
- **Decipher Script** (p. 82): 1 success per 10 pages of manuscript before 3 failures (DC 20 simple, 25 standard, 30+ intricate/old).
- **Disable Device** (p. 83): Traps requiring complex checks adjust cost and CR:
  - 3–6 successes: `+250 gp`, CR `+0`
  - 7+ successes: `+250 gp` per additional success, CR `+1`
  - 3 failures allowed: `+0 gp`, CR `+0`
  - 2 failures allowed: `+500 gp`, CR `+1`
  - 1 failure allowed: `+1,500 gp`, CR `+1`
- **Handle Animal** (p. 83): Training for a general purpose uses a complex check (1 roll/week; 3 failures ruin training):
  - Combat Riding: 6 weeks, DC 20, 6 successes
  - Fighting: 3 weeks, DC 20, 3 successes
  - Guarding: 4 weeks, DC 20, 4 successes
  - Heavy Labor: 2 weeks, DC 15, 2 successes
  - Hunting: 6 weeks, DC 20, 6 successes
  - Performance: 4 weeks, DC 15, 4 successes
  - Riding: 3 weeks, DC 15, 3 successes
- **Open Lock** (p. 84): Each *knock* spell counts as 6 successes toward a complex lock.
  - Very Simple: DC 20, 2 successes (25 gp) or 3 successes (30 gp)
  - Average: DC 25, 4 successes (50 gp), 5 successes (60 gp), or 6 successes (70 gp)
  - Good: DC 30, 7 successes (100 gp), 8 successes (120 gp), or 9 successes (140 gp)
  - Amazing: DC 40, 10 successes (200 gp)
- **Swim** (p. 85): Extended swimming complex check:
  - Calm Water: 2 successes, 1 hour per success, DC 12
  - Rough Water: 4 successes, 30 minutes per success, DC 18
  - Stormy Water: 8 successes, 10 minutes per success, DC 25
