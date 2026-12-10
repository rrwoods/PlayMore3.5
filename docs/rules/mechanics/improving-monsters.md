# Improving Monsters

- **Source**: *Monster Manual v.3.5*, pp. 290–294, 296

## Methods of Advancement

- **Class Levels**: Creatures with `Advancement: By character class` add class levels using [standard multiclassing rules](xp-and-levels.md#3-multiclass-characters-core-mechanics).
  - Total Hit Dice = racial Hit Dice + class levels.
  - A creature's monster class is always a favored class (no XP penalties).
  - Additional Hit Dice from class levels never change a creature's size.
  - **Humanoids and Class Levels**: Creatures with 1 or less HD replace their monster Hit Die, attack bonus, saving throw bonuses, skills, and feats with those of their 1st character class level.
  - **Effective Character Level (ECL)**: `ECL = racial HD + class levels + Level Adjustment`. Used for XP and starting equipment.
  - **Feats and Ability Score Increases**: Governed by total Hit Dice (not ECL). Gain 1 feat at 1st HD, 3rd HD, and every 3 HD thereafter; improve one ability score by +1 at every total HD divisible by 4. Monsters do not gain ability score increases for HD already included in their base racial HD.
- **Increased Hit Dice**: Creatures advance by adding racial HD according to their type (Table 4–1).
  - If an Advancement entry lists a size increase in parentheses at a higher HD range, apply size modifiers (Tables 4–2 and 4–3) and recalculate space/reach (Table 7–1) and size-dependent special abilities.
- **Templates**: Inherited templates (applied at birth) are applied before acquired templates (gained later). If a template changes a creature's type, it gains the `(Augmented <original type>)` subtype unless stated otherwise, keeping the features of its original type (HD size, BAB, base saves, skill points) and gaining the traits of the new type.

## Ability Score Arrays

- **Standard Array**: 11, 11, 11, 10, 10, 10 (before racial modifiers).
- **Nonelite Array**: 13, 12, 11, 10, 9, 8 (modifiers: +2, +2, +0, +0, –2, –2); standard for NPC classes (warrior, adept, etc.).
- **Elite Array**: 15, 14, 13, 12, 10, 8 (modifiers: +4, +4, +2, +2, +0, –2); standard for PC classes and PC monster characters.

## Creature Improvement by Type (Table 4–1)

| Type | Hit Die | Attack Bonus | Good Saving Throws | Skill Points per HD* |
| :--- | :--- | :--- | :--- | :--- |
| Aberration | d8 | HD × 3/4 (as cleric) | Will | 2 + Int mod |
| Animal | d8 | HD × 3/4 (as cleric) | Fort, Ref (sometimes Will) | 2 + Int mod |
| Construct | d10 | HD × 3/4 (as cleric) | — | 2 + Int mod** |
| Dragon | d12 | HD (as fighter) | Fort, Ref, Will | 6 + Int mod |
| Elemental | d8 | HD × 3/4 (as cleric) | Ref (Air, Fire) or Fort (Earth, Water) | 2 + Int mod |
| Fey | d6 | HD × 1/2 (as wizard) | Ref, Will | 6 + Int mod |
| Giant | d8 | HD × 3/4 (as cleric) | Fort | 2 + Int mod |
| Humanoid | d8 | HD × 3/4 (as cleric) | Varies (any one) | 2 + Int mod |
| Magical beast | d10 | HD (as fighter) | Fort, Ref | 2 + Int mod |
| Monstrous humanoid | d8 | HD (as fighter) | Ref, Will | 2 + Int mod |
| Ooze | d10 | HD × 3/4 (as cleric) | — | 2 + Int mod** |
| Outsider | d8 | HD (as fighter) | Fort, Ref, Will | 8 + Int mod |
| Plant | d8 | HD × 3/4 (as cleric) | Fort | 2 + Int mod** |
| Undead | d12 | HD × 1/2 (as wizard) | Will | 4 + Int mod** |
| Vermin | d8 | HD × 3/4 (as cleric) | Fort | 2 + Int mod** |

- All types gain `1 + floor(HD / 3)` feats (1 at 1st HD, +1 at 3rd HD and every 3 HD thereafter).
- \* Creatures with Intelligence 1+ gain a minimum of 1 skill point per HD.
- \*\* Creatures with Intelligence `—` gain no skill points or feats.

## Size Increases (Tables 4–2 and 4–3)

Repeat adjustments cumulatively for each size step increased:

| Old Size | New Size | Str | Dex | Con | Natural Armor | AC / Attack |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| Fine | Diminutive | +0 | –2 | +0 | +0 | –4 |
| Diminutive | Tiny | +2 | –2 | +0 | +0 | –2 |
| Tiny | Small | +4 | –2 | +0 | +0 | –1 |
| Small | Medium | +4 | –2 | +2 | +0 | –1 |
| Medium | Large | +8 | –2 | +4 | +2 | –1 |
| Large | Huge | +8 | –2 | +4 | +3 | –1 |
| Huge | Gargantuan | +8 | +0 | +4 | +4 | –2 |
| Gargantuan | Colossal | +8 | +0 | +4 | +5 | –4 |

Natural weapon damage progression per size step: `1d2 -> 1d3 -> 1d4 -> 1d6 -> 1d8 -> 2d6 -> 3d6 -> 4d6 -> 6d6 -> 8d6`; `1d10 -> 2d8 -> 3d8 -> 4d8 -> 6d8 -> 8d8`.

## Saving Throw DCs for Special Abilities

- Standard formula: `10 + 1/2 creature's racial HD + relevant ability modifier`.
- Typical ability associations:
  - **Str**: Force, crushing, binding, constriction.
  - **Dex**: Movement, movement restrictions, missile hits, entanglement.
  - **Con**: Bodily abilities (poison, breath weapons).
  - **Int**: Illusion effects.
  - **Wis**: Mental or perception effects (except charms/compulsions).
  - **Cha**: Spell-like abilities, gaze attacks, charms, compulsions, energy drain, and any ability whose normal key ability the creature lacks (e.g. undead poison uses Cha).

## Advanced Monster Challenge Rating (Table 4–4)

- **Class Levels**:
  - **Associated class levels** (directly improve existing strengths, including stacking spellcasting): `+1 CR per level`.
  - **Nonassociated class levels** (including all NPC class levels): `+1/2 CR per level` until nonassociated levels equal the creature's original racial HD; further levels in that or a similar class count as associated (`+1 CR per level`).
- **Hit Dice Added** (do not stack with class level CR increases):
  - Aberration, construct, elemental, fey, giant, humanoid, ooze, plant, undead, vermin: `+1 CR per 4 HD added`.
  - Animal, magical beast, monstrous humanoid: `+1 CR per 3 HD added`.
  - Dragon, outsider: `+1 CR per 2 HD added`.
- **Other Modifiers**:
  - Size increased to Large or larger: `+1 CR`.
  - Elite ability array (when not advancing by class levels): `+1 CR`.
  - Special attacks/qualities significantly improving combat effectiveness: `+2 CR` (or `+1 CR` for minor improvement; do not apply twice for both SA and SQ).
  - Template added: `+ template CR modifier`.

## Natural Attacks by Size (Table 5–1)

- **Source**: *Monster Manual v.3.5*, p. 296 (Table 5–1: Creature Size, Ability Scores, and Damage)

| Size | Slam or Tentacle | Bite | Claw or Sting | Gore or Tail |
| :--- | :--- | :--- | :--- | :--- |
| Fine | — | 1 | — | — |
| Diminutive | 1 | 1d2 | 1 | 1 |
| Tiny | 1 | 1d3 | 1d2 | 1d2 |
| Small | 1d3 | 1d4 | 1d3 | 1d4 |
| Medium | 1d4 | 1d6 | 1d4 | 1d6 |
| Large | 1d6 | 1d8 | 1d6 | 1d8 |
| Huge | 1d8 | 2d6 | 1d8 | 2d6 |
| Gargantuan | 2d6 | 2d8 | 2d6 | 2d8 |
| Colossal | 2d8 | 4d6 | 2d8 | 4d6 |

- Base damage depends on creature size and attack type; these are guidelines (tougher or weaker creatures may shift up or down one or two rows).
- **Strength Bonus**: Natural attacks add full Strength bonus to damage, or `1-1/2 × Strength bonus` if it is the creature's sole natural weapon.
- **Attack Categories**:
  - **Slam or Tentacle**: Blunt attacks (punches, constriction, slaps, etc.).
  - **Bite**: Attacks delivered with mouth or teeth.
  - **Claw or Sting**: Attacks made by scratching, tearing, raking, or poking with an appendage.
  - **Gore or Tail**: Attacks with horns, antlers, a head butt, tail slap, or tail whip.
