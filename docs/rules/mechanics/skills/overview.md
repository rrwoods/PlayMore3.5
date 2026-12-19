# Skills: Overview and Core Mechanics

## 1. Skill Checks and Resolution
- **Primary Source**: *Rules Compendium*, pp. 29–30; *Player's Handbook*, pp. 61–64
- **Skill Check Formula**:
  $$\text{Check Result} = 1\text{d}20 + \text{Skill Modifier}$$
  $$\text{Skill Modifier} = \text{Skill Ranks} + \text{Key Ability Modifier} + \text{Miscellaneous Modifiers}$$
- **Miscellaneous Modifiers**: Include racial bonuses, armor check penalties, feat bonuses, and synergy bonuses.
- **Natural Rolls** (*Rules Compendium*, p. 29): A natural 20 is not an automatic success; a natural 1 is not an automatic failure.
- **Opposed Checks**:
  - Two or more creatures compare check results; highest result succeeds.
  - **Ties** (*Rules Compendium*, p. 30): Broken by the contestant with the higher skill modifier. If still tied, re-roll.
- **Untrained Skill Checks** (*Rules Compendium*, p. 30): Allowed for skills without the Trained Only restriction (`0` ranks, plus ability and other modifiers). Trained Only skills cannot be attempted untrained.
- **Conditional Modifiers** (*Rules Compendium*, p. 29):
  - Favorable conditions: `+2` circumstance bonus to skill modifier (or `–2` to DC).
  - Unfavorable conditions: `–2` circumstance penalty to skill modifier (or `+2` to DC).
  - Multiple conditions stack; extreme circumstances can cause larger modifiers.
- **Retries (Trying Again)** (*Rules Compendium*, p. 29):
  - Permitted indefinitely if a failed attempt carries no penalty or irreversible state change.
  - Prohibited or restricted if failure incurs damage, triggers traps, alters attitudes, or expends resources.
- **Degrees of Success or Failure** (*Rules Compendium*, p. 29):
  - Failing by 5 or more triggers additional risks on skills with failure consequences: Balance (fall), Climb (fall), Craft (ruin materials), Disable Device (trigger device), Spot (false info reading lips), Swim (go underwater), and Use Rope (grappling hook slips).

---

## 2. Skill Acquisition and Advancement
- **Primary Source**: *Player's Handbook*, pp. 61–63
- **1st-Level Skill Points**:
  $$\text{Points}_{\text{1st}} = (\text{Base Class Points} + \text{INT mod}) \times 4 + (\text{Human Bonus: } 4)$$
  - Minimum total gained at 1st level is 4 points.
- **Higher-Level Skill Points**:
  $$\text{Points}_{\text{Level}} = \text{Base Class Points} + \text{INT mod} + (\text{Human Bonus: } 1)$$
  - Minimum total gained per level advancement is 1 point, regardless of Intelligence penalties.
- **Intelligence Tracking**: Calculated using permanent Intelligence score (including inherent bonuses and drain); temporary enhancements and damage do not modify skill points gained.
- **Spending Points and Rank Caps**:
  - **Class Skills**: 1 skill point buys 1 rank.
    $$\text{Max Class Rank} = \text{Character Level} + 3$$
  - **Cross-Class Skills**: 1 skill point buys $1/2$ rank.
    $$\text{Max Cross-Class Rank} = \frac{\text{Character Level} + 3}{2} \quad (\text{exact half; not rounded})$$
  - **Multiclass Max Ranks**: If a skill is a class skill for *any* class a character possesses, the rank cap uses the class skill formula ($\text{Character Level} + 3$), but buying ranks costs 1 point per $1/2$ rank if not on the class list advancing at that level.
  - **Maxing Out**: Investing 1 point per level maintains a maxed-out skill.
  - **Unspent Points**: Skill points cannot be saved across levels; all points must be spent when advancing.

---

## 3. Checks Without Rolls and Cooperative Checks
- **Primary Source**: *Rules Compendium*, pp. 10, 31; *Player's Handbook*, p. 65
- **Taking 10** (*Rules Compendium*, p. 31): Available when not threatened or distracted. Check result equals `10 + Skill Modifier`.
- **Taking 20** (*Rules Compendium*, p. 31): Available when you have plenty of time (`20×` normal action time; 2 minutes for a 1-round/full-round/standard-action check), face no threats or distractions, and the skill carries no penalties for failure. Check result equals `20 + Skill Modifier`.
- **Aid Another** (*Rules Compendium*, p. 10):
  - Takes the same amount of time as the skill check normally requires; cannot take 10 or 20. Helper must be capable of achieving the task alone.
  - Check against `DC 10` grants a `+2` circumstance bonus to the ally's check. Multiple helpers' bonuses stack (DM may limit count). Provokes AoOs if the aided act provokes.
  - **Expert Assistance**: With 5+ ranks in the aided skill, the circumstance bonus scales to `floor(check result / 10) + 1` (`10–19` = `+2`, `20–29` = `+3`, `30–39` = `+4`, etc.). At DM's option, a helper with `BAB +5` or higher using aid another in combat grants the same scaling bonus to an ally's attack roll or AC.
- **Combining Effort (Individual Events)** (*Rules Compendium*, p. 31):
  - With 5+ ranks in a skill while engaged in a task using that skill, take a `–4` penalty on your check to grant a `+2` circumstance bonus on allies' checks using the same skill for the same task; with 15+ ranks, take a `–10` penalty for a `+5` circumstance bonus. Allies must be within 30 ft., and you must be able to see and hear each other. Applicable skills: Balance, Bluff, Climb, Craft, Diplomacy, Escape Artist, Handle Animal, Hide, Move Silently, Ride, Search, Survival, Swim (others at DM discretion).
- **Skill Synergy Aid** (*Complete Adventurer*, p. 96):
  - With 5+ ranks in a skill that grants a synergy bonus to another skill, roll a check with the prerequisite skill to aid an ally's check with the target skill (using standard aid another rules; helper must still be capable of attempting the task independently).

---

## 4. Skill Synergy
- **Primary Source**: *Rules Compendium*, p. 31; *Player's Handbook*, p. 66
- **Synergy Rule**: Having 5 or more ranks in a prerequisite skill grants a $+2$ synergy bonus on checks with related skills or abilities.
- **Synergy Pairings (Table 4–5)**:
  | Prerequisite (5+ Ranks) | Synergistic Check Granted (+2 Bonus) |
  | :--- | :--- |
  | Bluff | Diplomacy checks |
  | Bluff | Disguise checks (to act in character) |
  | Bluff | Intimidate checks |
  | Bluff | Sleight of Hand checks |
  | Craft | Related Appraise checks |
  | Decipher Script | Use Magic Device checks involving scrolls |
  | Escape Artist | Use Rope checks involving bindings |
  | Handle Animal | Ride checks |
  | Handle Animal | Wild empathy checks (class feature) |
  | Jump | Tumble checks |
  | Knowledge (arcana) | Spellcraft checks |
  | Knowledge (arch & eng) | Search checks (secret doors and compartments) |
  | Knowledge (dungeoneering) | Survival checks (underground) |
  | Knowledge (geography) | Survival checks (avoid hazards / getting lost) |
  | Knowledge (history) | Bardic knowledge checks (class feature) |
  | Knowledge (local) | Gather Information checks |
  | Knowledge (nature) | Survival checks (aboveground natural) |
  | Knowledge (nobility & royalty) | Diplomacy checks |
  | Knowledge (religion) | Turn or rebuke undead checks (class feature) |
  | Knowledge (the planes) | Survival checks (other planes) |
  | Search | Survival checks (following tracks) |
  | Sense Motive | Diplomacy checks |
  | Spellcraft | Use Magic Device checks involving scrolls |
  | Survival | Knowledge (nature) checks |
  | Tumble | Balance checks |
  | Tumble | Jump checks |
  | Use Magic Device | Spellcraft checks to decipher scroll spells |
  | Use Rope | Climb checks involving ropes |
  | Use Rope | Escape Artist checks involving ropes |
- **Psionic Skill Synergies (Table 3–2)** (*Expanded Psionics Handbook*, p. 35):
  - 5+ ranks in **Autohypnosis** → +2 on **Knowledge (psionics)**.
  - 5+ ranks in **Concentration** → +2 on **Autohypnosis**.
  - 5+ ranks in **Knowledge (psionics)** → +2 on **Psicraft**.
  - 5+ ranks in **Psicraft** → +2 on **Use Psionic Device** (power stones).
  - 5+ ranks in **Use Psionic Device** → +2 on **Psicraft** (addressing power stones).

---

## 5. General Epic Skill Rules
- **Sources**: *Epic Level Handbook*, pp. 37–38, 43, 45; *D&D v.3.5 Accessory Update*, p. 15
- **Exceptional Nature** (*ELHB*, p. 37): All skill uses are extraordinary abilities (unless noted otherwise) and function normally within antimagic fields.
- **Max Ranks** (*ELHB*, p. 37): `Character level + 3` for class skills; half that for cross-class skills.
- **Combining Skill Attempts** (*ELHB*, p. 38): When multiple characters attempt the same skill simultaneously for the same purpose, their efforts may overlap.
- **Optional Rule: Cooperation** (*ELHB*, p. 38): Increase the Aid Another circumstance bonus by `+1` for every `10` points of the helper's check above `10` (`floor(helper's check / 10) + 1`: `10–19` = `+2`, `20–29` = `+3`, `30–39` = `+4`, etc.).
- **Skill Synergy Scaling** (*ELHB*, p. 38): Synergy bonuses (`+2` at `5` ranks) increase by `+2` for every additional `20` ranks in the granting skill (`+4` at `25` ranks, `+6` at `45` ranks, etc.).
- **Scry / Remote View (3.0e → Caster Level Check)** (*ELHB*, pp. 43, 45; *D&D v.3.5 Accessory Update*, p. 15): Replaced by **Caster Level checks** (requires *scrying* on class spell list; bonuses to *scrying* caster level apply): **Learn Scryer** (`DC 30` CL check to learn scryer's identity), **Return Scrying** (`DC 50` CL check to look back through sensor as *scrying*), **Break Scrying** (opposed CL check, requires CL `21st+`, ends scrying and bars scryer from targeting you with Divination (Scrying) for `Int modifier` hours, min 1).

---

## 6. Ability Checks
- **Primary Source**: *Rules Compendium*, pp. 30–31; *Player's Handbook*, p. 66
- **Formula**: $1\text{d}20 + \text{Ability Modifier}$ (neither take 10 nor take 20 applies to caster level checks; normal take 10/take 20 rules apply to ability checks).
- **Application**: Used when an action tests a raw physical or mental attribute without an applicable skill (single check, one ability check granting a `+2` modifier to another, or multipart checks).
- **Straight Contests**: Straight tests of capability without luck (e.g., pure weight or arm wrestling between known scores) are won by the higher score without a roll.

---

## 7. Removed and Superseded 3.0e Skills
- **Rules Oversight** (`oversight:3e-skill-conversion`): Un-updated D&D 3.0e classes, prestige classes, and prerequisites reference skills that were removed, renamed, or merged in D&D 3.5e without receiving individual sourcebook errata.
- **Human-Approved Correction**: Apply the following default 3.0e → 3.5e skill conversion table whenever an un-updated 3.0e entry references a removed or superseded skill:

  | 3.0e Skill | 3.5e Counterpart | Application Notes |
  | :--- | :--- | :--- |
  | **Alchemy** | **Craft (alchemy)** | Direct replacement in skill lists, prerequisites, and checks (requires spellcasting ability per *PHB*, p. 70). |
  | **Animal Empathy** | **Handle Animal** | Use **Handle Animal** in class skill lists and skill-rank prerequisites (drop duplicate if **Handle Animal** is already listed); use the **Wild Empathy** class feature where a feature references Animal Empathy mechanics. |
  | **Innuendo** | **Bluff** | Replace with **Bluff** (and/or **Sense Motive** where an ability specifically reads hidden messages). |
  | **Intuit Direction** | **Survival** | Replace with **Survival** (or drop if a 3.5e update removed it from a non-wilderness class). |
  | **Pick Pocket** | **Sleight of Hand** | Direct replacement. |
  | **Read Lips** | **Spot** | Direct replacement. |
  | **Rope Use** | **Use Rope** | Direct replacement. |
  | **Scry** | **Removed** | Drop from class skill lists; replace Scry skill mechanics with **Caster Level checks** (see Section 5); in prerequisites, drop or substitute **Concentration** only where a specific 3.5e update or local table ruling specifies it. |
  | **Wilderness Lore** | **Survival** | Direct replacement. |
