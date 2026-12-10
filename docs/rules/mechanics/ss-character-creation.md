# Savage Species: Monster Character Creation

- **Source**: *Savage Species*, pp. 5–24
- **3.5e Porting Note**: Core ECL formula, `< 10` ability score conversion tables, and core *Monster Manual* level adjustments are superseded by *Dungeon Master's Guide*, pp. 172–173 (see [`monsters-as-races.md`](monsters-as-races.md)). Rules below cover unique *Savage Species* character-building mechanics.

## Base Creature Eligibility (p. 9)
- **Intelligence**: Minimum `Int 3`. Creatures with `Int < 3` cannot take class levels (unless permanently raised via *awaken*, *awaken construct*, *awaken undead*, *incarnate construct*, or permanent Intelligence-boosting magic items; temporary boosts do not qualify).
- **Animal Awakening**: Permanently raising an animal's Intelligence to `3+` changes its type to **magical beast** (HD, BAB, and base saves do not change).
- **Movement**: Base creature must have a speed (`0 ft.` immobile creatures cannot be PCs unless given movement, e.g. *awaken* on a plant).

## Ability Score Generation (pp. 6–7, 14)
- **Method A (Base)**: Use the base creature's *Monster Manual* scores directly.
- **Method B (Elite Array)**: Apply `+4, +4, +2, +2, +0, –2` (one per ability) to the base creature's *Monster Manual* scores.
- **Method C (Roll)**: Roll `4d6` drop lowest; do not roll for any base ability score `< 6` (use the base creature's score directly without racial modifiers). Derive racial modifiers from *Monster Manual* scores by subtracting `10` (even) or `11` (odd).
- **Nonabilities** (p. 19): Creatures lacking Constitution have a `+0` Con modifier for HP (rely solely on HD rolls). Constitution-based skill checks (e.g. Concentration) use `max(Cha mod, +0)`. Feats requiring Con/Fortitude (e.g. Great Fortitude) become nonfunctional if gained prior to losing Con, and cannot be exchanged.

## Physiology Penalties (p. 10)
- **No Opposable Thumbs**: Must cup objects in fingers to pick up; can push/pull objects, but cannot manipulate or wield weapons/tools effectively.
- **No Arms**: `–8` penalty on Climb checks (unless the creature has a climb speed, which grants `+8` racial bonus).
- **No Mouth**: Cannot speak or cast spells with verbal components.
- **No Eyes**: Cannot see (cannot perceive light, darkness, color, or read books/scrolls).

## Retained & Lost Monster Qualities (pp. 14–15, Table 2–4)
- **Keep**: Hit Dice, natural armor, base attack bonus, size, type, natural weapons, face/reach, special attacks, special qualities, racial bonus feats, racial skill bonuses.
- **Lose**: Base monster feats (re-select equal number of feats, excluding bonus feats), base monster skill allocations (re-allocate starting skill points; base creature's skills are class skills), treasure, organization, Challenge Rating.
- **Change**: Initiative, speed (from armor/encumbrance; land speed and movement modes are retained), base save bonuses, alignment.
- **1 Hit Die / Fractional HD Creatures** (p. 13): When taking a 1st class level, the class HD replaces the racial HD (loses racial BAB, base saves, and racial skill points; retains racial skill bonuses and racial bonus feats; gains `×4` skill points at 1st class level and 1st-level feat). If keeping the 1 racial HD instead, do not multiply 1st class level skill points by 4.
- **Advancement & Caster Level** (p. 15): Class levels do not change size or monster special abilities unless specified. Spellcasting class levels stack with innate monster spellcasting levels for caster level, spells known, and spells per day; they do not stack with innate spell-like abilities (though template-granted SLAs use `HD + class level` as CL, p. 18).
- **Companions/Familiars/Special Mounts** (p. 18): Special abilities depend solely on master's relevant class level; effective HD, HP, BAB, and base saves use master's total character level (`racial HD + class levels`, excluding LA).

## Level-Dependent Benefits & Equipment (pp. 8, 15)
- **Character Level** (`Racial HD + Class Levels`): Determines BAB, base saves, skill max ranks (`character level + 4` class, half cross-class), ability score increases (`4th, 8th, 12th, 16th, 20th`), and feats (`1st, 3rd, 6th, 9th, 12th, 15th, 18th`, Table 2–5).
- **Effective Character Level** (`Character Level + LA`): Determines XP thresholds, XP awards, and starting wealth.
- **Undead Turning** (p. 20): Effective HD for turn/rebuke/bolster/command = `racial HD + class levels + turn resistance`.

## Level Adjustment Estimation Factors (pp. 10–19)
- **Baseline**: `LA` should generally be `<=` base creature's HD; recommended max starting `ECL <= 15` for 5+ levels of pre-epic play.
- **Size**: Small `–1` LA; Large `+0` LA (priced via reach instead); Tiny or smaller: reduced Str and must enter opponent's space.
- **Natural Armor**: `+1` LA minimum, plus `+1` per `5` points beyond `+5`.
- **Movement**: Swim `+0` (`+1` in aquatic campaigns); Fly `+1` (poor/clumsy/average) or `+2` (good/perfect); Climb or Burrow `+1`.
- **Reach**: `+1` LA per `5 ft.` beyond `5 ft.` (`10 ft.` = `+1`, `15 ft.` = `+2`).
- **Skills & Feats**: `3+` racial skill bonuses = `+1` LA; `2+` racial bonus feats = `+1` LA.
- **Natural Weapons & Special Attacks**: Extra attacks beyond equal-HD fighter or high damage = `+1` LA; Constrict `+1` (`+2` if exceeding standard weapon damage); Ability Score Damage/Poison `+1` (`+2` if Con); Breath Weapon `+1` minimum (`+1` if sonic or ability damage, `+2` if Con damage, `+1` if area `2×` comparable spell); Energy Drain `+2`; Improved Grab `+1`; Ray `+1`; Sonic Attack `+2`; Swallow Whole `+2`; Trample `+2`.
- **Special Qualities & Types**: Blindsight `+1`; Scent `+1`; Spell Resistance `+1`; Energy Resistance `+1/2` per type rounded up (`+1` per resistance `> 20`); At-will SLAs `+1`; Spellcasting at `CL > HD` `+1`; DR `+1` (`+2` if requiring non-enhancement magic property); Fast Healing `+1` per `3` HP/round (rounded up); Fear/Frightful Presence `+1`; Gaze `+1`; Regeneration `+2`; Psionics `+2`; Turn Resistance `+6` or higher `+1`; *Wish* `+3`; Construct/Elemental/Plant type `+1`; Undead `+2`; Incorporeal subtype `+2`.
- **Suboptimal Class Adjustment** (p. 13): DM may reduce LA by `1` for suboptimal monster/class combinations.

## Underwater & Awakened Rules (pp. 22–23)
- **Underwater Movement**: Wading/walking moves at half speed (or full speed with swim speed or *freedom of movement*).
- **Underwater Combat**: Without swim speed or *freedom of movement*: `–2` penalty on attack and damage rolls; slashing/blunt weapons, claws, and tail attacks deal half damage (after `–2` penalty, round down, minimum `1`). Even with swim speed, slashing/blunt weapons deal half damage without *freedom of movement*. Fire attacks are ineffective underwater unless noted.
- **Underwater Spellcasting**: Verbal components require air around the head (or spells without V components).
- **Awakened Characters**: Awakened plant rolls `4d6` drop lowest for Int, Wis, Cha. Awakened animal rolls `4d6` drop lowest for Int, gains `+1d3` Cha and `+2` HD, and speaks `1 + Int bonus` languages known by caster.
- **Summoning** (pp. 17, 20): Summoned mephits, demons, and devils vanish before they can use their own summon ability (duration `< 1 hour`, cannot summon for `1 hour` after arrival).
