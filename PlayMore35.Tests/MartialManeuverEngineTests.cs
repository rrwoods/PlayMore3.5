using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Tests {
    [TestClass]
    public class MartialManeuverEngineTests {

        private static SubsystemElement CreateManeuver(string name, string discipline, int level, string type = "Strike", int prereqCount = 0) {
            var elem = new SubsystemElement {
                Name = name,
                Type = type
            };
            elem.SetProperty("discipline", discipline);
            elem.SetProperty("level", level);
            elem.SetProperty("prerequisiteCount", prereqCount);
            return elem;
        }

        private static (SubsystemEngine engine, SubsystemState state) CreateMartialEngine(params SubsystemElement[] maneuvers) {
            var catalog = new FakeRulesCatalog(maneuvers);
            if (maneuvers == null || maneuvers.Length == 0) {
                catalog.BuildMartialManeuversSubsystem();
            }
            var engine = new SubsystemEngine(catalog.GetSubsystem("martial_maneuvers"));
            return (engine, new SubsystemState());
        }

        private static (SubsystemEngine engine, SubsystemState state, SubsystemEnvironment env) CreateMartialEngineWithEnv(
            IRulesCatalog catalog,
            EffectPool effects,
            Character? character = null) {
            if (catalog is FakeRulesCatalog fake && fake.GetSubsystem("martial_maneuvers") == null) {
                fake.BuildMartialManeuversSubsystem();
            }
            var engine = new SubsystemEngine(catalog.GetSubsystem("martial_maneuvers"));
            var env = new SubsystemEnvironment(effects: effects, character: character, catalog: catalog);
            return (engine, new SubsystemState(), env);
        }

        private static void SetStat(EffectPool pool, string statName, int value) {
            if (!pool.stats.ContainsKey(statName)) {
                pool.AddStat(new Statistic(statName));
            }
            pool.AddEffect(new Effect($"Base {statName}").AddModifier(statName, new Modifier(value, ModifierTypes.UNTYPED)));
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void ManeuversSlotGroup_DefinesFourCanonicalStates() {
            var catalog = new GameRulesCatalog();
            var def = catalog.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(def);
            Assert.IsTrue(def.SlotGroups.ContainsKey("maneuvers"));
            Assert.IsFalse(def.SlotGroups.ContainsKey("readied"));
            CollectionAssert.AreEquivalent(
                new[] { "unreadied", "withheld", "available", "expended" },
                def.SlotGroups["maneuvers"].States.Select(s => s.ToLowerInvariant()).ToArray());
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void SubsystemSlot_TracksReadiedAndStanceState() {
            var unreadied = new SubsystemSlot("Steel Strike", "unreadied", "Warblade");
            Assert.AreEqual("unreadied", unreadied.State);

            var available = new SubsystemSlot("Steel Strike", "available", "Warblade");
            Assert.AreEqual("available", available.State);

            var expended = new SubsystemSlot("Steel Strike", "expended", "Warblade");
            Assert.AreEqual("expended", expended.State);

            var withheld = new SubsystemSlot("Steel Strike", "withheld", "Crusader");
            Assert.AreEqual("withheld", withheld.State);
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void SubsystemSlot_Readied_SerializesAndDeserializes_Cleanly() {
            var slot = new SubsystemSlot("Iron Heart Surge", "available", "Warblade");
            var json = (JObject)slot.ToJson();

            Assert.AreEqual("Iron Heart Surge", (string)json["element"]);
            Assert.AreEqual("available", (string)json["state"]);
            Assert.AreEqual("Warblade", (string)json["source"]);

            var restored = new SubsystemSlot(json);
            Assert.AreEqual("Iron Heart Surge", restored.Element);
            Assert.AreEqual("available", restored.State);
            Assert.AreEqual("Warblade", restored.Source);
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void SubsystemSlot_Stance_SerializesAndDeserializes_Cleanly() {
            var slot = new SubsystemSlot("Punishing Stance", "active", "Warblade");
            var json = (JObject)slot.ToJson();

            Assert.AreEqual("Punishing Stance", (string)json["element"]);
            Assert.AreEqual("active", (string)json["state"]);

            var restored = new SubsystemSlot(json);
            Assert.AreEqual("Punishing Stance", restored.Element);
            Assert.AreEqual("active", restored.State);
        }

        // Source: Tome of Battle, pp. 38, 40
        [TestMethod]
        public void SubsystemEngine_ManagesKnownAndStanceSlots_AndTracksReadied() {
            var (engine, state) = CreateMartialEngine();
            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", "available", "Warblade");
            engine.AssignSlot(state, "maneuvers", 1, "Disarming Strike", "expended", "Warblade");
            engine.AssignSlot(state, "maneuvers", 2, "Iron Heart Surge", "unreadied", "Warblade");
            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "active", "Warblade");

            var wbReadied = engine.GetSlots(state, "maneuvers", "Warblade");
            Assert.AreEqual(2, wbReadied.Count(s => s != null && !string.IsNullOrEmpty(s.Element) && !string.Equals(s.State, "unreadied", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(1, engine.GetSlots(state, "stances", "Warblade").Count(s => s != null && string.Equals(s.State, "active", StringComparison.OrdinalIgnoreCase)));

            // JSON round-trip on SubsystemState
            var json = (JObject)state.ToJson();
            var restoredState = new SubsystemState(json);
            var (restoredEngine, _) = CreateMartialEngine();

            Assert.AreEqual("Steel Strike", restoredEngine.GetSlotElement(restoredState, "maneuvers", 0, "Warblade"));
            Assert.AreEqual("available", restoredEngine.GetSlotState(restoredState, "maneuvers", 0, "Warblade"));
            Assert.AreEqual("Disarming Strike", restoredEngine.GetSlotElement(restoredState, "maneuvers", 1, "Warblade"));
            Assert.AreEqual("expended", restoredEngine.GetSlotState(restoredState, "maneuvers", 1, "Warblade"));
            Assert.AreEqual("Iron Heart Surge", restoredEngine.GetSlotElement(restoredState, "maneuvers", 2, "Warblade"));
            Assert.AreEqual("unreadied", restoredEngine.GetSlotState(restoredState, "maneuvers", 2, "Warblade"));
            Assert.AreEqual("Punishing Stance", restoredEngine.GetSlotElement(restoredState, "stances", 0, "Warblade"));
            Assert.AreEqual("active", restoredEngine.GetSlotState(restoredState, "stances", 0, "Warblade"));
        }

        [TestMethod]
        public void SubsystemEngine_SlotLookupMethods_ReturnManeuversAndStances() {
            var (engine, state) = CreateMartialEngine();
            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", "available", "Warblade");
            engine.AssignSlot(state, "maneuvers", 1, "Iron Heart Surge", "unreadied", "Warblade");
            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "active", "Warblade");

            var allKnown = engine.GetSlots(state, "maneuvers", "Warblade").Where(s => s != null && !string.IsNullOrEmpty(s.Element)).Select(s => s.Element).ToList();
            Assert.AreEqual(2, allKnown.Count);
            Assert.IsTrue(allKnown.Contains("Steel Strike"));
            Assert.IsTrue(allKnown.Contains("Iron Heart Surge"));
            Assert.IsFalse(allKnown.Contains("Nonexistent"));

            var allStances = engine.GetSlots(state, "stances", "Warblade").Where(s => s != null && !string.IsNullOrEmpty(s.Element)).Select(s => s.Element).ToList();
            Assert.AreEqual(1, allStances.Count);
            Assert.IsTrue(allStances.Contains("Punishing Stance"));
            Assert.IsFalse(allStances.Contains("Nonexistent"));
        }

        [TestMethod]
        public void Subsystems_Maneuvers_RejectsNonCanonicalJsonPropertiesWithoutFallback() {
            // SubsystemElement: actionType is canonical, action is non-canonical fallback
            var badManeuverJson = new JObject(
                new JProperty("name", "Test Strike"),
                new JProperty("action", "standard")
            );
            var maneuver = new SubsystemElement(badManeuverJson);
            Assert.AreEqual("", maneuver.GetProperty<string>("actionType", ""));

            var canonicalManeuverJson = new JObject(
                new JProperty("name", "Test Strike"),
                new JProperty("actionType", "standard")
            );
            var canManeuver = new SubsystemElement(canonicalManeuverJson);
            Assert.AreEqual("standard", canManeuver.GetProperty<string>("actionType"));

            // SubsystemSlot: element is canonical, name/maneuverName are non-canonical
            var badSlotJson = new JObject(new JProperty("maneuverName", "Steel Strike"));
            var slot = new SubsystemSlot(badSlotJson);
            Assert.AreEqual("", slot.Element);

            // CharacterClass: subsystems.martial_maneuvers is canonical, root martial_maneuvers is non-canonical fallback
            var classJson = new JObject(
                new JProperty("name", "TestClass"),
                new JProperty("prerequisites", ""),
                new JProperty("hit die", 8),
                new JProperty("class skills", new JArray()),
                new JProperty("skill points", 2),
                new JProperty("base attack bonus", "SLOW"),
                new JProperty("base fort save", "SLOW"),
                new JProperty("base ref save", "SLOW"),
                new JProperty("base will save", "SLOW"),
                new JProperty("weapon proficiencies", new JArray()),
                new JProperty("armor proficiencies", new JArray()),
                new JProperty("shield proficiencies", new JArray()),
                new JProperty("class features", new JArray()),
                new JProperty("martial_maneuvers", new JObject(
                    new JProperty("stats", new JArray("maneuvers known:testclass"))
                ))
            );
            var cClass = new CharacterClass(classJson);
            Assert.IsFalse(cClass.Subsystems.ContainsKey("martial_maneuvers"));
        }

        // Source: Tome of Battle, p. 40
        [TestMethod]
        public void SubsystemState_PreservesSourceIsolation_AndRoundTripsJson() {
            var (engine, state) = CreateMartialEngine();
            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", "available", "Warblade");
            engine.AssignSlot(state, "maneuvers", 0, "Crusader's Strike", "available", "Crusader");

            var json = (JObject)state.ToJson();
            var restoredState = new SubsystemState(json);
            var (restoredEngine, _) = CreateMartialEngine();

            Assert.AreEqual("Steel Strike", restoredEngine.GetSlotElement(restoredState, "maneuvers", 0, "Warblade"));
            Assert.AreEqual("Crusader's Strike", restoredEngine.GetSlotElement(restoredState, "maneuvers", 0, "Crusader"));
            Assert.AreNotEqual(restoredEngine.GetSlotElement(restoredState, "maneuvers", 0, "Warblade"),
                               restoredEngine.GetSlotElement(restoredState, "maneuvers", 0, "Crusader"));
        }

        // Source: Tome of Battle, pp. 38, 39
        [TestMethod]
        public void SubsystemEngine_IsActive_EvaluatesAgainstSourceStats() {
            var catalog = new FakeRulesCatalog();
            catalog.BuildMartialManeuversSubsystem();
            var effects = new EffectPool(new Character());
            var (engine, state, env) = CreateMartialEngineWithEnv(catalog, effects);

            Assert.IsFalse(engine.IsActive(state, env));

            // Set maneuvers known:crusader = 1
            SetStat(effects, "maneuvers known:crusader", 1);
            Assert.IsTrue(engine.IsActive(state, env));
        }

        // Source: Tome of Battle, p. 39
        [TestMethod]
        public void SubsystemEngine_WiresCapacityAndLevelGating_ToCharacterStats() {
            var m1 = CreateManeuver("Steel Strike", "Iron Heart", 1);
            var m2 = CreateManeuver("Iron Heart Surge", "Iron Heart", 3);
            var stance = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var content = new FakeRulesCatalog(m1, m2, stance);

            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 3);
            SetStat(effects, "max maneuver level:warblade", 2);
            SetStat(effects, "stances known:warblade", 1);

            var (engine, _, env) = CreateMartialEngineWithEnv(content, effects);

            Assert.AreEqual(3, engine.GetSlotCapacity("maneuvers", "Warblade", env: env));
            Assert.AreEqual(2, engine.GetMaxLevel("maneuvers", "Warblade", env: env));
            Assert.AreEqual(1, engine.GetSlotCapacity("stances", "Warblade", env: env));
            Assert.AreEqual(2, engine.GetMaxLevel("stances", "Warblade", env: env));
        }

        // Source: Tome of Battle, p. 39
        [TestMethod]
        public void ValidateChoice_WarnsWhenLevelExceedsMaxManeuverLevel() {
            var m3 = CreateManeuver("Iron Heart Surge", "Iron Heart", 3);
            var content = new FakeRulesCatalog(m3);

            var effects = new EffectPool(new Character());
            SetStat(effects, "max maneuver level:warblade", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            var warnings = engine.ValidateChoice(state, null, "Iron Heart Surge", "Warblade", env: env);
            Assert.IsTrue(warnings.Any(w => w.Message.Contains("exceeds maximum maneuver level 2") && w.Category == ValidationCategory.LevelGate));
        }

        // Source: Tome of Battle, pp. 43-44
        [TestMethod]
        public void ValidateChoice_WarnsWhenDisciplinePrerequisitesNotMet() {
            var m1 = CreateManeuver("Steel Strike", "Iron Heart", 1);
            var m2 = CreateManeuver("Disarming Strike", "Iron Heart", 2, "Strike", prereqCount: 1);
            var content = new FakeRulesCatalog(m1, m2);

            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 3);
            SetStat(effects, "max maneuver level:warblade", 5);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            // Initially no Iron Heart maneuvers known -> warning
            var warnings = engine.ValidateChoice(state, null, "Disarming Strike", "Warblade", env: env);
            Assert.IsTrue(warnings.Any(w => w.Message.Contains("Requires 1 Iron Heart maneuver, but only 0 known") && w.Category == ValidationCategory.Prerequisite));

            // Learn Steel Strike -> prerequisite satisfied
            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", source: "Warblade", env: env);

            var satisfiedWarnings = engine.ValidateChoice(state, null, "Disarming Strike", "Warblade", env: env);
            Assert.IsFalse(satisfiedWarnings.Any(w => w.Message.Contains("Requires 1 Iron Heart")));
        }

        // Source: Tome of Battle, pp. 43-44
        [TestMethod]
        public void ValidateChoice_StancesCountTowardDisciplinePrerequisites() {
            var stance = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var m2 = CreateManeuver("Disarming Strike", "Iron Heart", 2, "Strike", prereqCount: 1);
            var content = new FakeRulesCatalog(stance, m2);

            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 2);
            SetStat(effects, "stances known:warblade", 1);
            SetStat(effects, "max maneuver level:warblade", 5);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            // Knowing Punishing Stance fulfills the 1 Iron Heart maneuver requirement
            engine.AssignSlot(state, "stances", 0, "Punishing Stance", source: "Warblade", env: env);

            var warnings = engine.ValidateChoice(state, null, "Disarming Strike", "Warblade", env: env);
            Assert.IsFalse(warnings.Any(w => w.Message.Contains("Requires 1 Iron Heart")));
        }

        // Source: Tome of Battle, p. 40
        [TestMethod]
        public void ValidateChoice_WarnsWhenLearnedUnderAnotherSource() {
            var m1 = CreateManeuver("Steel Strike", "Iron Heart", 1);
            var content = new FakeRulesCatalog(m1);

            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 2);
            SetStat(effects, "maneuvers known:crusader", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", source: "Warblade", env: env);

            // Attempting to learn Steel Strike under Crusader produces a cross-class duplicate warning
            var warnings = engine.ValidateChoice(state, null, "Steel Strike", "Crusader", env: env);
            Assert.IsTrue(warnings.Any(w => w.Message.Contains("already learned under source 'Warblade'") && w.Category == ValidationCategory.SourceConflict));
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void Validate_WarnsWhenReadiedCountExceedsCapacity() {
            var m1 = CreateManeuver("Steel Strike", "Iron Heart", 1);
            var m2 = CreateManeuver("Steely Strike", "Iron Heart", 1);
            var content = new FakeRulesCatalog(m1, m2);

            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 2);
            SetStat(effects, "maneuvers readied:warblade", 1);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", "available", "Warblade", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Steely Strike", "available", "Warblade", env: env);

            // Total readied is 2, capacity is 1
            var warnings = engine.Validate(state, env);
            Assert.IsTrue(warnings.Any(w => w.Contains("Warblade has 2 readied maneuvers, exceeding maximum of 1.")));
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void Character_Subsystems_DeserializesSubsystemState() {
            var character = new Character();
            character.name = "Test Martial Adept";
            var mState = new SubsystemState();
            mState.Slots["maneuvers"] = new List<SubsystemSlot> {
                new SubsystemSlot("Steel Strike", "available", "Warblade")
            };
            mState.Slots["stances"] = new List<SubsystemSlot> {
                new SubsystemSlot("Punishing Stance", "active", "Warblade")
            };
            character.Subsystems["martial_maneuvers"] = mState;

            // Serialize to JSON
            var json = (JObject)character.ToJson();
            Assert.IsNotNull(json["subsystems"]?["martial_maneuvers"]);

            // Restore from JSON
            var restored = new Character(json);
            Assert.IsTrue(restored.Subsystems.ContainsKey("martial_maneuvers"));
            Assert.IsInstanceOfType(restored.Subsystems["martial_maneuvers"], typeof(SubsystemState));

            var restoredState = restored.Subsystems["martial_maneuvers"];
            Assert.IsTrue(restoredState.Slots.ContainsKey("maneuvers"));
            Assert.AreEqual("Steel Strike", restoredState.Slots["maneuvers"][0].Element);
            Assert.AreEqual("available", restoredState.Slots["maneuvers"][0].State);
            Assert.AreEqual("Punishing Stance", restoredState.Slots["stances"][0].Element);
            Assert.AreEqual("active", restoredState.Slots["stances"][0].State);
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void ExpendVerb_TransitionsAvailableToExpended_AndRejectsNonAvailable() {
            var (engine, state) = CreateMartialEngine();
            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", "available", "Warblade");
            engine.AssignSlot(state, "maneuvers", 1, "Disarming Strike", "expended", "Warblade");
            engine.AssignSlot(state, "maneuvers", 2, "Iron Heart Surge", "unreadied", "Warblade");
            engine.AssignSlot(state, "maneuvers", 3, "Wall of Blades", "withheld", "Warblade");

            // Available succeeds and transitions to Expended
            var req0 = engine.ExecuteVerb(state, "expend", "maneuvers", 0, source: "Warblade");
            Assert.AreNotEqual(TimelineRefreshRequirement.None, req0);
            Assert.AreEqual("expended", engine.GetSlotState(state, "maneuvers", 0, "Warblade"));

            // Expended rejects
            var req1 = engine.ExecuteVerb(state, "expend", "maneuvers", 1, source: "Warblade");
            Assert.AreEqual(TimelineRefreshRequirement.None, req1);
            Assert.AreEqual("expended", engine.GetSlotState(state, "maneuvers", 1, "Warblade"));

            // Unreadied rejects
            var req2 = engine.ExecuteVerb(state, "expend", "maneuvers", 2, source: "Warblade");
            Assert.AreEqual(TimelineRefreshRequirement.None, req2);
            Assert.AreEqual("unreadied", engine.GetSlotState(state, "maneuvers", 2, "Warblade"));

            // Withheld rejects
            var req3 = engine.ExecuteVerb(state, "expend", "maneuvers", 3, source: "Warblade");
            Assert.AreEqual(TimelineRefreshRequirement.None, req3);
            Assert.AreEqual("withheld", engine.GetSlotState(state, "maneuvers", 3, "Warblade"));
        }

        // Source: Tome of Battle, p. 40
        [TestMethod]
        public void RecoverWarblade_RecoversAllExpendedManeuvers_PreservingUnreadied() {
            var (engine, state, env) = CreateMartialEngineWithEnv(new FakeRulesCatalog(), new EffectPool(new Character()));
            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", "expended", "Warblade");
            engine.AssignSlot(state, "maneuvers", 1, "Disarming Strike", "expended", "Warblade");
            engine.AssignSlot(state, "maneuvers", 2, "Iron Heart Surge", "unreadied", "Warblade");

            engine.AssignSlot(state, "maneuvers", 0, "Crusader's Strike", "expended", "Crusader");

            engine.ExecuteVerb(state, "recover", "maneuvers", source: "Warblade", env: env);

            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 0, "Warblade"));
            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 1, "Warblade"));
            Assert.AreEqual("unreadied", engine.GetSlotState(state, "maneuvers", 2, "Warblade"));

            // Crusader expended slot is unaffected (source isolation)
            Assert.AreEqual("expended", engine.GetSlotState(state, "maneuvers", 0, "Crusader"));
        }

        // Source: Tome of Battle, p. 40
        [TestMethod]
        public void RecoverSwordsage_RecoversSingleChosenManeuver() {
            var (engine, state, env) = CreateMartialEngineWithEnv(new FakeRulesCatalog(), new EffectPool(new Character()));
            engine.AssignSlot(state, "maneuvers", 0, "Burning Blade", "expended", "Swordsage");
            engine.AssignSlot(state, "maneuvers", 1, "Blistering Flourish", "expended", "Swordsage");
            engine.AssignSlot(state, "maneuvers", 2, "Shadow Jaunt", "unreadied", "Swordsage");

            engine.ExecuteVerb(state, "recover", "maneuvers", 0, source: "Swordsage", env: env);

            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 0, "Swordsage"));
            Assert.AreEqual("expended", engine.GetSlotState(state, "maneuvers", 1, "Swordsage"));
            Assert.AreEqual("unreadied", engine.GetSlotState(state, "maneuvers", 2, "Swordsage"));

            // Attempting to recover unreadied slot does not alter its state
            engine.ExecuteVerb(state, "recover", "maneuvers", 2, source: "Swordsage", env: env);
            Assert.AreEqual("unreadied", engine.GetSlotState(state, "maneuvers", 2, "Swordsage"));
        }

        // Source: Tome of Battle, pp. 38, 40
        [TestMethod]
        public void DealCrusader_DealsGrantedManeuversAvailable_AndRemainderWithheld() {
            var catalog = new FakeRulesCatalog();
            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:crusader", 6);
            SetStat(effects, "maneuvers granted:crusader", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(catalog, effects);

            engine.AssignSlot(state, "maneuvers", 0, "Crusader's Strike", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Vanguard Strike", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 2, "Stone Bones", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 3, "Charging Minotaur", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 4, "Leading the Attack", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 5, "Mountain Hammer", "unreadied", "Crusader", env: env);

            engine.SetRandom(new Random(42));
            engine.ExecuteVerb(state, "deal", "maneuvers", source: "Crusader", env: env);

            var crusaderSlots = engine.GetSlots(state, "maneuvers", "Crusader", env: env);
            var readied = crusaderSlots.Where(s => s != null && !string.IsNullOrEmpty(s.Element) && !string.Equals(s.State, "unreadied", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.AreEqual(5, readied.Count);

            int availableCount = readied.Count(s => string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase));
            int withheldCount = readied.Count(s => string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase));

            Assert.AreEqual(2, availableCount);
            Assert.AreEqual(3, withheldCount);
            Assert.AreEqual("unreadied", engine.GetSlotState(state, "maneuvers", 5, "Crusader", env));
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void AdvanceCrusaderTurn_GrantsOneWithheldManeuver_EachTurn() {
            var catalog = new FakeRulesCatalog();
            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:crusader", 5);
            SetStat(effects, "maneuvers granted:crusader", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(catalog, effects);

            engine.AssignSlot(state, "maneuvers", 0, "Crusader's Strike", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Vanguard Strike", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 2, "Stone Bones", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 3, "Charging Minotaur", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 4, "Leading the Attack", "expended", "Crusader", env: env);

            // Deal hand: 2 Available, 3 Withheld
            engine.SetRandom(new Random(42));
            engine.ExecuteVerb(state, "deal", "maneuvers", source: "Crusader", env: env);
            Assert.AreEqual(2, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(3, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase)));

            // Turn 1 advance grants 1 withheld maneuver
            engine.SetRandom(new Random(1));
            engine.ExecuteVerb(state, "advance_turn", "maneuvers", source: "Crusader", env: env);
            Assert.AreEqual(3, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(2, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase)));

            // Turn 2 advance grants another withheld maneuver
            engine.SetRandom(new Random(1));
            engine.ExecuteVerb(state, "advance_turn", "maneuvers", source: "Crusader", env: env);
            Assert.AreEqual(4, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(1, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase)));

            // Turn 3 advance grants final withheld maneuver
            engine.SetRandom(new Random(1));
            engine.ExecuteVerb(state, "advance_turn", "maneuvers", source: "Crusader", env: env);
            Assert.AreEqual(5, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(0, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void AdvanceCrusaderTurn_ReshufflesDeck_WhenWithheldPoolIsEmpty() {
            var catalog = new FakeRulesCatalog();
            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:crusader", 5);
            SetStat(effects, "maneuvers granted:crusader", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(catalog, effects);

            engine.AssignSlot(state, "maneuvers", 0, "Crusader's Strike", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Vanguard Strike", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 2, "Stone Bones", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 3, "Charging Minotaur", "available", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 4, "Leading the Attack", "available", "Crusader", env: env);

            // Pool currently has 0 withheld maneuvers
            Assert.AreEqual(0, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase)));

            // Advancing from empty withheld pool triggers deck reshuffle: 2 Available, 3 Withheld
            engine.SetRandom(new Random(42));
            engine.ExecuteVerb(state, "advance_turn", "maneuvers", source: "Crusader", env: env);

            Assert.AreEqual(2, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(3, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(0, engine.GetSlots(state, "maneuvers", "Crusader", env: env).Count(s => s != null && string.Equals(s.State, "expended", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Tome of Battle, pp. 38, 40
        [TestMethod]
        public void ResetEncounter_RestoresReadiedManeuversAcrossAllSources_AndRedealsCrusader() {
            var catalog = new FakeRulesCatalog();
            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 2);
            SetStat(effects, "maneuvers known:swordsage", 2);
            SetStat(effects, "maneuvers known:feats", 1);
            SetStat(effects, "maneuvers known:crusader", 6);
            SetStat(effects, "maneuvers granted:crusader", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(catalog, effects);

            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", "expended", "Warblade", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Iron Heart Surge", "unreadied", "Warblade", env: env);

            engine.AssignSlot(state, "maneuvers", 0, "Burning Blade", "expended", "Swordsage", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Shadow Jaunt", "available", "Swordsage", env: env);

            engine.AssignSlot(state, "maneuvers", 0, "Moment of Perfect Mind", "expended", "Feats", env: env);

            engine.AssignSlot(state, "maneuvers", 0, "Crusader's Strike", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Vanguard Strike", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 2, "Stone Bones", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 3, "Charging Minotaur", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 4, "Leading the Attack", "expended", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 5, "Mountain Hammer", "unreadied", "Crusader", env: env);

            engine.SetRandom(new Random(42));
            engine.ExecuteVerb(state, "reset_encounter", (SubsystemTarget?)null, env);

            // Warblade: Expended -> Available, Unreadied -> Unreadied
            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 0, "Warblade", env));
            Assert.AreEqual("unreadied", engine.GetSlotState(state, "maneuvers", 1, "Warblade", env));

            // Swordsage: Expended -> Available, Available -> Available
            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 0, "Swordsage", env));
            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 1, "Swordsage", env));

            // Feats: Expended -> Available
            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 0, "Feats", env));

            // Crusader: re-deals 5 readied into 2 Available, 3 Withheld; slot 5 remains Unreadied
            var crSlots = engine.GetSlots(state, "maneuvers", "Crusader", env: env);
            Assert.AreEqual(2, crSlots.Count(s => s != null && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(3, crSlots.Count(s => s != null && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(0, crSlots.Count(s => s != null && string.Equals(s.State, "expended", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual("unreadied", engine.GetSlotState(state, "maneuvers", 5, "Crusader", env));
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void ReadyManeuver_AndUnreadyManeuver_TransitionsSlotLifecycle() {
            var (engine, state, env) = CreateMartialEngineWithEnv(new FakeRulesCatalog(), new EffectPool(new Character()));
            engine.AssignSlot(state, "maneuvers", 0, "Steel Strike", "unreadied", "Warblade");
            engine.AssignSlot(state, "maneuvers", 0, "Crusader's Strike", "unreadied", "Crusader");

            // Ready warblade maneuver -> becomes Available
            engine.ExecuteVerb(state, "ready", "maneuvers", 0, source: "Warblade", env: env);
            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 0, "Warblade"));

            // Unready warblade maneuver -> returns to Unreadied
            engine.ExecuteVerb(state, "unready", "maneuvers", 0, source: "Warblade", env: env);
            Assert.AreEqual("unreadied", engine.GetSlotState(state, "maneuvers", 0, "Warblade"));

            // Ready crusader maneuver -> becomes Withheld
            engine.ExecuteVerb(state, "ready", "maneuvers", 0, source: "Crusader", env: env);
            Assert.AreEqual("withheld", engine.GetSlotState(state, "maneuvers", 0, "Crusader"));

            // Unready crusader maneuver -> returns to Unreadied
            engine.ExecuteVerb(state, "unready", "maneuvers", 0, source: "Crusader", env: env);
            Assert.AreEqual("unreadied", engine.GetSlotState(state, "maneuvers", 0, "Crusader"));
        }

        // Source: Tome of Battle, pp. 5, 38, 43
        [TestMethod]
        public void AdoptStance_SetsActive_AndClearsOtherStances_WhenDualStanceNotPermitted() {
            var stance1 = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var stance2 = CreateManeuver("Blood in the Water", "Tiger Claw", 1, "Stance");
            var stance3 = CreateManeuver("Hunter's Sense", "Tiger Claw", 1, "Stance");
            var content = new FakeRulesCatalog(stance1, stance2, stance3);

            var effects = new EffectPool(new Character());
            SetStat(effects, "stances known:warblade", 2);
            SetStat(effects, "stances known:swordsage", 1);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 1, "Blood in the Water", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 0, "Hunter's Sense", "inactive", "Swordsage", env: env);

            // Adopt warblade stance 0
            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Warblade", env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Warblade", env));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 1, "Warblade", env));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 0, "Swordsage", env));

            // Switch to swordsage stance 0 -> warblade stance 0 is cleared
            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Swordsage", env: env);
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 0, "Warblade", env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Swordsage", env));

            // Exit single stance
            engine.ExecuteVerb(state, "exit_stance", "stances", 0, source: "Swordsage", env: env);
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 0, "Swordsage", env));

            // Adopt again, then ExitAllStances
            engine.ExecuteVerb(state, "adopt_stance", "stances", 1, source: "Warblade", env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 1, "Warblade", env));
            engine.ExecuteVerb(state, "exit_all_stances", (SubsystemTarget?)null, env);
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 1, "Warblade", env));
        }

        // Source: Tome of Battle, pp. 5, 23, 38, 43
        [TestMethod]
        public void AdoptStance_PreservesBothActiveStances_WhenActiveStancesIsTwo() {
            var stance1 = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var stance2 = CreateManeuver("Blood in the Water", "Tiger Claw", 1, "Stance");
            var content = new FakeRulesCatalog(stance1, stance2);

            var effects = new EffectPool(new Character());
            SetStat(effects, "stances known:warblade", 2);
            SetStat(effects, "active stances", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 1, "Blood in the Water", "inactive", "Warblade", env: env);

            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Warblade", env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Warblade", env));

            // Adopting second stance with active stances = 2 does not clear first stance
            engine.ExecuteVerb(state, "adopt_stance", "stances", 1, source: "Warblade", env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Warblade", env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 1, "Warblade", env));
        }

        // Source: Tome of Battle, pp. 5, 23, 38, 40, 43
        [TestMethod]
        public void AdoptStance_CapsConcurrentActiveStancesAtTwo_UsingOldestFallback_WhenNoTargetSpecified() {
            var stance1 = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var stance2 = CreateManeuver("Blood in the Water", "Tiger Claw", 1, "Stance");
            var stance3 = CreateManeuver("Hunter's Sense", "Tiger Claw", 1, "Stance");
            var content = new FakeRulesCatalog(stance1, stance2, stance3);

            var effects = new EffectPool(new Character());
            SetStat(effects, "stances known:warblade", 3);
            SetStat(effects, "active stances", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 1, "Blood in the Water", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 2, "Hunter's Sense", "inactive", "Warblade", env: env);

            // Adopt stance 0
            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Warblade", env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Warblade", env));

            // Adopt stance 1 -> both active
            engine.ExecuteVerb(state, "adopt_stance", "stances", 1, source: "Warblade", env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Warblade", env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 1, "Warblade", env));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 2, "Warblade", env));

            // Adopt stance 2 -> oldest (stance 0) is deactivated, stances 1 and 2 remain active
            engine.ExecuteVerb(state, "adopt_stance", "stances", 2, source: "Warblade", env: env);
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 0, "Warblade", env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 1, "Warblade", env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 2, "Warblade", env));

            // Adopt stance 0 again -> oldest (stance 1) is deactivated, stances 2 and 0 remain active
            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Warblade", env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Warblade", env));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 1, "Warblade", env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 2, "Warblade", env));
        }

        // Source: Tome of Battle, p. 23
        [TestMethod]
        public void AdoptStance_WithExplicitReplacementTarget_ReplacesSpecifiedStance_WhenAtCapacity() {
            var stance1 = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var stance2 = CreateManeuver("Blood in the Water", "Tiger Claw", 1, "Stance");
            var stance3 = CreateManeuver("Hunter's Sense", "Tiger Claw", 1, "Stance");
            var content = new FakeRulesCatalog(stance1, stance2, stance3);

            var effects = new EffectPool(new Character());
            SetStat(effects, "stances known:warblade", 3);
            SetStat(effects, "active stances", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 1, "Blood in the Water", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 2, "Hunter's Sense", "inactive", "Warblade", env: env);

            // Adopt stances 0 and 1
            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Warblade", env: env);
            engine.ExecuteVerb(state, "adopt_stance", "stances", 1, source: "Warblade", env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Warblade", env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 1, "Warblade", env));

            // Adopt stance 2, explicitly choosing to replace stance 1 (rather than oldest stance 0)
            engine.ExecuteVerb(state, "adopt_stance", "stances", 2, null, "Warblade", new List<int> { 1 }, env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Warblade", env), "Stance 0 should remain active");
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 1, "Warblade", env), "Stance 1 was explicitly replaced");
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 2, "Warblade", env), "Stance 2 should now be active");
        }

        // Source: Tome of Battle, p. 23
        [TestMethod]
        public void AdoptStances_AdoptsBothStancesSimultaneously_ClearingPrevious() {
            var stance1 = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var stance2 = CreateManeuver("Blood in the Water", "Tiger Claw", 1, "Stance");
            var stance3 = CreateManeuver("Hunter's Sense", "Tiger Claw", 1, "Stance");
            var content = new FakeRulesCatalog(stance1, stance2, stance3);

            var effects = new EffectPool(new Character());
            SetStat(effects, "stances known:warblade", 3);
            SetStat(effects, "active stances", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 1, "Blood in the Water", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 2, "Hunter's Sense", "inactive", "Warblade", env: env);

            // Start in stance 2
            engine.ExecuteVerb(state, "adopt_stance", "stances", 2, source: "Warblade", env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 2, "Warblade", env));

            // Change both stances simultaneously in a single swift action
            engine.ExecuteVerb(state, "adopt_stance", "stances", null, null, "Warblade", new List<int> { 0, 1 }, env: env);
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 0, "Warblade", env));
            Assert.AreEqual("active", engine.GetSlotState(state, "stances", 1, "Warblade", env));
            Assert.AreEqual("inactive", engine.GetSlotState(state, "stances", 2, "Warblade", env));
        }

        // Source: ADR-0001
        [TestMethod]
        public void Validate_WarnsWhenActiveStancesExceedsCapacity() {
            var stance1 = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var content = new FakeRulesCatalog(stance1);

            var effects = new EffectPool(new Character());
            SetStat(effects, "stances known:warblade", 2);
            SetStat(effects, "active stances", 1);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "active", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 1, "Blood in the Water", "active", "Warblade", env: env);

            // Two active stances with active stances capacity of 1
            var warnings = engine.Validate(state, env);
            Assert.IsTrue(warnings.Any(w => w.Contains("Warblade has 2 active stances, exceeding maximum of 1.")));
        }

        // Source: Tome of Battle, pp. 5, 38, 43
        [TestMethod]
        public void ContributeEffects_ProjectsActiveStanceModifiers_AndIgnoresInactiveStances() {
            var stanceEffect = new Effect("Punishing Stance Effect")
                .AddModifier("AC", new Modifier(-2, ModifierTypes.UNTYPED));
            var stance = new SubsystemElement {
                Name = "Punishing Stance",
                Type = "Stance"
            };
            stance.SetProperty("discipline", "Iron Heart");
            stance.SetProperty("level", 1);
            stance.AddEffect("benefits", stanceEffect);
            var content = new FakeRulesCatalog(stance);

            var character = new Character();
            var effects = new EffectPool(character);
            SetStat(effects, "stances known:warblade", 1);
            SetStat(effects, "AC", 15);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects, character);

            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "inactive", "Warblade", env: env);

            // While inactive, ContributeEffects does not add stance modifier
            var pool = new EffectPool(character);
            SetStat(pool, "AC", 15);
            engine.ContributeEffects(state, pool, env);
            Assert.AreEqual(15, pool.GetStatValue("AC", null));

            // When adopted / active, ContributeEffects applies the -2 penalty
            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Warblade", env: env);
            var activePool = new EffectPool(character);
            SetStat(activePool, "AC", 15);
            engine.ContributeEffects(state, activePool, env);
            Assert.AreEqual(13, activePool.GetStatValue("AC", null));
        }

        // Source: Tome of Battle, pp. 42-45
        [TestMethod]
        public void ExpendVerb_SchedulesSheetActionForBoostAndCounter_AndExpiresOnTimelineAdvance() {
            var boostEffect = new Effect("Wind Stride Effect")
                .AddModifier("Land speed", new Modifier(10, ModifierTypes.ENHANCEMENT));
            var boost = new SubsystemElement {
                Name = "Wind Stride",
                Type = "Boost"
            };
            boost.SetProperty("discipline", "Desert Wind");
            boost.SetProperty("level", 1);
            boost.AddEffect("benefits", boostEffect);
            boost.Verbs["execute"] = new List<SubsystemStep> {
                new SubsystemStep(
                    type: "action",
                    action: new SheetAction { Name = "Wind Stride" }.Duration("1 round")
                )
            };
            var counter = CreateManeuver("Fire Riposte", "Desert Wind", 2, "Counter");
            counter.Verbs["execute"] = new List<SubsystemStep> {
                new SubsystemStep(
                    type: "action",
                    action: new SheetAction { Name = "Fire Riposte" }.Duration("1 round")
                )
            };
            var strike = CreateManeuver("Steel Strike", "Iron Heart", 1, "Strike");
            var content = new FakeRulesCatalog(maneuvers: new[] { boost, counter, strike }, inner: new GameRulesCatalog());
            content.BuildMartialManeuversSubsystem(new[] { boost, counter, strike });

            var character = new Character();
            character.classLevels[0] = "Warblade";
            var session = new CharacterSession(character, content);

            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 0, element: "Wind Stride", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 1, element: "Fire Riposte", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 2, element: "Steel Strike", source: "Warblade"));

            int baseSpeed = session.GetStatistic("Land speed").Value;

            // 1. Strike transitions to Expended without scheduling timeline action
            var strikeReq = session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 2, source: "Warblade"));
            Assert.AreNotEqual(TimelineRefreshRequirement.None, strikeReq);
            Assert.AreEqual("expended", session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 2, "Warblade")?.State);
            Assert.AreEqual(0, session.Timeline.ScheduledActionCount);

            // 2. Boost transitions to Expended and schedules SheetAction on Timeline
            var boostReq = session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Warblade"));
            Assert.AreNotEqual(TimelineRefreshRequirement.None, boostReq);
            Assert.AreEqual("expended", session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.State);
            Assert.AreEqual(1, session.Timeline.ScheduledActionCount);
            Assert.AreEqual(1, session.Timeline.GetScheduledActions(1).Count);
            var scheduledAction = session.Timeline.GetScheduledActions(1)[0];
            Assert.IsNotNull(scheduledAction);
            Assert.AreEqual("Wind Stride", scheduledAction.Name);

            // 3. DynamicState projects temporary boost effect into session statistics
            Assert.AreEqual(baseSpeed + 10, session.GetStatistic("Land speed").Value);

            // 4. Counter transitions to Expended and schedules SheetAction
            var counterReq = session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 1, source: "Warblade"));
            Assert.AreNotEqual(TimelineRefreshRequirement.None, counterReq);
            Assert.AreEqual("expended", session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 1, "Warblade")?.State);
            Assert.AreEqual(2, session.Timeline.GetScheduledActions(1).Count);

            // 5. Timeline advances 1 round: actions expire, returning refresh requirement, removed from ScheduledActions
            var advanceResult = session.AdvanceTimeline(1);
            Assert.IsTrue(advanceResult.RefreshRequirement >= TimelineRefreshRequirement.RecomputeDerived);
            Assert.AreEqual(0, session.Timeline.ScheduledActionCount);
            Assert.AreEqual(2, advanceResult.ExpiredActions.Count);

            // 6. Session after expiration no longer applies boost effect
            Assert.AreEqual(baseSpeed, session.GetStatistic("Land speed").Value);

            // 7. Maneuver slot remains Expended (does not un-expend)
            Assert.AreEqual("expended", session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.State);
            Assert.AreEqual("expended", session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 1, "Warblade")?.State);
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void BoostDurationSheetAction_SerializesAndRoundTripsViaFromJson() {
            var action = new SheetAction { Name = "Wind Stride" }.Duration("1 round");
            var json = (JObject)action.ToJson();

            Assert.AreEqual("Wind Stride", (string)json["name"]);
            Assert.AreEqual("1 round", (string)json["duration"]);

            var deserialized = SheetAction.FromJson(json);
            Assert.IsNotNull(deserialized);
            Assert.AreEqual("Wind Stride", deserialized.Name);
            Assert.IsTrue(action.Matches(deserialized));
        }

        // Source: Tome of Battle, pp. 38, 43, 56, 66, 73, 85, 90
        [TestMethod]
        public void SubsystemEngine_FullCatalogStanceActivation_ModifiesStatsAcrossClasses() {
            var content = new GameRulesCatalog();
            var effects = new EffectPool(new Character());
            SetStat(effects, "stances known:warblade", 2);
            SetStat(effects, "stances known:swordsage", 1);
            SetStat(effects, "stances known:crusader", 1);
            SetStat(effects, "AC", 15);
            SetStat(effects, "Land speed", 30);
            SetStat(effects, "Listen", 4);
            SetStat(effects, "Will saves", 3);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "stances", 0, "Punishing Stance", "inactive", "Warblade", env: env);
            engine.AssignSlot(state, "stances", 1, "Absolute Steel", "inactive", "Warblade", env: env);

            engine.AssignSlot(state, "stances", 0, "Hearing the Air", "inactive", "Swordsage", env: env);

            engine.AssignSlot(state, "stances", 0, "Bolstering Voice", "inactive", "Crusader", env: env);

            // While stances are inactive, base stats are unchanged
            var baselinePool = new EffectPool(new Character());
            SetStat(baselinePool, "AC", 15);
            SetStat(baselinePool, "Land speed", 30);
            SetStat(baselinePool, "Listen", 4);
            SetStat(baselinePool, "Will saves", 3);
            engine.ContributeEffects(state, baselinePool, env);
            Assert.AreEqual(15, baselinePool.GetStatValue("AC", null));
            Assert.AreEqual(30, baselinePool.GetStatValue("Land speed", null));
            Assert.AreEqual(4, baselinePool.GetStatValue("Listen", null));
            Assert.AreEqual(3, baselinePool.GetStatValue("Will saves", null));

            // Warblade activates Punishing Stance (-2 AC)
            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Warblade", env: env);
            var wbPool = new EffectPool(new Character());
            SetStat(wbPool, "AC", 15);
            SetStat(wbPool, "Land speed", 30);
            engine.ContributeEffects(state, wbPool, env);
            Assert.AreEqual(13, wbPool.GetStatValue("AC", null));

            // Warblade switches to Absolute Steel (+10 Land speed)
            engine.ExecuteVerb(state, "adopt_stance", "stances", 1, source: "Warblade", env: env);
            var wbSpeedPool = new EffectPool(new Character());
            SetStat(wbSpeedPool, "AC", 15);
            SetStat(wbSpeedPool, "Land speed", 30);
            engine.ContributeEffects(state, wbSpeedPool, env);
            Assert.AreEqual(15, wbSpeedPool.GetStatValue("AC", null));
            Assert.AreEqual(40, wbSpeedPool.GetStatValue("Land speed", null));

            // Swordsage activates Hearing the Air (+5 Listen)
            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Swordsage", env: env);
            var ssPool = new EffectPool(new Character());
            SetStat(ssPool, "Listen", 4);
            engine.ContributeEffects(state, ssPool, env);
            Assert.AreEqual(9, ssPool.GetStatValue("Listen", null));

            // Crusader activates Bolstering Voice (+2 Will saves)
            engine.ExecuteVerb(state, "adopt_stance", "stances", 0, source: "Crusader", env: env);
            var crPool = new EffectPool(new Character());
            SetStat(crPool, "Will saves", 3);
            engine.ContributeEffects(state, crPool, env);
            Assert.AreEqual(5, crPool.GetStatValue("Will saves", null));
        }

        // Source: Tome of Battle, pp. 38–40
        [TestMethod]
        public void SubsystemEngine_FullCatalogRecovery_OperatesAcrossCrusaderSwordsageAndWarblade() {
            var content = new GameRulesCatalog();
            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 2);
            SetStat(effects, "maneuvers readied:warblade", 2);
            SetStat(effects, "maneuvers known:swordsage", 2);
            SetStat(effects, "maneuvers readied:swordsage", 2);
            SetStat(effects, "maneuvers known:crusader", 3);
            SetStat(effects, "maneuvers readied:crusader", 3);
            SetStat(effects, "maneuvers granted:crusader", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            // 1. Warblade: initiate and recover via swift flourish
            engine.AssignSlot(state, "maneuvers", 0, "Steel Wind", "available", "Warblade", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Iron Heart Surge", "available", "Warblade", env: env);

            engine.ExecuteVerb(state, "expend", "maneuvers", 0, source: "Warblade", env: env);
            Assert.AreEqual("expended", engine.GetSlotState(state, "maneuvers", 0, "Warblade", env));
            engine.ExecuteVerb(state, "recover", "maneuvers", source: "Warblade", env: env);
            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 0, "Warblade", env));

            // 2. Swordsage: initiate and recover via targeted full-round meditation
            engine.AssignSlot(state, "maneuvers", 0, "Fire Riposte", "available", "Swordsage", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Burning Blade", "available", "Swordsage", env: env);

            engine.ExecuteVerb(state, "expend", "maneuvers", 0, source: "Swordsage", env: env);
            Assert.AreEqual("expended", engine.GetSlotState(state, "maneuvers", 0, "Swordsage", env));
            engine.ExecuteVerb(state, "recover", "maneuvers", 0, source: "Swordsage", env: env);
            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 0, "Swordsage", env));

            // 3. Crusader: deal deck, initiate available maneuver, and advance turn to draw withheld
            engine.AssignSlot(state, "maneuvers", 0, "Crusader's Strike", "available", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 1, "Shield Block", "available", "Crusader", env: env);
            engine.AssignSlot(state, "maneuvers", 2, "Revitalizing Strike", "withheld", "Crusader", env: env);

            engine.ExecuteVerb(state, "expend", "maneuvers", 0, source: "Crusader", env: env);
            Assert.AreEqual("expended", engine.GetSlotState(state, "maneuvers", 0, "Crusader", env));
            engine.SetRandom(new Random(42));
            engine.ExecuteVerb(state, "advance_turn", "maneuvers", source: "Crusader", env: env);
            Assert.AreEqual("available", engine.GetSlotState(state, "maneuvers", 2, "Crusader", env));
        }

        [TestMethod]
        public void AssignSlot_AndClearSlot_Readied_MutateSlotsCorrectly() {
            var strike = CreateManeuver("Steel Wind", "Iron Heart", 1, "Strike");
            var content = new FakeRulesCatalog(strike);
            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "maneuvers", 0, "Steel Wind", source: "Warblade", env: env);
            Assert.AreEqual("Steel Wind", engine.GetSlotElement(state, "maneuvers", 0, "Warblade", env));

            engine.ClearSlot(state, "maneuvers", 0, "Warblade", env: env);
            Assert.IsNull(engine.GetSlotElement(state, "maneuvers", 0, "Warblade", env));
        }

        [TestMethod]
        public void AssignSlot_AndClearSlot_Stances_MutateSlotsCorrectly() {
            var stance = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var content = new FakeRulesCatalog(stance);
            var effects = new EffectPool(new Character());
            SetStat(effects, "stances known:warblade", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            engine.AssignSlot(state, "stances", 0, "Punishing Stance", source: "Warblade", env: env);
            Assert.AreEqual("Punishing Stance", engine.GetSlotElement(state, "stances", 0, "Warblade", env));

            engine.ClearSlot(state, "stances", 0, "Warblade", env: env);
            Assert.IsNull(engine.GetSlotElement(state, "stances", 0, "Warblade", env));
        }

        [TestMethod]
        public void ManeuversCatalog_ParsesTypeTaxonomyAndSlotGroupFiltersCorrectly() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(martialDef);

            // Verify slot group filters
            Assert.IsTrue(martialDef.SlotGroups.ContainsKey("maneuvers"));
            Assert.AreEqual("maneuver", martialDef.SlotGroups["maneuvers"].Filter);
            Assert.IsTrue(martialDef.SlotGroups.ContainsKey("stances"));
            Assert.AreEqual("stance", martialDef.SlotGroups["stances"].Filter);

            // Verify taxonomies["type"]
            Assert.IsTrue(martialDef.Taxonomies.ContainsKey("type"));
            var typeTax = martialDef.Taxonomies["type"];
            Assert.IsTrue(typeTax.ContainsKey("Strike"));
            Assert.AreEqual("maneuver", typeTax["Strike"].GetProperty<string>("category"));
            Assert.IsTrue(typeTax.ContainsKey("Boost"));
            Assert.AreEqual("maneuver", typeTax["Boost"].GetProperty<string>("category"));
            Assert.IsTrue(typeTax.ContainsKey("Counter"));
            Assert.AreEqual("maneuver", typeTax["Counter"].GetProperty<string>("category"));
            Assert.IsTrue(typeTax.ContainsKey("Other"));
            Assert.AreEqual("maneuver", typeTax["Other"].GetProperty<string>("category"));
            Assert.IsTrue(typeTax.ContainsKey("Stance"));
            Assert.AreEqual("stance", typeTax["Stance"].GetProperty<string>("category"));
        }

        // Source: Tome of Battle: The Book of Nine Swords, pp. 38, 43
        [TestMethod]
        public void SubsystemEngine_SlotGroupValidation_FlagsMismatchingFilterGenerically() {
            var strike = CreateManeuver("Steel Wind", "Iron Heart", 1, "Strike");
            var stance = CreateManeuver("Punishing Stance", "Iron Heart", 1, "Stance");
            var content = new FakeRulesCatalog(strike, stance);
            var effects = new EffectPool(new Character());
            SetStat(effects, "maneuvers known:warblade", 2);
            SetStat(effects, "stances known:warblade", 2);
            var (engine, state, env) = CreateMartialEngineWithEnv(content, effects);

            // Assign stance to maneuver slot
            engine.AssignSlot(state, "maneuvers", 0, "Punishing Stance", source: "Warblade", env: env);
            // Assign strike to stance slot
            engine.AssignSlot(state, "stances", 0, "Steel Wind", source: "Warblade", env: env);

            var warnings = engine.Validate(state, env);
            Assert.IsTrue(warnings.Any(w => w.Contains("Element 'Punishing Stance' does not match filter 'maneuver' for slot group 'maneuvers'")),
                $"Expected maneuver slot filter warning, got: {string.Join(", ", warnings)}");
            Assert.IsTrue(warnings.Any(w => w.Contains("Element 'Steel Wind' does not match filter 'stance' for slot group 'stances'")),
                $"Expected stance slot filter warning, got: {string.Join(", ", warnings)}");
        }

        [TestMethod]
        public void SubsystemElement_MatchesFilter_GenericTaxonomyResolution() {
            var catalog = new GameRulesCatalog();
            var martialDef = catalog.GetSubsystem("martial_maneuvers");
            var strike = martialDef.Elements.Values.First(e => string.Equals(e.Type, "Strike", StringComparison.OrdinalIgnoreCase));
            var stance = martialDef.Elements.Values.First(e => string.Equals(e.Type, "Stance", StringComparison.OrdinalIgnoreCase));

            // Null or empty filter matches everything
            Assert.IsTrue(strike.MatchesFilter(null, martialDef));
            Assert.IsTrue(strike.MatchesFilter("", martialDef));

            // Filter by element Type directly
            Assert.IsTrue(strike.MatchesFilter("Strike", martialDef));
            Assert.IsFalse(strike.MatchesFilter("Stance", martialDef));

            // Filter by taxonomy category
            Assert.IsTrue(strike.MatchesFilter("maneuver", martialDef));
            Assert.IsFalse(strike.MatchesFilter("stance", martialDef));

            Assert.IsTrue(stance.MatchesFilter("stance", martialDef));
            Assert.IsFalse(stance.MatchesFilter("maneuver", martialDef));

            // Filter by subsystem ID and Name
            Assert.IsTrue(strike.MatchesFilter("martial_maneuvers", martialDef));
            Assert.IsTrue(strike.MatchesFilter("Martial Maneuvers", martialDef));

            // Filter by taxonomy discipline name
            Assert.IsTrue(strike.MatchesFilter(strike.GetProperty<string>("discipline"), martialDef));
        }
    }
}
