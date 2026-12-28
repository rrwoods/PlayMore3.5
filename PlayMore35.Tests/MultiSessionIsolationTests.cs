using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class MultiSessionIsolationTests {
        private IRulesCatalog catalog;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        [TestMethod]
        public void MultiSessionIsolation_MultipleSessionsShareSingleCatalog_EncounterTrackerSimulation() {
            // Simulate Encounter Tracker: multiple distinct characters sharing a single static/singleton IRulesCatalog
            var character1 = new Character { name = "Fighter A", race = "human" };
            character1.classLevels.Add("Fighter");
            character1.assignedAbilityScores["STR"] = 16;
            character1.assignedAbilityScores["DEX"] = 12;

            var character2 = new Character { name = "Monster B", race = "half-orc" };
            character2.classLevels.Add("Barbarian w/pounce + frenzy");
            character2.assignedAbilityScores["STR"] = 18;
            character2.assignedAbilityScores["DEX"] = 14;

            var session1 = new CharacterSession(character1, catalog);
            var session2 = new CharacterSession(character2, catalog);

            Assert.AreSame(catalog, session1.Catalog, "Session 1 should share the catalog.");
            Assert.AreSame(catalog, session2.Catalog, "Session 2 should share the same catalog.");

            Assert.AreEqual("Fighter A", session1.Character.name);
            Assert.AreEqual("Monster B", session2.Character.name);
            Assert.AreEqual(16, session1.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(20, session2.GetStatistic(Constants.STR_SCORE).Value); // 18 + 2 half-orc racial
        }

        [TestMethod]
        public void MultiSessionIsolation_MutationsOnOneSessionDoNotLeakToOtherSession() {
            var character1 = new Character { name = "Hero" };
            character1.classLevels.Clear();
            character1.classLevels.Add("Fighter");
            character1.inventory["Pack"] = new InventoryLocation();

            var character2 = new Character { name = "Sidekick" };
            character2.classLevels.Clear();
            character2.classLevels.Add("Barbarian w/pounce + frenzy");
            character2.inventory["Pack"] = new InventoryLocation();

            var session1 = new CharacterSession(character1, catalog);
            var session2 = new CharacterSession(character2, catalog);

            // Mutate session 1 extensively: ability scores, class levels, equipment, routine preferences, flags, parameters
            session1.SetAssignedAbilityScore("STR", 20);
            session1.AddLevel();
            session1.SetClassLevel(1, "Fighter");
            character1.RoutinePreferences.SetCategoryVisible(RoutineCategory.ArmorSpikesTWF, true);
            session1.AddItem("Pack", "longsword");
            var weaponChoice = session1.Character.inventory["Pack"].weapons[0];
            session1.Equip("Pack", EquipmentSlot.PrimaryHand, weaponChoice);
            session1.SetFlag("charging", true);
            session1.SetParameter(Constants.LETHAL_DAMAGE, 12);

            // Verify session 1 reflects all changes
            Assert.AreEqual(20, session1.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(2, session1.Character.classLevels.Count);
            Assert.IsTrue(session1.Character.RoutinePreferences.IsCategoryVisible(RoutineCategory.ArmorSpikesTWF));
            Assert.IsNotNull(session1.Character.equipped.PrimaryHandWeapon);
            Assert.AreEqual("longsword", session1.Character.equipped.PrimaryHandWeapon.Name);
            Assert.IsTrue(session1.HasFlag("charging"));
            Assert.AreEqual(12, session1.Character.paramValues[Constants.LETHAL_DAMAGE]);

            // Verify session 2 remains completely pristine and unaffected
            Assert.AreEqual(8, session2.GetStatistic(Constants.STR_SCORE).Value);
            Assert.AreEqual(1, session2.Character.classLevels.Count);
            Assert.AreEqual("Barbarian w/pounce + frenzy", session2.Character.classLevels[0]);
            Assert.IsFalse(session2.Character.RoutinePreferences.IsCategoryVisible(RoutineCategory.ArmorSpikesTWF));
            Assert.IsNull(session2.Character.equipped.PrimaryHandWeapon);
            Assert.IsFalse(session2.HasFlag("charging"));
            Assert.AreEqual(0, session2.Character.paramValues.ContainsKey(Constants.LETHAL_DAMAGE) ? session2.Character.paramValues[Constants.LETHAL_DAMAGE] : 0);
        }

        [TestMethod]
        public void MultiSessionIsolation_TimelineProgressionIndependent() {
            var character1 = new Character { name = "Active Combatant" };
            var character2 = new Character { name = "Idle Combatant" };

            var session1 = new CharacterSession(character1, catalog);
            var session2 = new CharacterSession(character2, catalog);

            var action = new SheetAction()
                .SetFlag("charging")
                .Duration("1 round");
            session1.PerformAction(action);

            Assert.IsTrue(session1.HasFlag("charging"));

            var initialRound2 = session2.Timeline.CurrentRound;

            // Advance Session 1 by 1 round
            session1.AdvanceTimeline(new LengthOfTime("1 round"));

            // Session 1 expired the timed action
            Assert.IsFalse(session1.HasFlag("charging"));
            Assert.AreEqual(1, session1.Timeline.CurrentRound);

            // Session 2 is untouched
            Assert.AreEqual(initialRound2, session2.Timeline.CurrentRound);
            Assert.IsFalse(session2.HasFlag("charging"));
        }

        private static JObject BuildSampleCharacterJson() {
            var c = new Character {
                name = "Test Binder",
                gender = "Male",
                alignment = "NG",
                race = "dream dwarf"
            };
            c.assignedAbilityScores["STR"] = 14;
            c.assignedAbilityScores["DEX"] = 12;
            c.assignedAbilityScores["CON"] = 16;
            c.assignedAbilityScores["INT"] = 10;
            c.assignedAbilityScores["WIS"] = 10;
            c.assignedAbilityScores["CHA"] = 14;
            c.classLevels.Clear();
            c.classLevels.AddRange(new[] { "Binder", "Barbarian w/pounce + frenzy", "Fighter", "Fighter" });
            c.rolledHitDice.AddRange(new[] { 8, 12, 10, 10 });
            c.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Improved Binding"));
            c.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(3), "Constant Guardian"));
            c.feats.Add(new FeatAssignment(ProgressionSlotKey.Class("Fighter", 1), "Endurance"));
            c.feats.Add(new FeatAssignment(ProgressionSlotKey.Class("Fighter", 2), "Weapon Focus", new Dictionary<string, string> { ["weapon"] = "dagger" }));

            var pactState = new SubsystemState();
            pactState.Slots["vestiges"] = new List<SubsystemSlot> { new SubsystemSlot("Savnok", "poor_pact", "Binder") };
            c.Subsystems["pact_magic"] = pactState;

            var session = new CharacterSession(c, new GameRulesCatalog());
            session.AddLocation("Pack");
            session.AddItem("Pack", "morningstar");
            session.Equip("Pack", EquipmentSlot.PrimaryHand, session.Character.inventory["Pack"].weapons.Last());
            session.AddItem("Pack", "full plate");
            session.Equip("Pack", EquipmentSlot.Armor, session.Character.inventory["Pack"].armor.Last());
            session.AddItem("Pack", "heavy wooden shield");
            session.Equip("Pack", EquipmentSlot.Shield, session.Character.inventory["Pack"].shields.Last());
            return (JObject)session.Character.ToJson();
        }

        [TestMethod]
        public void FullCharacterJson_LoadsAndRecalculatesAccurately() {
            JObject jObj = BuildSampleCharacterJson();

            var character = new Character(jObj);
            var session = new CharacterSession(character, catalog);

            // Assert metadata & choices
            Assert.AreEqual("Test Binder", session.Character.name);
            Assert.AreEqual("Male", session.Character.gender);
            Assert.AreEqual("NG", session.Character.alignment);
            Assert.AreEqual("dream dwarf", session.Character.race);
            Assert.AreEqual(4, session.Character.classLevels.Count);
            CollectionAssert.AreEqual(new[] { "Binder", "Barbarian w/pounce + frenzy", "Fighter", "Fighter" }, session.Character.classLevels.ToList());

            // Assert feats & choices
            Assert.AreEqual("Improved Binding", session.GetFeat(ProgressionSlotKey.Advancement(1)));
            Assert.AreEqual("Constant Guardian", session.GetFeat(ProgressionSlotKey.Advancement(3)));
            Assert.AreEqual("Endurance", session.GetFeat(ProgressionSlotKey.Class("Fighter", 1)));
            Assert.AreEqual("Weapon Focus", session.GetFeat(ProgressionSlotKey.Class("Fighter", 2)));
            Assert.AreEqual("dagger", session.GetFeatChoice(ProgressionSlotKey.Class("Fighter", 2), "weapon"));

            // Assert Subsystems: Pact Magic
            Assert.IsTrue(character.Subsystems.ContainsKey("pact_magic"), "Should contain pact_magic subsystem.");
            var pactMagic = character.Subsystems["pact_magic"];
            Assert.IsNotNull(pactMagic);
            Assert.IsTrue(pactMagic.Slots.ContainsKey("vestiges"));
            Assert.AreEqual(1, pactMagic.Slots["vestiges"].Count);
            Assert.AreEqual("Savnok", pactMagic.Slots["vestiges"][0].Element);
            Assert.AreEqual("poor_pact", pactMagic.Slots["vestiges"][0].State);

            var pactEngine = session.GetSubsystem("pact_magic");
            Assert.IsNotNull(pactEngine, "pact_magic SubsystemEngine should be registered.");
            Assert.IsTrue(session.IsSubsystemActive("pact_magic"), "pact_magic SubsystemEngine should be active for Binder.");
            Assert.AreEqual(1, session.GetSubsystemSlotCapacity("pact_magic", "vestiges"));
            Assert.AreEqual("Savnok", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.Element);
            Assert.AreEqual("poor_pact", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.State);

            // Assert Equipment
            Assert.IsNotNull(session.Character.equipped.PrimaryHandWeapon);
            Assert.AreEqual("morningstar", session.Character.equipped.PrimaryHandWeapon.Name);
            Assert.IsNotNull(session.Character.equipped.DonnedArmor);
            Assert.AreEqual("full plate", session.Character.equipped.DonnedArmor.Name);
            Assert.IsNotNull(session.Character.equipped.OffHandShield);
            Assert.AreEqual("heavy wooden shield", session.Character.equipped.OffHandShield.Name);

            // Assert Statistics calculation without errors
            var hp = session.GetStatistic(Constants.MAX_HP);
            Assert.IsTrue(hp.Value > 0, "Max HP should be positive.");

            var ac = session.GetStatistic(Constants.AC);
            Assert.IsTrue(ac.Value >= 10, "AC should be calculated.");

            var fort = session.GetStatistic(Constants.FORT_SAVES);
            Assert.IsTrue(fort.Value > 0, "Fortitude save should be positive.");

            var routines = session.GetAllRoutines();
            Assert.IsTrue(routines.Count > 0, "Should generate attack routines.");
        }

        [TestMethod]
        public void FullCharacterJson_SerializesAndRoundTripsCleanly() {
            JObject jObj = BuildSampleCharacterJson();

            var session = new CharacterSession(new Character(jObj), catalog);
            var serialized = (JObject)session.Character.ToJson();

            // Verify essential keys exist in output
            string[] requiredKeys = {
                "name", "gender", "alignment", "assigned", "bonus languages", "race", "classes",
                "incremented", "hit die rolls", "skill ranks", "feats", "transactions",
                "inventory", "equipped", "sessions", "effects", "subsystems", "routine preferences",
                "flag values", "parameter values", "time"
            };

            foreach (var key in requiredKeys) {
                Assert.IsNotNull(serialized[key], $"Serialized JSON must contain key '{key}'.");
            }

            var serializedTime = serialized["time"] as JObject;
            Assert.IsNotNull(serializedTime);
            if (serializedTime["scheduled actions"] is JObject scheduled) {
                foreach (var prop in scheduled.Properties()) {
                    if (prop.Value is JArray actions) {
                        foreach (var act in actions) {
                            Assert.IsNull(act["unbind"], "Serialized sheet actions should not include redundant unbind key.");
                        }
                    }
                }
            }

            // Verify round-trip load
            var reloadedCharacter = new Character(serialized);
            var reloadedSession = new CharacterSession(reloadedCharacter, catalog);

            Assert.AreEqual(session.Character.name, reloadedSession.Character.name);
            Assert.AreEqual(session.Character.race, reloadedSession.Character.race);
            Assert.AreEqual(session.GetStatistic(Constants.MAX_HP).Value, reloadedSession.GetStatistic(Constants.MAX_HP).Value);
            Assert.AreEqual(session.GetStatistic(Constants.AC).Value, reloadedSession.GetStatistic(Constants.AC).Value);
            Assert.AreEqual(session.GetStatistic(Constants.FORT_SAVES).Value, reloadedSession.GetStatistic(Constants.FORT_SAVES).Value);
            Assert.AreEqual(session.GetAllRoutines().Count, reloadedSession.GetAllRoutines().Count);
        }
    }
}
