# Monster Reference Schema

Monsters in `docs/rules/content/monsters/` (grouped or per-monster files under the 300-line ceiling) follow a structured 3.5e statblock format. Omit any line or widget that does not apply to the creature, and omit narrative flavor/ecology (`Environment`, `Organization`, `Treasure`):

- **Self-contained variants**: Expand shared family qualities and `Same as <base>` blocks inline into every individual monster entry (adjusting explicitly parameterized values such as CL), rather than using `Shared ... Qualities`, `Variant of`, or cross-entry deferrals. Type-based and subtype-based traits remain links to `docs/rules/mechanics/creature-types.md` and `docs/rules/mechanics/creature-subtypes.md`.

```markdown
### <Name> (CR <CR>)
- **Source**: *<Sourcebook>*, p. <Page>
- <Gender/Race/Class, if applicable>
- <Alignment> <Size> <Type> (<Subtypes>)
- **Active Effects** *<spell/effect>* (CL <N>th)
- **Init** <+N>; **Senses** <darkvision N ft., low-light vision, scent, etc.>
- **Languages** <Languages>

---

- **AC** <Total>, touch <Touch>, flat-footed <FF> (<+x size, +x armor, +x Dex, +x shield, +x deflection, +x natural>)
- **Miss Chance** <N>%
- **hp** <HP> (<HD> HD), fast healing <N>, regeneration <N>; **DR** <N>/<bypass>
- **Resist** <energy> <N>; **SR** <N>
- **Immune** <immunities>
- **Fort** <+N>, **Ref** <+N>, **Will** <+N>

---

- **Speed** <N> ft., <fly/swim/climb/burrow> <N> ft.
- **Melee** <weapon> <+atk> (<damage>; <non-20 crit range>; <non-x2 crit multiplier>) and <secondary>
- **Ranged** <weapon> <+atk> (<damage>; <non-20 crit range>; <non-x2 crit multiplier>)
- **Full Attack** <mixed melee and ranged routine (optional: use ONLY when a full attack explicitly mixes melee and ranged attacks in one routine; otherwise split into **Melee** and **Ranged**)>
- **Space** <N> ft.; **Reach** <N> ft.
- **Base Atk** <+N>; **Grapple** <+N>
- **Atk Options** <combat feats/options, e.g. Power Attack>
- **Special Actions** <actions, e.g. breath weapon, turn undead>
- **Combat Gear** <consumables/charged combat items>
- <Insert applicable Subsystem Widgets here>

---

- **Abilities** Str <N>, Dex <N>, Con <N>, Int <N>, Wis <N>, Cha <N>
- **SQ** <special qualities>
- **Feats** <BonusB, Normal>
- **Skills** <Skill +N, ...>
- **Skill Tricks** <skill tricks>
- **Possessions** <non-combat gear>
- **Spellbook** spells prepared plus 0—all; 1st—*<spell>*; 2nd—*<spell>*

---

- **<Special Ability> (<Na | Ex | Su | Sp | Ps>)**: <Operative mechanical rules.>

---

- **Tactics** <Combat tactics summary (optional).>
- **Advancement** <HD/size progression or "By character class">
- **Level Adjustment** <+N or "—">
```

When a monster involves a rules dysfunction or oversight, append the two-part remediation fields directly beneath the entry (using `- **Rules Oversight** (\`oversight:<id>\`)` for editorial omissions or un-updated 3.0e remnants, or an inline `(see [...](...))` link for systemic oversights):

```markdown
- **Rules Dysfunction** (`dysfunction:<id>`): <State the contradiction, omission, or deadlock in rules-as-written.>
- **Human-Approved Correction**: <State the human-approved table ruling in plain tabletop language.>
```

## Monster Subsystem Widgets

Insert only the widgets applicable to the creature in the Offense section (omitting unused level/tier lines):

```markdown
- **Spell-Like Abilities** (CL <N>th; DC <N> + spell level):
  - At will—*<spell>*
  - 3/day each—*<spell>*
  - 1/day each—*<spell>*

- **Cleric/Wizard Spells Prepared** (CL <N>th; DC <N> + spell level):
  - 9th—*<spell>* ... 0th—*<spell>*
  - Domains: <Domain 1>, <Domain 2>.
  - Specialty: <school>. Barred: <schools>.

- **Sorcerer Spells Known** (CL <N>th; DC <N> + spell level):
  - 9th (<N>/day)—*<spell>* ... 0th (<N>/day)—*<spell>*

- **Psion Powers Known** (power points <N>; ML <N>th; DC <N> + power level):
  - 9th—*<power>* ... 0th—*<power>*

- **Maneuvers and Stances Known** (IL <N>th):
  - *Stances*—<stance>
  - *Strikes*—<strike>
  - *Boosts*—<boost>
  - *Counters*—<counter>
  - *Rushes*—<rush>
  - *Disciplines:* <Discipline>
  - † Readied maneuver. <Name> can recover one expended maneuver as a full-round action.

- **Warlock Invocations Known** (CL <N>th):
  - Least—*<invocation>* (DC <N>); Lesser—...; Greater—...; Dark—...

- **Essentia** <N>; **Capacity** <N>; **Soulmelds** <N>; **Chakra Binds** <N>
- **Typical Soulmelds and Essentia Investment** (CL <N>th; DC <N> + invested essentia):
  - *<Soulmeld>* <N> (bound to <chakra>); <Feat> <N>

- **Vestiges Bound** (EBL <N>, binding check +<N>): <N> (<Vestige 1>, <Vestige 2>)

- **Inspiration Points** <N> per encounter:
  - *Cunning Insight* (1 point)—Add Int modifier to an attack roll, damage roll, or saving throw.
  - *Cunning Knowledge* (1 point)—Add factotum level to a trained skill check (1/day per skill).
  - *Arcane Dilettante* (1 point)—Cast one chosen SLA for the day.
  - *Cunning Defense* (1 point)—Add Int bonus to AC vs. one foe for 1 round.
  - *Cunning Strike* (1 point)—Add 1d6 sneak attack damage to an attack (before rolling to hit).
  - *Opportunistic Piety* (1 point; <N>/day)—Turn undead or channel <N> points of positive energy.
  - *Cunning Surge* (3 points)—Take an extra standard action during your turn.
  - *Cunning Breach* (2 points)—Ignore a single target's SR and DR for 1 round.
  - *Cunning Dodge* (4 points; 1/day)—As an immediate action, ignore damage that would drop you.
  - *Cunning Brilliance* (4 points)—Each day, choose three Ex class features granted by any base class at 15th level or lower (1/day per feature, 1 minute).

- **Utterances Known** (CL <N>th; DC <N> + utterance level):
  - Lexicon of the Evolving Mind: 1—*<utterance>*
  - Lexicon of the Crafted Tool: 1—*<utterance>*
  - Lexicon of the Perfected Map: 1—*<utterance>*
```
