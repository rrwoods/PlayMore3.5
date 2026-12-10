# Mountebank

- **Source**: *Dragon Compendium*, pp. 42–44
- **Alignment**: Any non-good
- **Hit Die**: d6
- **Skill Points**: (6 + Int modifier) × 4 at 1st level; 6 + Int modifier per additional level
- **Class Skills**: Appraise (Int), Balance (Dex), Bluff (Cha), Concentration (Con), Diplomacy (Cha), Disable Device (Int), Disguise (Cha), Escape Artist (Dex), Forgery (Int), Gather Information (Cha), Hide (Dex), Intimidate (Cha), Knowledge (the planes) (Int), Move Silently (Dex), Open Lock (Dex), Search (Int), Sense Motive (Wis), Sleight of Hand (Dex), Spellcraft (Int), Tumble (Dex), Use Magic Device (Cha)
- **Weapon and Armor Proficiency**: Proficient with all simple weapons and light armor, but not with shields.

## Class Progression (Table 2-7, p. 43)

| Level | BAB | Fort | Ref | Will | Special |
| :---: | :---: | :---: | :---: | :---: | :--- |
| 1st | +0 | +0 | +2 | +0 | Beguiling stare, bonus language, mark of damnation, trapfinding |
| 2nd | +1 | +0 | +3 | +0 | Deceptive attack +1d6 |
| 3rd | +2 | +1 | +3 | +1 | Infernal patron, mass beguile |
| 4th | +3 | +1 | +4 | +1 | Infernal guise |
| 5th | +3 | +1 | +4 | +1 | Disguise the soul's aspect |
| 6th | +4 | +2 | +5 | +2 | Deceptive attack +2d6 |
| 7th | +5 | +2 | +5 | +2 | — |
| 8th | +6/+1 | +2 | +6 | +2 | Infernal defense |
| 9th | +6/+1 | +3 | +6 | +3 | — |
| 10th | +7/+2 | +3 | +7 | +3 | Deceptive attack +3d6, infernal jaunt |
| 11th | +8/+3 | +3 | +7 | +3 | — |
| 12th | +9/+4 | +4 | +8 | +4 | Infernal influence |
| 13th | +9/+4 | +4 | +8 | +4 | — |
| 14th | +10/+5 | +4 | +9 | +4 | Deceptive attack +4d6 |
| 15th | +11/+6/+1 | +5 | +9 | +5 | Sudden strike (listed in table; no class feature text) |
| 16th | +12/+7/+2 | +5 | +10 | +5 | Infernal escape |
| 17th | +12/+7/+2 | +5 | +10 | +5 | — |
| 18th | +13/+8/+3 | +6 | +11 | +6 | Deceptive attack +5d6 |
| 19th | +14/+9/+4 | +6 | +11 | +6 | Infernal deception |
| 20th | +15/+10/+5 | +6 | +12 | +6 | Aspect of the damned |

## Class Features

### Beguiling Stare (Su) (p. 43)
- Standard action, usable at will, maximum once per day per target.
- Target must make a Will save (DC `10 + 1/2 mountebank level + Cha modifier`). Mind-affecting ability.
- On a failed save, target is beguiled until the end of the mountebank's next turn: loses Dexterity bonus to AC, takes -2 penalty on all Will saves, and takes -5 penalty on all Sense Motive checks.
- On a successful save, target is unaware of the attempt unless it succeeds on a DC 20 Knowledge (the planes) check.

### Bonus Language (p. 43)
- Gains either Abyssal or Infernal as a bonus language.

### Mark of Damnation (p. 43)
- Soul is consigned to the infernal patron upon death. Any attempt to return the mountebank to life requires a DC 25 Bluff or Diplomacy check (mountebank's choice), adding a bonus equal to `1/2 mountebank level`.

### Trapfinding (p. 43)
- Can use Search to locate traps with DC > 20 (nonmagical traps DC 20+, magic traps DC `25 + spell level`).
- Can use Disable Device to disarm magic traps (typical DC `25 + spell level`). Beating a trap's DC by 10 or more allows studying and bypassing it without disarming.

### Deceptive Attack (p. 43)
- Gained at 2nd level (+1d6), increasing by +1d6 every 4 levels (+2d6 at 6th, +3d6 at 10th, +4d6 at 14th, +5d6 at 18th).
- Deals extra damage against targets that are beguiled (via beguiling stare or mass beguile) or successfully feinted.
- Not multiplied on a critical hit; cannot be used with ranged weapons or to deal nonlethal damage. Applies against all creatures, including those immune to critical hits or sneak attacks.

### Infernal Patron (Su) (pp. 43–44)
- Gained at 3rd level. Usable `1/2 mountebank level + Cha modifier` times per day; activating an ability is a standard action unless noted otherwise. Caster level for spell-like abilities equals mountebank level (cast as a sorcerer).
- **Mass Beguile (Su)** (3rd level): 30-foot burst, range `100 ft. + 10 ft./mountebank level`. Affects creatures with HD <= mountebank level. Will save DC `10 + 1/2 mountebank level + Cha modifier` or be beguiled for `Cha bonus` rounds (minimum 1 round). Mind-affecting.
- **Infernal Guise (Sp)** (4th level): Expend 1 use to cast *alter self*.
- **Disguise the Soul's Aspect (Su)** (5th level): When targeted by an alignment-detection effect, expend 1 use to make a Charisma check opposed by the caster's Sense Motive check. On success, choose the alignment detected (or detect as nothing), foiling that caster for 24 hours; on failure, cannot oppose that caster again for 24 hours.
- **Infernal Defense (Sp)** (8th level): Expend 1 use to cast *displacement* on self.
- **Infernal Jaunt (Sp)** (10th level): Move action; expend 1 use to teleport `10 ft. + 5 ft./mountebank level` (like *dimension door*), retaining remaining actions for the turn. A *cloak of the mountebank* adds 100 feet to daily distance. A melee attack made immediately after arriving gains deceptive attack bonus damage.
- **Infernal Influence (Sp)** (12th level): Expend 1 use to cast *confusion* on a single target.
- **Infernal Escape (Su)** (16th level): Expend 2 uses to cast *teleport* on self only (and familiar, if any from another class).
- **Infernal Deception (Sp)** (19th level): Expend 1 use to cast *mislead*.

### Aspect of the Damned (p. 44)
- Gained at 20th level. Gains the half-fiend template (unless already one), alignment shifts to evil (unless already evil), and becomes a willing thrall of her patron, transported to the Outer Planes as an NPC unless freed by a quest.
