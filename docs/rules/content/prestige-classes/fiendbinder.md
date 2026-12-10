# Fiendbinder

- **Source**: *Tome of Magic*, pp. 221–227
- **Hit Die**: d6
- **Skill Points**: 2 + Int modifier per level
- **Class Skills**: Concentration (Con), Craft (Int), Diplomacy (Cha), Heal (Wis), Knowledge (arcana) (Int), Knowledge (history) (Int), Knowledge (religion) (Int), Knowledge (the planes) (Int), Profession (Wis), Spellcraft (Int), Truespeak (Int)
- **Weapon and Armor Proficiency**: None gained.

## Requirements (p. 221)
- **Alignment**: Any nongood
- **Skills**: Knowledge (the planes) 10 ranks, Speak Language (Abyssal), Speak Language (Infernal), Truespeak 10 ranks
- **Spells**: Ability to cast *summon monster IV*

## Class Progression (Table 3–8, p. 222)

| Level | BAB | Fort | Ref | Will | Special | Spellcasting |
| :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| 1st | +0 | +0 | +0 | +2 | Bind fiend | — |
| 2nd | +1 | +0 | +0 | +3 | — | +1 level of existing spellcasting class |
| 3rd | +1 | +1 | +1 | +3 | Call forth fiend | +1 level of existing spellcasting class |
| 4th | +2 | +1 | +1 | +4 | — | +1 level of existing spellcasting class |
| 5th | +2 | +1 | +1 | +4 | Bind tormented soul | — |
| 6th | +3 | +2 | +2 | +5 | — | +1 level of existing spellcasting class |
| 7th | +3 | +2 | +2 | +5 | — | +1 level of existing spellcasting class |
| 8th | +4 | +2 | +2 | +6 | — | +1 level of existing spellcasting class |
| 9th | +4 | +3 | +3 | +6 | Gift of the archfiend, double command | — |
| 10th | +5 | +3 | +3 | +7 | Archfiend's favor, summon fiends | +1 level of existing spellcasting class |

## Class Features

### Spellcasting (p. 221)
- At every level except 1st, 5th, and 9th, gain new spells per day, caster level, and spells known (if applicable) as if you had gained a level in an existing spellcasting class.

### Bind Fiend (Su) (p. 221)
- Bind a fiend from Table 3–9 whose truename you know via an `8-hour` uninterrupted ritual costing the listed gold.
- A bound fiend cannot attack you (even if you attack it), cannot use its summoning ability, and is truly dead if slain. You may free it as a free action.
- **Commanding**: Standard action (provokes AoO) + Truespeak check (DC from Table 3–9) to issue one command from Table 3–10 (attack a foe, defend me, deliver message/package, scout, serve as steed 1 hr [cauchemar only], stand watch 8 hr, repetitive labor 1 hr, use skill, use SLA). You may bind multiple fiends, but cannot issue the same command to multiple fiends in one action.
- **Proximity & Escape**: Unless commanded otherwise, must remain within `10 ft.` of you. If it moves more than `1 mile` away, it gets an immediate Will save (`DC 10 + fiendbinder level + Cha modifier`) to break the bond and return home.
- **Master's Death**: Bound fiends stay by your remains for `24 hours`. If raised within 24 hours (and still high enough level for that fiend), it stays bound; otherwise after 24 hours it returns home with your soul (requiring *true resurrection* to return, which brings the fiend back bound).

| Fiend | Class Level | Cost | Truespeak DC |
| :--- | :---: | :---: | :---: |
| Babau demon | 1st | 2,700 gp | 27 |
| Succubus demon | 2nd | 3,600 gp | 29 |
| Hellcat devil | 3rd | 4,900 gp | 29 |
| Vrock demon | 4th | 6,600 gp | 33 |
| Cauchemar nightmare | 5th | 8,800 gp | 37 |
| Retriever demon | 6th | 11,000 gp | 37 |
| Hezrou demon | 7th | 15,000 gp | 37 |
| Barbed devil | 8th | 20,000 gp | 37 |
| Ice devil | 9th | 26,000 gp | 41 |
| Marilith demon | 10th | 34,000 gp | 49 |

### Call Forth Fiend (Sp) (p. 222)
- At 3rd level, `1/day` as a standard action, call one fiend from Table 3–9 (chosen before rolling) with a Truespeak check (`DC 15 + 2 × fiend's CR`). Remains for `1 round/fiendbinder level` (dismiss as free action). Appears at full HP each time. Conjuration (calling) effect.
- If the called fiend dies, you cannot use this ability for `30 days` or until you gain another fiendbinder level (whichever is first) and take a `–2` penalty on Truespeak checks during that period.

### Bind Tormented Soul (Su) (p. 222)
- At 5th level, `1/day` as a swift action (provokes AoO), succeed on a `DC 30` Truespeak check to bind a tormented soul for `3 rounds` (free action to release early).
- Act normally while disabled (`0 hp`) or dying (`–1 to –9 hp`), and do not die at `–10 hp` or lower (while at `–10` or lower, take 1 move or 1 standard action/turn; strenuous/standard actions deal `1` damage afterward).
- When the soul departs, normal `0 hp` / negative HP effects apply immediately, and if you survive you are fatigued for `1 hour` (or exhausted if already fatigued).

### Gift of the Archfiend (Su) (p. 222)
- At 9th level, `1/day` as a standard action (`DC 35` Truespeak check), gain one of the following for `1 minute/class level` (requires 1 week + `1,000 gp` research for a demon prince or archduke's personal truename):
  - **Baatezu Traits**: `DR 5/good and silver`, darkvision `60 ft.`, immunity to fire and poison, acid/cold resistance `10`, see in any darkness (including *deeper darkness*).
  - **Tanar'ri Traits**: `DR 5/cold iron and good`, darkvision `60 ft.`, immunity to electricity and poison, acid/cold/fire resistance `10`.

### Double Command (Ex) (p. 223)
- At 9th level, issue two sequential commands to a bound fiend with one Truespeak check (`+5` DC), or issue one command to two bound fiends as a single standard action.

### Archfiend's Favor (Su) (p. 223)
- At 10th level, gain a bonus equal to `1/2 class level` (`+5`) on Charisma-based skill checks dealing with demons and devils.

### Summon Fiends (Sp) (p. 223)
- At 10th level, `1/day` as a full-round action (appears at start of next turn), summon `1d6` bone devils, `1d4` barbed devils, `1d6` vrocks, or `1d4` hezrous. Equivalent to a 9th-level spell (`CL = character level`).
