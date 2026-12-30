# PlayMore35

A dynamic character sheet and combat companion for running Dungeons & Dragons 3.5 Edition characters during live play.

## Language

### Philosophy & Roles

**Live Companion**:
An active, in-combat dashboard that tracks and calculates a character's fluid combat state during a live session.
_Avoid_: Character builder, offline planner, statblock viewer

**Encounter Tracker**:
A live session interface for managing multiple combatants, initiative order, rounds, and shared conditions simultaneously.
_Avoid_: Combat runner, battle manager

**Character Session**:
An isolated, autonomous runtime host managing an active character's live effect evaluation, timeline progression, inventory, and dynamic recalculations during play.
_Avoid_: Controller, character coordinator, character engine, subsystem registry

**Enable, Don't Enforce**:
The design principle that rules and constraints are advisory and calculative, never hard-blocking table fiat or house rules.
_Avoid_: Strict validation, hard enforcement, rule blocking

**Warning Badge**:
A non-blocking visual indicator alerting the player that a prerequisite or rule constraint is currently unmet without preventing the choice.
_Avoid_: Error badge, validation failure, blocker

**Validation Category**:
The structural taxonomy classification of a progression constraint (such as level gate, prerequisite, capacity, or source conflict) governing whether a warning can qualify for item-dependent advisory status.
_Avoid_: Warning type, validation type, constraint reason, error kind

### Rules & State

**System**:
An overarching rules engine, subsystem, or mechanic governing character creation, progression, calculations, or gameplay that provides generic interaction, choice, and lifecycle models.
_Avoid_: Engine, base system, core rules

**Content**:
A parameterized data instance cataloged within a system (such as a specific feat, class, race, skill, maneuver, spell, or item) that configures and instantiates systemic primitives.
_Avoid_: System data, rules data, game definitions

**Content Agnosticism**:
The architectural invariant requiring all systems code (core engine, subsystems, and UI presentation dialogs) and systems files to operate without referencing specific content names, IDs, or strings.
_Avoid_: Loose coupling, content independence, zero content literacy

**Systems File**:
A configuration or rules specification file (such as `rules.json`) that defines systemic statistics, formulas, modifier types, and global parameters without referencing content.
_Avoid_: Configuration file, rules catalog, settings file

**Content File**:
An immutable catalog file (such as `feats.json`, `classes.json`, `spells.json`, or `maneuvers.json`) containing definitions of specific content units that leverage systems.
_Avoid_: Rules file, system file, data dictionary

**Rules Catalog**:
An immutable repository of core and house rule definitions (races, classes, feats, items) shared read-only across character sessions.
_Avoid_: Rules cache, item database, game data

**Core Rules**:
The official 3.5e game rules and content definitions for stats, feats, classes, and items.
_Avoid_: Base system, engine defaults

**House Rules**:
Table-specific or campaign-specific modifications and homebrew definitions that override or extend core rules.
_Avoid_: Mod, patch, variant hack

**Rules Dysfunction**:
A mechanical contradiction, dead end, or unplayable edge case in official 3.5e rules-as-written (such as *Martial Study* granting an Initiator Level of 0 at character level 1) resolved by an explicit, human-approved correction that will be individually toggleable under future house rule settings.
_Avoid_: Bug, errata hack, balance patch, homebrew rule

**Implied Rule**:
A systemic 3.5e game principle or constraint not explicitly codified in a single operative passage of the core rulebooks, but whose existence is logically presupposed by explicit rules, exceptions, or consequences. Documented inline with parenthetical citations to supporting primary sources, functioning as an Environmental Fact once arbitrated.
_Avoid_: Unwritten rule, rule corollary, synthesized mechanic, table fiat

**Rule Parameter**:
A configurable systemic game constant or calculation formula (such as the death threshold) modeled as a first-class Statistic that may be customized by house rules.
_Avoid_: Engine constant, setting, hardcoding

**Environmental Fact**:
Observable ground truth discovered through local inspection of the repository, including committed source code, tests, rules data, and previously arbitrated citations recorded in the rules library. Finding environmental facts is exclusively the agent's job.
_Avoid_: Model pretraining memory, world knowledge, unverified assumption, unpopulated TODO stub

**Domain Specification**:
Definitive 3.5e game rules mechanics, content definitions, formulas, stacking constraints, and table fiat not yet recorded with a verified citation in the repository, arbitrated exclusively by the human maintainer via authoritative primary sources.
_Avoid_: Environmental fact, agent fact, recalled rule

**Rules Skeleton**:
A structured placeholder entry in `docs/rules/` defining the required metadata fields for an unarbitrated domain specification before human verification.
_Avoid_: Checklist stub, TODO checkbox, rules stub

**Reference Entry**:
A fully populated, verified mechanical entry in `docs/rules/` providing complete environmental facts without task tracking syntax.
_Avoid_: Checked item, populated stub, rule entry

**Class Feature**:
A named, level-indexed capability granted by a character class (encompassing passive effects, toggles, choices, subsystem grants, or bonus feats) that can be replaced or modified by an **Alternative Class Feature**, **Class Feature Variant**, **Class Variant**, or **Substitution Level**.
_Avoid_: Class ability, class power, feature effect

**Class Variant**:
A mutually exclusive full-class or path-based alternative to a standard base class (such as *Unearthed Arcana* class variants like Cloistered Cleric or Totem Barbarian) that replaces multiple features as a package and/or modifies the class's core chassis (Hit Die, base bonuses, skill points, class skills, proficiencies, alignment, or spell list), and is explicitly incompatible with other Class Variants of the same class.
_Avoid_: Alternative class feature, class feature variant, substitution level, class archetype

**Alternative Class Feature**:
A modular opt-in class option (ACF) that trades one or more specific standard class features of a class for one or more unrelated features at the level(s) those features would normally be gained, without counting as the replaced feature and leaving the rest of the class unchanged. Compatible with **Class Variants** (and other ACFs) so long as the replaced feature(s) remain present.
_Avoid_: Alternate class feature, class variant, class feature variant, substitution level

**Class Feature Variant**:
A modular class option (CFV) that replaces a specific class feature with a modified version of that same feature that inherits or counts as the original feature (for prerequisites, feats, or scaling), leaving the rest of the class unchanged.
_Avoid_: Alternative class feature, class variant, substitution level

**Substitution Level**:
A level-specific class option tied to a race, organization, or theme that replaces the standard Hit Die, skill points, class skills, and/or class features for one or more designated levels of a base class without interrupting its progression.
_Avoid_: Class variant, alternative class feature, class feature variant

**Text-Trumps-Table Variant**:
A parallel selectable class definition created when a sourcebook's class feature text conflicts with its printed progression table (such as spellcasting advancement), allowing tables to choose either the text-as-written or table-intended progression.
_Avoid_: Errata hack, duplicate class, table override

**Content Reference**:
An alphabetically organized collection of **Reference Entries** and **Rules Skeletons** for a single content kind in `docs/rules/content/`, housed in one file or split across multiple **Alphabetical Volumes**.
_Avoid_: Content file, rules list, content directory

**Alphabetical Volume**:
A range-bounded markdown file (`<kind>-<start>-<end>.md`) in `docs/rules/content/` containing an alphabetically ordered slice of **Reference Entries** and **Rules Skeletons** for a single content kind, using the minimum letters needed to disambiguate `<start>` and `<end>` (and stripping a redundant kind-prefix such as `Ring of `, `Rod of `, or `Staff of ` only when it applies to the entire list).
_Avoid_: Content file, rules shard, alphabetical chunk, split file

**Sort Key**:
The normalized lowercase ASCII alphanumeric key (`a-z0-9`) derived from a `###` heading to order entries within and across **Alphabetical Volumes** and compute `<start>`/`<end>` filename tokens: strip trailing parenthetical/bracketed tags and leading `The ` (plus any redundant directory-wide kind-prefix), fold diacritics to ASCII, convert any trailing Roman numeral (`I`–`IX`) to its Arabic digit (e.g. `Summon Monster IX` → `summonmonster9`), and strip remaining non-alphanumeric characters.
_Avoid_: Volume key, normalized heading, sort token

**Character State**:
The personal saved data of a player character, including permanent choices, current inventory, and transient combat effects.
_Avoid_: Character build, profile, sheet state

**Physical State**:
The persistent, choice-derived character record—everything derived entirely and directly from player choices (identity, progression selections, subsystem slot contents and resource pools, inventory, equipped assignments, and active timeline effects).
_Avoid_: Derived state, cached stats, runtime snapshot

**Dynamic State**:
The transient, whole-cloth evaluation of a character's statistics, active effect pool, encumbrance, attack routines, subsystem capacities, and advisory warnings produced by applying game rules to Physical State.
_Avoid_: Physical state, character document, mutable cache

**Progression Choice**:
A character build selection made at a specific acquisition level (such as a feat, class level, martial maneuver, spell, or vestige) subject to level gating and prerequisite validation.
_Avoid_: Build choice, character option, level selection, build decision

**Class Feature Choice**:
A **Progression Choice** declared directly on a **Class Feature** (such as a cleric's domain, a wizard's school specialization, or a swordsage's discipline focus), whose selection can be referenced by effects and subsystem access rules.
_Avoid_: Feature option, class option, class pick

**Choice Binding**:
A semantic key-value entry published into **Dynamic State** by a resolved **Progression Choice**, recording the choice key, selected value, originating **Subsystem Source**, and **Acquisition Level** so effects, prerequisites, and subsystem access filters can query it either source-scoped or character-wide.
_Avoid_: Choice tag, global choice, choice variable, choice bucket

**Progression Slot**:
A named capacity receptacle during character progression (such as an advancement feat, racial bonus feat, class bonus feat, or gear grant) that holds a progression choice.
_Avoid_: Feat slot, build slot, bonus feat slot

**Progression Slot Key**:
An immutable value module identifying a progression or gear assignment receptacle (composed of slot kind, source, and level), decoupled from character progression state and acquisition level.
_Avoid_: Slot string, receptacle key, feat slot key

**Feat Assignment**:
A character build binding that assigns a specific feat and its associated inline choices to a progression slot.
_Avoid_: Feat choice entry, slot selection, feat record

**Progression Choice Context**:
An evaluative descriptor encapsulating acquisition level, choice domain, target source, and candidate value for uniform prerequisite and level-gate validation.
_Avoid_: Validation context, choice request, choice descriptor, validation parameters

**Acquisition Level**:
The character level at which a specific feat slot, class level, or capability was gained during character progression, determining temporal eligibility for prerequisites and non-progression grants.
_Avoid_: Feat level, grant level, slot level

**Level Snapshot**:
An evaluative character state projection truncated to a specific acquisition level, capturing class progression, ability increments, skill ranks, and prior build choices for determining temporal prerequisites and level gating.
_Avoid_: Level slice, historical character, build snapshot

**Prerequisite Set**:
A declarative, structured collection of prerequisite clauses attached to a cataloged game option (class, class variant, substitution level, ACF/CFV, feat, subsystem element, or class feature) evaluated uniformly without coupling to build-time or live-play consequences.
_Avoid_: Prerequisite string, prereq list, requirement spec

**Prose Prerequisite**:
A non-evaluable, prose-only prerequisite clause (such as a roleplaying mandate, campaign event, or unimplemented game mechanic) displayed to the player as informational without generating an unmet `Warning Badge`.
_Avoid_: Special prerequisite, text prerequisite, narrative requirement, uncheckable prereq

**Monster**:
A creature entity modeled using the unified Character representation, starting with Racial Hit Dice and capable of standard progression and advancement.
_Avoid_: NPC statblock, mob, monster definition

**Racial Hit Dice**:
Progression levels granted by a creature's monster type rather than a character class, determining base attack bonus, saves, and hit points.
_Avoid_: Monster levels, racial HD, creature levels

### Effects & Mechanics

**Statistic**:
A numeric or derived game value (such as an ability score, saving throw, armor class, or attack bonus) evaluated dynamically by the rules engine.
_Avoid_: Attribute, value

**Effect**:
A modular rules element that modifies one or more statistics, grants extra attacks, or conveys special capabilities.
_Avoid_: Buff, ability, feature

**Modifier**:
A discrete numeric adjustment to a statistic associated with a specific modifier type and source.
_Avoid_: Bonus, penalty, adjustment

**Modifier Type**:
The formal 3.5e categorization of a modifier (such as enhancement, morale, insight, or size) determining whether it stacks or overlaps.
_Avoid_: Bonus type, category, bonus category

**Toggle**:
A conditional state or switch that determines whether an effect or modifier is currently active.
_Avoid_: Switch, flag, condition

**Controllable Parameter**:
A user-editable numeric counter or input on the character sheet (such as damage taken, Power Attack investment, ability uses expended, or vestige defiance count) that feeds dynamically into effect and modifier evaluations.
_Avoid_: Rule parameter, stat input, counter

**Timeline**:
The sequential progression of combat rounds and game time that advances the duration of active effects and conditions.
_Avoid_: Clock, round manager

**Sheet Action**:
A discrete character mutation—instantaneous or scheduled over a duration—that alters controllable flags, parameters, subsystem slot states, or resource pools, automatically reverting duration-based changes upon expiration.
_Avoid_: Timed buff, event, scheduled job, command

**Persistent Sheet Action**:
A non-serialized sheet action projected dynamically by an active effect or subsystem that triggers continuously on recurring timeline events (such as round starts or turn boundaries) without being consumed or persisted to character state.
_Avoid_: Static trigger, permanent action, recurring job, tick hook

**Invocation**:
An at-will spell-like ability chosen from a fixed grade (least, lesser, greater, dark) that functions as an essence, shape, or sustained effect.
_Avoid_: Spell, SLA, magic trick

**Attack**:
A discrete offensive action evaluated with a single attack roll bonus, threat range, damage dice, and critical multiplier.
_Avoid_: Strike, swing, blow, attack step, attack roll

**Attack Routine**:
An automatically generated combat sequence (such as a single attack, full iterative progression, or two-weapon fighting sequence) evaluated from currently equipped weapons.
_Avoid_: Attack macro, custom attack, attack combo

**Action Economy**:
The categorization, advisory per-turn availability tracking, and visual highlighting of abilities by action cost (standard, move, swift, immediate, full-round, free) without turn-expenditure hard locks.
_Avoid_: Action lock, turn budget

### Subsystems & Resources

**Subsystem Verb**:
An elemental slot state transition, element execution, or resource pool operation provided by the subsystem engine, or a named composite operation configured by a subsystem or class feature.
_Avoid_: Subsystem action, engine mutation, custom recovery

**Subsystem Step**:
A discrete atomic action unit within a subsystem verb sequence or sheet action, specifying a slot transition, resource pool operation, element verb invocation, slot assignment, or nested sheet action.
_Avoid_: Subsystem transition, pool operation, verb step, subsystem instruction

**Slot State**:
The current lifecycle condition of a subsystem slot (such as Unreadied, Withheld, Available, or Expended for maneuvers, or Good Pact, Poor Pact, or Empty for pact magic) governed by the subsystem's state machine.
_Avoid_: Slot status, slot mode

**Subsystem Source**:
The class, feat, or creature origin of a character's subsystem capabilities (such as Warblade, Binder, or Feats), governing progression access, capacity statistics, and source-specific verbs like readying and recovery.
_Avoid_: Source partition, subsystem origin

**Subsystem State Machine**:
The formal finite set of valid lifecycle states and allowed transitions for a subsystem slot group.
_Avoid_: Slot lifecycle, state graph, status machine

**Subsystem**:
An encapsulated magic or martial discipline (such as Pact Magic, Martial Maneuvers, Vancian Spellcasting, or Meldshaping) governed by specialized preparation, selection, or recovery mechanics.
_Avoid_: System, subsystem engine, magic system, subsystem registry

**Subsystem Element**:
A discrete catalogable unit within a subsystem or catalog-only element collection (such as a feat, spell, martial maneuver, psionic power, vestige, soulmeld, invocation, mystery, or utterance) that a character can acquire as a progression choice, learn, prepare, ready, bind, shape, or activate. May be shortened to *Element* when the subsystem context is clear.
_Avoid_: Subsystem thing, subsystem ability, subsystem option, subsystem feature

**Level Gating**:
The dynamic calculation of the maximum accessible subsystem element tier (such as maximum maneuver level, spell circle, or vestige grade) derived from progression or grant statistics (such as initiator level or caster level), declared in subsystem configuration.
_Avoid_: Level cap, tier limit, spell level cap, access ceiling

**Progression Access**:
Eligibility for subsystem elements acquired through a character's class progression, bounded by level gating and class or discipline lists.
_Avoid_: Class access, standard access, normal progression

**Non-Progression Access**:
Eligibility for specific subsystem elements granted outside normal class progression (such as via feats or special class features) that bypasses or modifies standard class or discipline restrictions, while remaining subject to level gating.
_Avoid_: Exception grant, direct grant, bonus access

**Subsystem Slot**:
A discrete assignment receptacle within a subsystem (such as a vestige bind slot or maneuver slot) holding an assigned subsystem element.
_Avoid_: Bind slot, maneuver slot, slot

**State Capacity**:
A declarative numeric limit governing the maximum number of slots within a subsystem slot group that may concurrently occupy a specific slot state or set of states (such as readied maneuvers or active stances).
_Avoid_: Readied capacity, active stance limit, state limit

**Resource Pool**:
A quantitative allocation of consumable or replenishable subsystem units (such as spell slots per day, power points, or essentia).
_Avoid_: Resource, pool, spell pool

**Vestige Influence**:
A personality quirk and behavioral requirement imposed by a bound vestige during a poor pact, whose defiance incurs cumulative penalties until the pact ends.
_Avoid_: Bad pact effect, vestige penalty, pact flaw

**Sublime Way**:
The martial combat subsystem encompassing maneuvers and stances, classified into nine disciplines and accessed through initiator level.
_Avoid_: Blade magic, combat magic, sword spells

**Maneuver**:
A discrete extraordinary or supernatural combat action (boost, counter, or strike) initiated by a martial adept and temporarily expended until recovered.
_Avoid_: Spell, combat trick, special attack

**Stance**:
A continuous martial combat posture initiated as a swift action that provides ongoing benefits until replaced or rendered helpless; counts as a maneuver solely for prerequisites and level access.
_Avoid_: Maneuver, mode, aura, sustained spell

**Maneuvers Known**:
The permanent repertoire of Sublime Way martial maneuvers learned through class progression or feats, eligible for preparation as readied maneuvers.
_Avoid_: Known slots, maneuver deck, spellbook

**Feat-Sourced Maneuver**:
A martial maneuver or stance acquired through non-progression access (such as the *Martial Study* or *Martial Stance* feat) that permanently binds either to an adept initiator source or to the general `"Feats"` pseudo-source, and cannot be exchanged through class-level retraining.
_Avoid_: Feat maneuver, bonus maneuver, extra maneuver

**Readied Maneuver**:
A known maneuver prepared during out-of-combat practice, meditation, or exercise, available for tactical initiation in combat.
_Avoid_: Prepared spell, memorized maneuver

**Granted Maneuver**:
A readied Crusader maneuver randomly dealt from the withheld deck into the active combat hand, available for immediate initiation.
_Avoid_: Drawn card, active maneuver, readied slot

**Withheld Maneuver**:
A readied Crusader maneuver currently remaining in the draw deck that cannot be initiated until dealt into the granted hand.
_Avoid_: Deck card, unready maneuver

**Expended Maneuver**:
A readied maneuver that has been initiated in combat and rendered unavailable until refreshed through a recovery routine or encounter reset.
_Avoid_: Spent card, tapped maneuver, exhausted slot

**Initiator Source**:
The class or feat origin of a character's Sublime Way capabilities (such as Warblade, Crusader, Swordsage, or Feats), governing progression access, initiator level, and recovery routines.
_Avoid_: Adept class, class partition, maneuver group

**Maneuver State**:
The current in-combat lifecycle condition of a known martial maneuver: Unreadied, Withheld, Available, or Expended.
_Avoid_: Maneuver status, card state

**Maneuver Type**:
The mechanical category of a Sublime Way martial power: Strike, Boost, Counter, Stance, or Other.
_Avoid_: Action type, maneuver category

### Inventory & Equipment

**Equipped Item**:
An item assigned to a body slot or held in hand that actively projects its effects, modifiers, and properties onto the character.
_Avoid_: Worn gear, active item

**Slot Kind**:
A category of body or held receptacle required by an item definition (such as `Ring`, `Head`, or `Body`), independent of how many specific slots of that kind a character possesses.
_Avoid_: Item slot, body slot, slot type

**Equipment Slot**:
A specific equippable receptacle on a character (such as `Ring 1`, `Ring 2`, `Primary Hand`, or `Armor`), mapped to a **Slot Kind** where applicable.
_Avoid_: Specific slot, gear slot, worn slot

**Carried Item**:
An item stored in an inventory location that contributes to total encumbrance weight and wealth without projecting active effects.
_Avoid_: Stored item, unequipped gear, packed item

**Inventory Location**:
A designated storage container or partition (such as a backpack, belt pouch, or saddlebag) holding carried items.
_Avoid_: Container, bag, storage bin

**Carrying Capacity**:
The maximum weight thresholds (Light, Medium, and Heavy load) a character can carry based on Strength and size, determining encumbrance penalties.
_Avoid_: Weight limit, max weight, load cap

**Total Load**:
The combined weight of all equipped items and counted carried items currently borne by the character.
_Avoid_: Total weight, carried weight, encumbrance weight

**Load Category**:
The weight-based encumbrance tier (**Light**, **Medium**, **Heavy**, or **Overloaded**) determined by comparing Total Load against Carrying Capacity thresholds.
_Avoid_: Encumbrance level, load tier, weight class

### Ledgers & Progression

**GP Transaction**:
A recorded adjustment to a character's gold piece wealth, tracking amount, description, in-game timeline time, and real-world date.
_Avoid_: Gold transaction, coin entry, money transfer

**XP Session Log**:
A recorded experience point grant or deduction associated with a play session, tracking amount, description, in-game timeline time, and real-world date.
_Avoid_: XP transaction, session entry, XP grant

**Round Zero**:
The fictional campaign date and time corresponding to round zero on a character's timeline, anchoring all in-game timestamps.
_Avoid_: Campaign epoch, base timestamp, start clock

**In-Game Time**:
The fictional campaign date and time on a character's active timeline.
_Avoid_: Clock time, game round time

**Real-World Date**:
The calendar date when a tabletop session or transaction took place in reality.
_Avoid_: Wall clock time, session timestamp, real timestamp

### UI & Presentation

**Subsystem UI Provider**:
A subsystem-owned presentation component implementing `ISubsystemUI` that provides dedicated host tabs, instantiates composable element pickers, and reports active character status.
_Avoid_: Subsystem UI manager, UI controller, tab provider

**Docked Picker**:
A reusable bottom-docked drawer (`PickerDrawerControl`) that renders selectable `Element Card`s with search and facet filtering, delivering the chosen option to the active progression slot or sub-choice.
_Avoid_: Element selector, picker dialog, choice modal, composable element picker

**Element Card**:
A `UserControl` representing either a `Progression Slot` (with its current selection, inline sub-choice triggers, clear affordance, and `Warning Badge`) or a selectable option inside a `Docked Picker`.
_Avoid_: Element receptor, slot box, choice field, selection target

**Subsystem UI Host**:
A minimal host seam (`ISubsystemUIHost`) provided by the main form to dedicated subsystem tabs for triggering recalculation, effect refreshes, and timeline refreshes without leaking form internals.
_Avoid_: Form seam, host controller, main form adapter

