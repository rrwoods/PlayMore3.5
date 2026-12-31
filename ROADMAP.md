# PlayMore35: Product Roadmap & Backlog Queue

This document serves as the canonical staging queue for PlayMore35 development. It consolidates all legacy backlog notes and planned features into an explicit 4-tier priority hierarchy.

When starting a new feature, select the highest-priority unblocked item from this roadmap and drive it through `/wayfinder`, `/to-spec`, or `/grill-with-docs` into GitHub issues.

---

## Tier 0: Important and Immediate Consequences of Recently-Implemented Features, and Basic Functionality Necessary To Play The Game

---

## Tier 0.5: "Easy" UX and other intermediate tasks

Anything in this tier that turns out not to be easy should be deferred.

### Deep Prerequisites & `GiveFeat` Engine
- `GiveFeat` effect: adds to an active character feat set; feat framework uses this, and effects are conditional on prerequisites via `HasFeat` check.
  - Locked bonus feats should show up as feats (that the player can't change)
- Case-by-case prerequisite bypass: text-supported reasons (Monk bonus feats) via effect, or per-character / per-slot DM fiat waivers directly on the character sheet without requiring a campaign house-rule file (see Tier 4.4 for campaign-level house-rule prerequisite waiving).
- Soft prerequisites: allow individual prerequisite clauses across all prerequisite-bearing content (ACFs, CFVs, feats, classes, substitution levels)—including class restrictions on ACFs and CFVs—to be marked `"soft"` (e.g., *Drow of the Underdark* ACFs where non-drow eligibility is debatable, and *Unearthed Arcana* feature-swapping ACFs and CFVs like *Whirling Frenzy* where class prerequisites like `Barbarian` are debatable when another class or variant grants the traded feature). Show a non-intrusive informational/soft-prereq indicator on the option card inside the `Docked Picker` while browsing/selecting, without persisting a `Warning Badge` on the assigned `Progression Slot` card once selected.
- Feats granting feats (e.g., *Vow of Poverty*).

### The "next version" idiom
- (I need a better name for this.)
- The pattern of "get [effect], but if you already have it get [bigger effect]" shows up a lot.
  - Sometimes it's a benefit (like the Two-Weapon Fighting item, or evasion), sometimes it's a hindrance (like fatigue levels or fear levels).
- We typically implement this pattern as a stat that tracks the "level" of the effect ("level" is overloaded and we should use a different word, even though the books sometimes say e.g. "fatigue level") plus a suite of effects that do things based on the "level" stat.
- Formalize this idiom, with good terminology, so that when agents implement these types of effects, they follow this pattern.

### Column 1 skill UX
- If a column 1 skill (like Diplomacy) has subskill effects (like dream dwarf's bonus to checks against earth creatures), show an indented line underneath just like we do in the skills list

### Better out-of-combat indication:
- It's easy to forget to start combat before using up abilities.
- While not in combat, remove the "use" context menu items for actions.
- Consider a background color change for when you're in combat?

### Chain of calculation:
- When hovering a stat on the stats page, highlight other stats it affects in one color and stats affecting it in another.  E.g., when hovering Wisdom modifier, highlight Listen and Spot in the first color and Wisdom score in the second color.

### Rounding out Pact Magic:
- Include {{vestige save DC}} in relevant Vestige abilities
- Requires a way to display {{}} text in subsystem cards
- Savnok's DR should be a separate effect that checks for the Savnok's armor; not an effect of the armor
- Call Armor should produce the armor (requires enabling a "use" to create an item; plus it should probably go away when Savnok unbinds)

### Vestiges tab cleanup
- It's not clear that "Good" and "Poor" will bind the vestige.  Add a "Binding check:" label (moving the DC information from the header to that label), and change the button text to "Succeed" and "Fail"
- Details panel could use some formatting love - probably separate labels for sign, influence, and granted abilities, with bold and all-caps headers
- The user should be able to find vestiges by ability text using the search box (e.g., searching for "swap" should find Savnok, since "swap" appears in the text of Savnok's Move Ally ability)

### Formalize restricted bonus feats
- Keep enable-don't-enforce, but bonus feat slots should know what can go in them.
- Examples:
  - Fighter bonus feats need the corresponding feat descriptor.
  - Binder bonus feats are listed out explicitly.
- Do docs/rules/content/classes research to see what other kinds of restrictions can apply to bonus feats.

### Shared Class Features (`class_features.json`)
- Extract reusable class feature definitions into a shared `class_features.json` catalog so multiple classes can reference a single definition instead of duplicating it.
- Hybrid reference model: `classes.json`, `class_variants.json`, `feature_modifications.json`, and `substitution_levels.json` can reference shared features by ID (string or `{ "ref": "<id>", ... }` with shallow top-level field overrides such as `description`, `choices`, or `slots`, without introducing a templating DSL), while still allowing inline definitions for one-off class-unique features.

### Mundane Armor vs. Body Magic Item Slot
- Mundane armor does not occupy the magic `Body` slot and does not conflict with a `Body`-slot magic item (such as a robe); verify and update equipment slot advisory warnings so mundane armor and `Body`-slot magic items can be worn together without conflict (distinguishing mundane armor from magical armor if/when Body-slot conflict rules apply).

### Modifier `"display name"` & `{{slot:...}}` Item-Name Templating
- Optional `"display name"` on both stat `Modifier`s and `AttackModifier`s supporting `{{}}` templating: when present and non-blank, overrides the parent effect's name in stat breakdown and attack/damage breakdown tooltips (falling back to the effect name when absent or blank, leaving `Effect.Name` unchanged as canonical identity).
- Extend `{{}}` template evaluation everywhere to support prefixed `EquipmentSlot` references (e.g., `{{slot:Armor}}`, `{{slot:Shield}}`, `{{slot:PrimaryHand}}`, `{{slot:Hands}}`, covering both combat loadout slots and magic item slots) without colliding with statistic names. Renders the equipped item's full display name (including enhancement/properties) and resolves to empty string when empty (triggering modifier `"display name"` fallback).
- Use `{{slot:Armor}}` and `{{slot:Shield}}` as the `"display name"` on the `"equipment"` armor and shield AC bonus modifiers in `rules.json` so AC tooltips display the actual equipped armor and shield names.

### Limited-Use Ability Counts on Level Details
- For all limited-recharge class features (per-day, per-encounter, per-week), display the evaluated uses count at that level (e.g., `1/day`, `4/day` for `3 + CHA`) as a subtle badge/tag next to the class feature title on `ClassFeatureSlotCard` in `LevelDetailsControl`, with a tooltip showing the breakdown when uses are stat-derived/variable.
- Ensure subsequent level features that grant additional uses of an existing ability (description/modifier-only follow-up features) render their uses badge/tag with the same consistent visual treatment next to the feature title.

### Build Page Languages (Automatic & Bonus Languages)
- Add a Languages area on the Build tab (in the header/identity area or below the ability rail; exact visual placement to `/wayfinder`) displaying the character's read-only racial `AutomaticLanguages` alongside `INT mod` bonus language slots.
- Select bonus languages via the existing `Docked Picker` filtered to the race's `BonusLanguages` (persisting to `Character.bonusLanguages`), following enable-don't-enforce for out-of-list picks or exceeding the bonus language count with an advisory `Warning Badge`.

### Character Tab Uniform Left-Edge Text Alignment
- Align the left edge of all body text across text/list/skill/toggle sections on `CharacterTabControl` (`EffectListView`, `SkillsSectionControl`, `SkillTextSectionControl`, `SensesSectionControl`, `MovementSectionControl`, etc.) to a single shared horizontal baseline: the text start position of a checkbox row with the green active left rail.
- Keep bullets, checkboxes, and the active rail in the gutter to the left of that baseline so toggling the active rail never shifts text horizontally, and plain, bulleted, and checkbox rows all line up cleanly.
- Preserve relative indentation for nested sub-items (e.g., `"Search (secret doors)"` indented under `"Search"`), leave section headers at their current left edge (naturally indenting body text relative to headers), and leave structured card/grid widgets (`Abilities`, `AC`, `HP`, `Saves`, `Attacks`) on their own layouts.

### Feature-Keyed Deferred ACF Trades & Benefit-Now-Pay-Later Semantics
- **Key deferred trades by feature, not class level**: Replace the required `target_class_level` on `DeferredFeatureReplacement` with feature-ID matching so deferred trades fire whenever the class actually grants the target feature (avoiding hardcoded level tables and supporting class-agnostic or multi-class ACFs). Match the **next** future occurrence by default, with an explicit opt-in for **"all future occurrences"** (e.g., trading all future Fighter/Wizard bonus feats or full scaling chains).
- **Graceful skip when the future feature never arrives**: Allow taking an ACF with a deferred trade even if the character will never receive that future feature (whether by multiclassing out or because a Class Variant / Substitution Level omits it); simply skip that deferred swap (neither removing the feature nor granting its swapped benefit) instead of invalidating and auto-pruning the entire originating ACF.
- **Open investigation — benefit-now-pay-later ACFs** (to research & `/grill-me` when tackling): Determine how ACFs that grant an upfront benefit in exchange for a deferred cost (e.g., *Shadow Shaper* / *Social Proficiency* granting Wizard class skills at 1st level in exchange for 5th/10th/15th/20th bonus feats) should behave if a character never takes the deferred class level or if a Substitution Level removes the deferred cost.
- **Open design question — multi-ACF conflicts**: Decide how two ACFs claiming the same future feature on the same class should interact (e.g., hard-blocking the second ACF vs. letting selection order consume the feature).
- **ADR sync**: Update [ADR-0036](docs/adr/0036-class-modification-pipeline-and-schema.md) once the revised deferred-trade model is finalized.

### Grouped Swap Container Cards on `LevelDetailsControl`
- **Separate swap header + undo from feature cards**: In the Class Features column on `LevelDetailsControl`, render every applied ACF and CFV that grants one or more `ClassFeature`s at that level as a grouped container card wrapping a dedicated swap header (`<replaced feature(s) / trait(s)> → <Mod Name>`, optional `⚠` badge, and a single `↩` undo button) around all of its gained `ClassFeatureSlotCard`s. This eliminates the awkward split where only the first gained feature shows a strikethrough header and additional gained features appear detached.
- **Simplify `ClassFeatureSlotCard`**: Remove inline strikethrough replacement headers and per-card `↩` undo buttons from `ClassFeatureSlotCard`, keeping it a pure feature card (retaining inline choice pills and the quiet `⇄ Swap` trigger when eligible for further swapping).
- **Zero-feature & deferred swaps**: Keep zero-feature trait-only swaps (such as *Skilled City-Dweller* or *Shadow Shaper* at Wizard 1) in the existing top strip alongside the `class-level trades …` trigger. Render later-level deferred swaps with the same grouped container card pattern (dashed steel accent, `via <Mod> (<Class> <Level>)` header, no local `↩` undo) wrapping their deferred gained feature cards.
- **Complete picker card subheaders**: Update `PickerCoordinator` so ACF/CFV picker card subheaders list *all* replaced targets (same-level features, proficiencies, class skills, and deferred targets) rather than omitting non-feature/deferred targets whenever `replaces_features` is non-empty.
- **ADR sync**: Update [ADR-0036](docs/adr/0036-class-modification-pipeline-and-schema.md) Section 7 to reflect the grouped container card UI.

---

## Tier 1: Odric & Core UX Priorities

Features required for the author's primary active character, alongside immediate core dashboard and ledger UX improvements prioritized alongside them.

### Level 7: Traditional Spellcasting
- **[ODRIC 7] Vancian Spellcasting System**:
  - Support both prepared (Cleric, Wizard) and spontaneous (Sorcerer, Favored Soul) spellcasting.
  - Tracking spell slots per day by spell level, spells known/prepared, and casting consumption.
  - Derived caster level calculations and spell save DC stats.
  - Crafting feats have "Caster level: xth" as text; make them real prerequisites

### Level 9: Ability Substitutions
- **[ODRIC 9] Ability-Substitution Effects**:  Implement Deepwarden.
  - Mechanism to tell a statistic: *"when computing value V, if you would add the value of X, instead add the value of Y"*.
  - This should actually swap which value is added, not subtract out one and add the other.
  - Implementation for Deepwarden 2's *Stonewarden* ("CON replaces DEX to AC"): V = AC, X = DEX to AC, Y = CON bonus.
  - When reporting explanation tooltips, reflect the substitution cleanly (e.g. *Weapon Finesse* substituting DEX for STR should show DEX in the explanation)

### Level 12: Spell Casting-Time Alterations
- **[ODRIC 12] Casting Time Modifiers**:
  - Support feats and effects that modify action requirements for casting spells (e.g., *Battle Blessing* reducing standard/full-round Paladin/divine spells to swift/standard actions).

### Level 13: Subsystem-Advancing Prestige Classes
- **[ODRIC 13] Hybrid Prestige Class Progression**:
  - Support prestige classes that advance subsystem progression without advancing base class features (e.g., *Ruby Knight Vindicator* advancing both divine spellcasting and martial maneuvers).
  - Account for specialized advancement rules (maneuvers progressing by formula vs. spellcasting progressing at standard caster level rates).

### Level 18: Shield Bashing & Defense Tradeoffs
- **[ODRIC 18] Shield Bash AC Penalty & Usage Modes**:
  - Bashing with a shield loses its shield bonus to AC *"until your next action (usually until the next round)"*.
  - Support feats that waive this penalty (*Improved Shield Bash*).
  - Controller/UX state indicating whether a shield is currently wielded defensively or used offensively as an off-hand weapon (analogous to tower shield total cover vs. AC bonus).

### Low-Priority Odric / Binder Mechanics
- **[ODRIC] Vestige Special Requirements**:
  - Store and display special requirements for binding vestiges in the Pact Magic / vestiges interface (e.g. alignment constraints, environmental conditions, or situational binding penalties from *Tome of Magic*).
- **[ODRIC] Vestige Influence Penalties & Defiance Tracking**:
  - Model vestige influence requirements as directives rather than hard compulsions (*Tome of Magic* p. 10). Phrasing like "must" or "can't" functions as a law with penalties for violation; binders remain free-willed and can willingly choose to disobey ("cannot or will not").

---

## Tier 2: Current Party Members

Features required to support the other players in the active gaming group.

### Dragonfire Adept Subsystems
- **Draconic Invocations**:
  - At-will spell-like abilities categorized by grade: *Least*, *Lesser*, *Greater*, *Dark*.
  - Sustained 24-hour self-buffs (*Endure Exposure*, *See the Unseen*, *Draconic Knowledge*) as active toggles.
  - At-will utility invocations (*Voracious Dispelling*, *Chilling Fog*).
- **Breath Weapon & Breath Effects**:
  - Breath weapon damage scaling and save DC calculation (10 + 1/2 level + CON modifier).
  - Breath effects modifying energy type or applying status conditions (e.g. *Frost Breath*, *Slow Breath*).

### Multi-Character Scoping & Isolation
- **Strict Local Isolation**:
  - By default, all effects apply to and read from only the character they are hosted on.
  - Cross-character interactions (such as Draconic Auras, Marshal minor/major auras, Bardic Music, or shared party buffs) must require explicit scoping to prevent cross-sheet state pollution.

### Encounter & Party Tracking (DM Short-Term Roadmap)
- **Synchronized Combat Clock**: Encounter runner tracking multiple combatants (player sheets and lightweight monster trackers) advancing against a shared `Timeline` clock.
- **Party Oversight Dashboard**: At-a-glance DM summary of party passive skills (Listen/Spot/Sense Motive/etc), saves, active ACs, current HP/conditions, and remaining daily resources.
  - This dashboard needs to let the DM just enter this information, since connectivity is very far future.

### Combining Magic Items
- The rules let you put two "items" on the same item.  There are pricing rules here too, which if we have already implemented purchasing, we will need to account for.

---

## Tier 3: Alth & High-Priority Usability

Features tagged specifically for the character Alth, alongside high-priority custom authoring tools.

### Item purchasing
  - items.json needs to know the cost of each item
  - Let the player "buy" an item to a specific location, which will both add it to that location, and register a gp transaction subtracting its cost
  - UI considerations: Perhaps the character paid a different cost; it shouldn't be annoying to change it

### In-App Effect Authoring (High Priority)
  - In-app UI system for defining new arbitrary effects (structured fields/dropdowns vs. natural language parser converting phrases like `"+1 morale to attack rolls"` into concrete effects).
  - Foundational effect generation layer that unblocks custom item, feat, class, and race authoring.

### Template text tooltips
  - When rendering a text effect, the system uses variable substitution to replace text in double curly braces with the corresponding statistic value.
    - Visually indicate such values in some way (we can iterate on possibilities; dotted underline, bold, alternative color, alternative font, some combination of these and others)
    - When hovering specifically that value, show a tooltip with the name of the stat, and the explanatory text of how that stat value was derived

### Searchable rules reference
  - docs/rules is a big pile of organized markdown files containing pure distilled rules text for the game.  Let the player search this as a rules reference in some way.  UI to be determined (/wayfinder this)

### [ALTH] Skill Tricks
  - Dedicated "tricks" skill mechanism that creates a slot for skill tricks.
  - `tricks.json` catalog modeling skill trick prerequisites and effects.

### [ALTH] Augment Crystals
  - Enable-don't-enforce crystal attachment: warn the user if attaching a crystal to an ineligible weapon/armor, but do not block the action.
  - Model crystals as `WeaponProperty Crystal` on `AttackMode`.
  - UI for attaching (drag crystal onto weapon) and detaching (right-click).

### [ALTH] Weapon Tags in JSON Data
  - Introduce `tags.json` to categorize weapons (e.g. `special monk weapon`, *Tome of Battle* discipline weapons like `shadow hand`, pseudo-light like `rapier`, `tripping`, `disarming`).

---

## Tier 4: General Engine, Usability, & Maintenance

Universal engine improvements, usability enhancements, sanity refactors, and long-term compendium goals.

### 4.1 Core Rules Engine & Mechanics

#### First-class content tagging
- Almost every piece of content that exists (classes, feats, subsystem elements, races, items, weapons, armor, properties) needs a "tags" property defined in the json, to be able to be referred to by various player choice vectors.  For example, when Martial Study asks the player to choose one of their "adept" classes, "adept" should be a tag on each of the three martial adept classes in classes.json.

#### Various rules systems need to use their prerequisites to drive consequences
- Prerequisites system needs to handle individual class features.  Making the effect of the feature conditional is not enough, because if you lose a feature due to not meeting its prerequisite, you lose any variant of it (e.g., a lawful barbarian can't rage, and also can't whirling frenzy)
- Feats whose prerequisites are broken should turn off (unless the prerequisite has been waived)
- Class prerequisites should warn when taking new levels

#### Alignment shifts
- Need a way to record an alignment shift, since the leveling restriction imposed by class prerequisites only applies at the time the level is taken.
- E.g., a nonlawful barbarian 1 experiences an alignment shift to lawful during level 1.  The level 1 class choice was legal and shouldn't get a warning badge.  Taking barbarian levels after the shift should produce a warning badge.  (This is in addition to losing access to rage, which is a separate thing.)

#### Ability typing (Na, Ex, Su, Sp, etc.)
  - Each "kind" of source (class feature, spell, feat, etc) should have a default type, which a particular instance can override.
  - The different ability types have different consequences; e.g., responding differently to an antimagic field or dispel magic.

#### Upgrade Effects
  - "Get [benefit]; if you already had [benefit], instead get [other benefit]" (e.g. Uncanny Dodge stacking into Improved Uncanny Dodge; Leraje vestige proficiency converting to +1 competence attack bonus if already proficient).

#### "Permanent Effects" tab
  - Lots of stuff in printed source materal (plus many DM rewards) produces an unattached permanent effect on your character:
    - Ability score tomes
    - Magical locations
    - DM-granted skill points/ranks, or hit points, or feats.
  - This thing is SUPER open ended design wise.  Making it parseable while also making it complete will be a challenge.

#### Variable Extra Dice
  - Variable extra damage dice scaling with level (Rogue sneak attack, Malphas sudden strike, scout skirmish).

#### Critical Characteristic Modifiers
  - Threat range increase (*Improved Critical*, *keen*), multiplier increase (*Deepwood Sniper*), confirmation roll bonus (*Bonecrusher* maneuver).

#### Natural Attacks, Unarmed Strikes, & Gauntlets
  - Effects generating natural attacks; races JSON specifying them.
  - Manufactured weapons vs. natural attacks (iteratives for manufactured; secondary natural attacks take -5, or -2 with Multiattack; held weapons precluding hand claws).
  - Inherent unarmed strike: remove `"unarmed strike"` from buyable `weapons.json` and auto-generate it as an inherent baseline attack (with an option to hide/toggle unarmed attacks to avoid flooding the sheet), while keeping `"unarmed strike"` selectable as a weapon target for feats, effects, and tags (e.g. *Weapon Focus*, *Power Attack*, discipline weapons).
  - Gauntlets as unarmed-strike modifiers: model a gauntlet as a wearable or armor-included modifier on unarmed strikes (letting them deal lethal rather than nonlethal damage, and potentially carrying masterwork/magic/special material properties), rather than a normal weapon equipped in hand.
  - Armor-included gauntlets: medium and heavy armor (except breastplate) automatically include gauntlets.
  - Open design question (to `/wayfinder` or `/grill-me` when tackling): non-magical gauntlets do not conflict with `Hands`-slot magic items and do not occupy a held weapon slot (you can still hold a weapon while wearing gauntlets), so gauntlet wearability/equipping needs a model distinct from both weapon slots and magic `Hands`-slot occupancy.

#### Non-Item Armor Properties & Derived Armor Statistics (Dragonscale Husk)
  - Keep `ItemAmount` for raw equipped gear, but promote `Armor weight` (effective armor weight category) and `max DEX bonus` into first-class derived `Statistic`s in `rules.json` (with floor/ceiling or min/max aggregation) so both equipped items and non-item effects can contribute uniformly.
  - Encode effective `Armor weight` as a 4-tier Statistic distinguishing `None (0) / Light (1) / Medium (2) / Heavy (3)` rather than conflating unarmored and light as `0`, allowing both encumbrance/medium-armor checks and unarmored checks (e.g., Monk) to read the same Statistic.
  - Migrate existing `rules.json`, `classes.json`, and `feats.json` consumers from `"item value"` to the new derived Statistics.
  - Complete *Dragonscale Husk* (*Dragon Magic*, p. 12) using these Statistics: treated as medium armor for speed/encumbrance and class features, max Dex `+2`, and an advisory "cannot wear other armor" warning (while keeping it *not* treated as armor for spells or abilities such as *magic vestment*).

#### Tower Shield Attack Penalty
  - Enforce official rule: Tower shields impose -2 on ALL attack rolls, not just the shield hand.

#### Formalize Immunities, DR, SR, and Energy Resistances
  - Convert text-only displays into structured rules pools where highest value applies.
  - SR pool (greatest number applies); Energy Resistance pools per energy type; DR pools keyed by overcoming condition (e.g., DR/magic, DR/evil, DR/--).
  - Each immunity should be listed separately instead of comma-separated.
  - Immunities, DR, SR, and resistances should have tooltips explaining their source (and potentially overlapping sources).

#### Creature Types, Subtypes, & Nonabilities
  - Formalize creature types and subtypes in the effect engine, referencing official core rules.
  - Support nonabilities (Construct/Undead CON, Vermin INT) with appropriate mathematical behaviors.

#### Multiform Support (Wild Shape, Polymorph, Hengeyokai)
  - Overwrite assigned ability scores (e.g., "Bear STR") via ability-substitution effects.
  - Handle forms ignoring level increments (RAW polymorph) by zeroing increment stats.
  - Base HP on normal CON using a separate "normal form CON" statistic.

#### Subsystems Framework Generalization
  - Unify resource-consuming subsystems (Psionics / Power Points, Mysteries, Truenaming) vs. effect-in-slot subsystems (Meldshaping / Soulmelds / Chakras / Essentia, Binders).
  - Warlock Subsystem (Deferred): Eldritch Blast attack routine modifications, Eldritch Essences (damage type and status riders), and Blast Shapes (range, burst, cone, chain).

#### Skills System Refinements
  - Support half-ranks for skills (`Character.skillRanks`, ranks text parsing).
  - Trained-only skills: grey out label when ranks equal zero.
  - Skill-like checks: Wild empathy, turning checks modeled as stats displayed under skills.
  - Skill point grant effects (Nymph's Kiss, Open Minded).
  - Cross-class cost alteration effects (Able Learner).
  - Class skill grant effects (Martial Study does this but locks it to feats -- prefactor, then implement e.g. Cleric domains).
  - Movement mode skill bonuses (Climb bonus from climb speed, Swim bonus from swim speed).
  - Rules-embedded situational bonuses (Hide bonuses while invisible).
  - Global skill effects: Effects affecting all skills (sickened, vestige defiance) should not trigger relevance for every skill; display centrally.
  - Space statistic (lookup table on creature size category).

#### Text-Appending Effects
  - Support effects that append additional rules clauses or text to existing text effe

#### Epic Base Attack & Save Bonus Mechanics
  - D&D 3.5 epic progression rules (level > 20): Track "non-epic class levels" to determine which levels contribute toward standard base attack bonus and base save bonus progressions versus epic attack bonus and epic save bonus progressions.

#### Esoteric Rules & Mechanics (Monkey Grip & Control Shape)
  - *Monkey Grip*: Support wielding weapons one size category larger than normal with a -2 attack roll penalty.
  - *Control Shape Skill*: Model Control Shape skill checks for afflicted and natural lycanthropes.

### 4.2 Dashboard & Combat UX

#### Comprehensive Effects View
  - "All Effects" inspector displaying active, inactive, and conditional effects with toggle overrides.
  - Display uncategorized text under Special Qualities.
  - Show/hide controllable parameters based on toggles (matching controllable flags).

#### Combat Movement & Conditions
  - Over heavy load: 0 speed, but if less than double heavy load, add "full-rd at-will: move 5 feet" under movement.
  - Multiline evade display (Darkstalker, Hide in Plain Sight).
  - Variable ActionResource recharge times (prompt for roll result).
  - Unscheduling actions (e.g. Expel Vestige unscheduling unbind actions).
  - Dedicated Aura section (after Senses before Languages). (What is this actually for, again?  Look through official sourcebooks for "Aura" lines in stat blocks, and evaluate whether this is actually needed, or if all the stuff they put here should be in other places.)
  - There's an effect that says "can't run or charge", which is categorized as Movement.  But, the "charging" box under Atk Options is not grayed out.  Make a way for effects to "disable" toggles on the UI -- that is, gray them out; enable-don't-enforce.  Look for other effects that should probably do this.

#### Choices in level details should be able to filter on almost anything  (/wayfinder)
- For example, the feat "Exotic Weapon Proficiency" currently defines its "choice" as "exotic weapon", and that choice list is hardcoded.  Instead, we should be able to say that its choice type is "weapon", and use a separate filter property on the choice to filter it down to weapons which have at least one AttackMode whose Proficiency is exotic.
- Best I can think of here is to store the raw json alongside every instance, and use that for filtering, but this seems very icky.

#### Character Building UX
  - Use `TableLayoutPanel` and `FlowLayoutPanel` for class levels and feats layout.
  - Tab order and keyboard navigation across dynamic controls.
  - Lock/unlock ability score assignment (starts locked on load, clickable to unlock/respec).
  - Support removing class levels, both by just straight removing it with no other effects, and by following the "level loss" procedure (e.g. set XP to midpoint of previous level).

### 4.3 Inventory, Equipment, & Wealth

#### Magic Item Merging
  - Combine two same-slot items with official 1.5× surcharge (e.g., *Torc of Displacement* + *Torc of Constitution*).

#### Weapon Properties Across Attack Modes
  - Report weapon modes (melee, second melee, thrown, projectile) and allow properties on specific modes of attack.
  - Allow adding weapon properties to shield bashes and armor spikes.

#### Item Usability & Descriptions
  - Add no-effect name-only items to inventory locations without requiring full catalog definitions.
  - View full item descriptions directly in the UI.

#### Ledger Presentation & Aesthetic Refinements
  - Re-investigate ledger presentation aesthetics (e.g., moving one or both timestamps to tooltips, adding show/hide toggles, or configurable date/time formatting options).

### 4.4 Content & Rules Data

#### Elven Weapon Proficiencies
  - Represent elf weapon proficiencies as effects rather than hardcoded specific feats (DCFS compliant).

#### Specific Feature Scaling
  - Savnok vestige DR scaling with Effective Binder Level.
  - Stunning Fist "per four levels" excluding non-class hit dice.

#### Downtime & Character Option Text Categories
  - Add "Downtime" or "Character Option" text effect category to support meta and out-of-combat feats (e.g. *Leadership*, *Improved Familiar*).

#### Naberius Faster Ability Healing Scheduled Actions
  - Convert Naberius's *Faster Ability Healing* from a passive text entry into scheduled sheet actions on the timeline.

#### Content Creation & House Rules Layer
  - In-app authoring for new items, classes, feats, and races (building upon Tier 3 in-app effect authoring).
  - Separate house rules from core rules; ability to save/load distinct house-rule sets per campaign.
  - Combine core and extended data definitions (load core $\to$ load extended $\to$ save sorted).
  - Contentious rules arbitration: allow users to configure campaign/DM preferences for ambiguous or contentious rules calls (e.g., vestige influence mandates vs. penalties).
  - Prerequisite waiving (depends on Tier 0.5 structured prerequisites): allow a campaign house-rule set to waive specific structured prerequisite clauses on a named feat, class, or ACF, or globally (e.g., waiving alignment prerequisites). Waived prerequisites suppress the `Warning Badge` while remaining inspectable (e.g., via tooltip or audit note). Per-character / per-slot DM fiat waivers remain separate on the character sheet (see Tier 0.5).

#### [BUG] Ghost Touch Weapon Text
  - Ensure ghost touch property text renders correctly in the attack/equipment summary

### 4.5 Project Architecture & Sanity

#### UI Namespaces
  - Fix namespaces for controls and forms moved into the `UI/` folder.

#### Dynamic Control Recycling
  - Eliminate `ClearDynamicControls` and implement the recycle pattern across all dynamic panels.

#### `IJsonable` Deserialization ([ADR-0008](docs/adr/0008-explicit-constructor-deserialization-and-schema-stability.md))
  - Deliberately retained explicit constructor-based parsing (`new T(JObject)`) and static factory methods over parameterless mutating `ReadJson` methods or reflection frameworks to preserve domain encapsulation, construction invariants, and schema stability. Closed [#83](https://github.com/rrwoods/PlayMore3.5/issues/83) as wontfix.

#### Unique Effect Identifiers
  - Remove effects by unique ID rather than name (avoiding accidental removal of unrelated same-named effects when swapping vestiges/items).

### 5 All The Content.

#### Preparation
  - Determine a content configuration data scheme that won't be totally insane once we implement 200+ classes and 3000+ spells (a single spells.json is not going to cut it)

#### The Stuff
  - all the content.  (this roadmap item will get broken out as I decide what order to tackle stuff in)