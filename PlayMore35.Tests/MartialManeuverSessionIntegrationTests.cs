using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Tests {
    [TestClass]
    public class MartialManeuverSessionIntegrationTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void SetUp() {
            catalog = new GameRulesCatalog();
        }

        // Source: Tome of Battle, pp. 22, 39
        [TestMethod]
        public void SingleClass_Warblade_InitiatorLevelAndCapacities_CalculatedThroughSession() {
            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 5; i++) character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);

            Assert.AreEqual(5, session.GetStatistic("initiator level:warblade").Value);
            Assert.AreEqual(6, session.GetStatistic("maneuvers known:warblade").Value);
            Assert.AreEqual(4, session.GetStatistic("maneuvers readied:warblade").Value);
            Assert.AreEqual(2, session.GetStatistic("stances known:warblade").Value);
            Assert.AreEqual(3, session.GetStatistic("max maneuver level:warblade").Value, string.Join("; ", session.GetStatistic("max maneuver level:warblade").Explanation));

            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);
            Assert.IsTrue(session.IsSubsystemActive("martial_maneuvers"));

            Assert.AreEqual(6, session.GetSubsystemSlotCapacity("martial_maneuvers", "maneuvers", "Warblade"));
            Assert.AreEqual(2, session.GetSubsystemSlotCapacity("martial_maneuvers", "stances", "Warblade"));
            Assert.AreEqual(3, session.GetStatistic("max maneuver level:warblade").Value);
            Assert.AreEqual(3, engine.GetMaxLevel("stances", "Warblade", env: session.CurrentEnvironment));
        }

        // Source: Tome of Battle, p. 39
        [TestMethod]
        public void Multiclass_InitiatorLevel_CalculatedSeparatelyForWarbladeAndCrusader() {
            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 4; i++) character.classLevels.Add("Warblade");
            for (int i = 0; i < 2; i++) character.classLevels.Add("Crusader");

            var session = new CharacterSession(character, catalog);

            Assert.AreEqual(6, session.GetStatistic("character level").Value);

            // Warblade IL: 4 + floor(0.5 * 2) = 5 -> Max maneuver level: ceil(5 / 2) = 3
            Assert.AreEqual(5, session.GetStatistic("initiator level:warblade").Value);
            Assert.AreEqual(3, session.GetStatistic("max maneuver level:warblade").Value);

            // Crusader IL: 2 + floor(0.5 * 4) = 4 -> Max maneuver level: ceil(4 / 2) = 2
            Assert.AreEqual(4, session.GetStatistic("initiator level:crusader").Value);
            Assert.AreEqual(2, session.GetStatistic("max maneuver level:crusader").Value);

            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);
            Assert.IsTrue(session.IsSubsystemActive("martial_maneuvers"));

            Assert.AreEqual(3, session.GetStatistic("max maneuver level:warblade").Value);
            Assert.AreEqual(2, session.GetStatistic("max maneuver level:crusader").Value);
        }

        // Source: Tome of Battle, pp. 39, 52
        [TestMethod]
        public void NonAdept_MartialStudyFeat_CalculatesFeatInitiatorLevelInSession() {
            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 4; i++) character.classLevels.Add("Fighter");
            character.feats.Add(new FeatAssignment(ProgressionSlotKey.Advancement(1), "Martial Study"));

            var session = new CharacterSession(character, catalog);

            Assert.AreEqual(4, session.GetStatistic("character level").Value);
            // Feat IL: floor(4 / 2) = 2
            Assert.AreEqual(2, session.GetStatistic("initiator level:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("max maneuver level:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("maneuvers known:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("maneuvers readied:feats").Value);

            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);
            Assert.IsTrue(session.IsSubsystemActive("martial_maneuvers"));

            Assert.AreEqual(1, session.GetSubsystemSlotCapacity("martial_maneuvers", "maneuvers", "Feats"));
            Assert.AreEqual(1, session.GetStatistic("max maneuver level:feats").Value);
        }

        // Source: Tome of Battle, pp. 5, 38, 43, 69
        [TestMethod]
        public void ActiveStance_ModifiesArmorClass_AndRecalculatesDynamically() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.assignedAbilityScores["DEX"] = 10; // 0 DEX mod

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            // Baseline AC: 10 (no armor, 0 DEX mod)
            Assert.AreEqual(10, session.GetStatistic("AC").Value);

            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances", "inactive"), new SubsystemTarget(slotIndex: 0, element: "Punishing Stance", source: "Warblade"));
            session.Recalculate();

            // Inactive stance: AC remains 10
            Assert.AreEqual(10, session.GetStatistic("AC").Value);

            // Adopt Punishing Stance (-2 penalty to AC)
            session.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 0, source: "Warblade"));
            session.Recalculate();
            Assert.AreEqual("active", (session.GetSubsystemSlot("martial_maneuvers", "stances", 0, "Warblade")?.State ?? "empty"));
            Assert.AreEqual(8, session.GetStatistic("AC").Value);

            // Exit stance: AC returns to baseline 10
            session.ExecuteSubsystemVerb("martial_maneuvers", "exit_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 0, source: "Warblade"));
            session.Recalculate();
            Assert.AreEqual("inactive", (session.GetSubsystemSlot("martial_maneuvers", "stances", 0, "Warblade")?.State ?? "empty"));
            Assert.AreEqual(10, session.GetStatistic("AC").Value);
        }

        // Source: Tome of Battle, pp. 5, 38, 43, 69, 91
        [TestMethod]
        public void ActiveStance_AffectingEquippedWeaponAttacks_RecalculatesRoutines() {
            var attackStanceEffect = new Effect("Stance of the Aggressor")
                .AddAttackModifier(AttackMatcher.ALL, new Modifier(2, "morale"));
            var testStance = new SubsystemElement {
                Name = "Stance of the Aggressor",
                Type = "Stance"
            };
            testStance.SetProperty("discipline", "Iron Heart");
            testStance.SetProperty("level", 1);
            testStance.AddEffect("benefits", attackStanceEffect);
            var customCatalog = new FakeRulesCatalog(new[] { testStance }, inner: catalog);
            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 3; i++) character.classLevels.Add("Warblade"); // BAB +3
            character.assignedAbilityScores["STR"] = 16; // STR +3
            character.equipped.PrimaryHandWeapon = new WeaponChoice { Name = "greatsword" };

            var session = new CharacterSession(character, customCatalog);
            var customEngine = session.GetSubsystem("martial_maneuvers")!;
            session.Recalculate();

            // Greatsword attack without stance: BAB +3 + STR +3 = +6
            var routines = session.GetAllRoutines();
            var standardRoutine = routines.FirstOrDefault(r => r.ActionType == RoutineActionType.Standard && r.Category == RoutineCategory.PrimarySolo);
            Assert.IsNotNull(standardRoutine);
            Assert.AreEqual(6, standardRoutine.Attacks[0].AttackBonus.bonus);

            // Set up stance slot and adopt Stance of the Aggressor
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances", "inactive"), new SubsystemTarget(slotIndex: 0, element: "Stance of the Aggressor", source: "Warblade"));
            session.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 0, source: "Warblade"));
            session.Recalculate();

            // Greatsword attack with active stance: +6 + 2 morale = +8
            routines = session.GetAllRoutines();
            standardRoutine = routines.FirstOrDefault(r => r.ActionType == RoutineActionType.Standard && r.Category == RoutineCategory.PrimarySolo);
            Assert.IsNotNull(standardRoutine);
            Assert.AreEqual(8, standardRoutine.Attacks[0].AttackBonus.bonus);
            Assert.IsTrue(standardRoutine.Attacks[0].AttackBonus.explanation.Any(e => e.Contains("morale") || e.Contains("Aggressor")));

            // Exit stance
            session.ExecuteSubsystemVerb("martial_maneuvers", "exit_all_stances");
            session.Recalculate();

            // Returns to baseline +6
            routines = session.GetAllRoutines();
            standardRoutine = routines.FirstOrDefault(r => r.ActionType == RoutineActionType.Standard && r.Category == RoutineCategory.PrimarySolo);
            Assert.IsNotNull(standardRoutine);
            Assert.AreEqual(6, standardRoutine.Attacks[0].AttackBonus.bonus);
        }

        // Source: Tome of Battle, pp. 38, 40, 42
        [TestMethod]
        public void InCombat_Initiation_TimelineBoostExpiration_AndRecoveryLoop() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            for (int i = 0; i < 3; i++) character.classLevels.Add("Warblade");
            character.rolledHitDice = new List<int> { 12, 10, 10 };

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            // Initial land speed
            Assert.AreEqual(30, session.GetStatistic("Land speed").Value);

            // Slot 0: Wind Stride (+10 enhancement bonus to Land speed for 1 round)
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "unreadied"), new SubsystemTarget(slotIndex: 0, element: "Wind Stride", source: "Warblade"));
            // Slot 1: Steely Strike
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "unreadied"), new SubsystemTarget(slotIndex: 1, element: "Steely Strike", source: "Warblade"));

            // Ready maneuvers
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Warblade"));
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 1, source: "Warblade"));
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.State ?? "empty"));
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 1, "Warblade")?.State ?? "empty"));

            session.StartCombat();

            // Initiate Wind Stride (Boost)
            var boostReq = session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Warblade"));
            Assert.AreNotEqual(TimelineRefreshRequirement.None, boostReq);
            Assert.AreEqual("expended", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.State ?? "empty"));

            // Dynamic recalculation applies boost modifier to Land speed
            session.Recalculate();
            Assert.AreEqual(40, session.GetStatistic("Land speed").Value);

            // Advance timeline by 1 round (boost expires and Round 1 clears flat-footed)
            var advanceResult = session.AdvanceTimeline(1);
            Assert.IsTrue(advanceResult.RefreshRequirement >= TimelineRefreshRequirement.RecomputeDerived);
            Assert.IsTrue(advanceResult.ExpiredActions.Any(a => a.Name == "Wind Stride"));
            Assert.IsFalse(session.HasFlag(Constants.FLAT_FOOTED));

            // Land speed returns to baseline 30, but slot remains Expended
            Assert.AreEqual(30, session.GetStatistic("Land speed").Value);
            Assert.AreEqual("expended", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.State ?? "empty"));

            // Initiate Steely Strike (Strike)
            var strikeReq = session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 1, source: "Warblade"));
            Assert.AreNotEqual(TimelineRefreshRequirement.None, strikeReq);
            Assert.AreEqual("expended", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 1, "Warblade")?.State ?? "empty"));

            // Warblade Swift Recovery restores all expended maneuvers
            session.ExecuteSubsystemVerb("martial_maneuvers", "recover", new SubsystemTarget(slotGroup: "maneuvers", source: "Warblade"));
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.State ?? "empty"));
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 1, "Warblade")?.State ?? "empty"));
        }

        // Source: Tome of Battle, p. 38
        [TestMethod]
        public void CharacterSession_FullJsonSaveLoadRoundTrip_PreservesAllManeuverState() {
            var character = new Character { name = "Martial Adept Hero" };
            character.classLevels.Clear();
            for (int i = 0; i < 3; i++) character.classLevels.Add("Warblade");
            character.assignedAbilityScores["DEX"] = 10;

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;

            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 0, element: "Wind Stride", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "expended"), new SubsystemTarget(slotIndex: 1, element: "Steely Strike", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "unreadied"), new SubsystemTarget(slotIndex: 2, element: "Iron Heart Surge", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances", "active"), new SubsystemTarget(slotIndex: 0, element: "Punishing Stance", source: "Warblade"));

            session.Recalculate();
            Assert.AreEqual(8, session.GetStatistic("AC").Value); // 10 - 2 from active Punishing Stance

            // Full character serialization round-trip
            JToken json = character.ToJson();
            Assert.IsNotNull(json["subsystems"]);
            Assert.IsNotNull(json["subsystems"]!["martial_maneuvers"]);

            var restoredChar = new Character((JObject)json);
            Assert.IsTrue(restoredChar.Subsystems.ContainsKey("martial_maneuvers"));
            Assert.IsInstanceOfType(restoredChar.Subsystems["martial_maneuvers"], typeof(SubsystemState));

            // Load into a new CharacterSession
            var restoredSession = new CharacterSession(restoredChar, catalog);
            var restoredEngine = restoredSession.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(restoredEngine);
            Assert.IsTrue(restoredSession.IsSubsystemActive("martial_maneuvers"));

            // Verify active stance effect is immediately active
            Assert.AreEqual(8, restoredSession.GetStatistic("AC").Value);

            Assert.AreEqual("available", restoredSession.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.State);
            Assert.AreEqual("Wind Stride", restoredSession.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.Element);

            Assert.AreEqual("expended", restoredSession.GetSubsystemSlot("martial_maneuvers", "maneuvers", 1, "Warblade")?.State);
            Assert.AreEqual("Steely Strike", restoredSession.GetSubsystemSlot("martial_maneuvers", "maneuvers", 1, "Warblade")?.Element);

            Assert.AreEqual("unreadied", restoredSession.GetSubsystemSlot("martial_maneuvers", "maneuvers", 2, "Warblade")?.State);
            Assert.AreEqual("Iron Heart Surge", restoredSession.GetSubsystemSlot("martial_maneuvers", "maneuvers", 2, "Warblade")?.Element);

            Assert.AreEqual("Punishing Stance", restoredSession.GetSubsystemSlot("martial_maneuvers", "stances", 0, "Warblade")?.Element);
            Assert.AreEqual("active", restoredSession.GetSubsystemSlot("martial_maneuvers", "stances", 0, "Warblade")?.State);

            // Recovery on restored engine works cleanly
            restoredSession.ExecuteSubsystemVerb("martial_maneuvers", "recover", new SubsystemTarget(slotGroup: "maneuvers", source: "Warblade"));
            Assert.AreEqual("available", restoredSession.GetSubsystemSlot("martial_maneuvers", "maneuvers", 1, "Warblade")?.State);
        }

        // Source: Tome of Battle, pp. 38, 40
        [TestMethod]
        public void Crusader_EncounterDeck_DealAdvanceAndResetInSession() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Crusader"); // Level 1 Crusader: 5 known, 5 readied, 2 granted

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            Assert.AreEqual(5, session.GetStatistic("maneuvers known:crusader").Value);
            Assert.AreEqual(5, session.GetStatistic("maneuvers readied:crusader").Value);
            Assert.AreEqual(2, session.GetStatistic("maneuvers granted:crusader").Value);

            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "withheld"), new SubsystemTarget(slotIndex: 0, element: "Crusader's Strike", source: "Crusader"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "withheld"), new SubsystemTarget(slotIndex: 1, element: "Leading the Attack", source: "Crusader"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "withheld"), new SubsystemTarget(slotIndex: 2, element: "Douse the Flames", source: "Crusader"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "withheld"), new SubsystemTarget(slotIndex: 3, element: "Martial Spirit", source: "Crusader"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "withheld"), new SubsystemTarget(slotIndex: 4, element: "Shield Block", source: "Crusader"));

            // Fixed seed RNG for deterministic dealing
            engine.SetRandom(new Random(42));
            session.ExecuteSubsystemVerb("martial_maneuvers", "deal", new SubsystemTarget(slotGroup: "maneuvers", source: "Crusader"));

            // Exactly 2 granted (Available), 3 Withheld
            var crusaderSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader");
            int availableCount = crusaderSlots.Count(s => s != null && !string.IsNullOrEmpty(s.Element) && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase));
            int withheldCount = crusaderSlots.Count(s => s != null && !string.IsNullOrEmpty(s.Element) && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase));
            Assert.AreEqual(2, availableCount);
            Assert.AreEqual(3, withheldCount);

            // Initiate one available maneuver
            int availableIndex = crusaderSlots.ToList().FindIndex(s => s != null && !string.IsNullOrEmpty(s.Element) && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase));
            var initReq = session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: availableIndex, source: "Crusader"));
            Assert.AreNotEqual(TimelineRefreshRequirement.None, initReq);
            Assert.AreEqual("expended", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", availableIndex, "Crusader")?.State ?? "empty"));

            // Advance Crusader turn: 1 Withheld becomes Available
            session.ExecuteSubsystemVerb("martial_maneuvers", "advance_turn", new SubsystemTarget(slotGroup: "maneuvers", source: "Crusader"));
            crusaderSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader");
            int newAvailableCount = crusaderSlots.Count(s => s != null && !string.IsNullOrEmpty(s.Element) && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase));
            Assert.AreEqual(2, newAvailableCount); // 1 unexpended + 1 newly granted
            int newWithheldCount = crusaderSlots.Count(s => s != null && !string.IsNullOrEmpty(s.Element) && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase));
            Assert.AreEqual(2, newWithheldCount);

            // Reset encounter: reshuffles and redeals fresh hand of 2 available
            session.ExecuteSubsystemVerb("martial_maneuvers", "reset_encounter");
            crusaderSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader");
            Assert.AreEqual(2, crusaderSlots.Count(s => s != null && !string.IsNullOrEmpty(s.Element) && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(3, crusaderSlots.Count(s => s != null && !string.IsNullOrEmpty(s.Element) && string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(0, crusaderSlots.Count(s => s != null && !string.IsNullOrEmpty(s.Element) && string.Equals(s.State, "expended", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Tome of Battle, pp. 8-10
        [TestMethod]
        public void Crusader_CombatTurnLifecycle_WithholdsBeforeFirstTurn_DealsOnFirstBeginTurn_AndGrantsOnEndTurn() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Crusader");

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            engine.SetRandom(new Random(42));

            var key = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 1, "Leading the Attack");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 2, "Douse the Flames");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 3, "Vanguard Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 4, "Charging Minotaur");
            for (int i = 0; i < 5; i++) {
                session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Crusader"));
            }

            static (int available, int withheld, int expended) CountStates(CharacterSession s) {
                var slots = s.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader");
                int a = slots.Count(sl => sl != null && !string.IsNullOrEmpty(sl.Element) && string.Equals(sl.State, "available", StringComparison.OrdinalIgnoreCase));
                int w = slots.Count(sl => sl != null && !string.IsNullOrEmpty(sl.Element) && string.Equals(sl.State, "withheld", StringComparison.OrdinalIgnoreCase));
                int e = slots.Count(sl => sl != null && !string.IsNullOrEmpty(sl.Element) && string.Equals(sl.State, "expended", StringComparison.OrdinalIgnoreCase));
                return (a, w, e);
            }

            // StartCombat (before first turn): all 5 readied maneuvers are withheld, 0 available
            session.StartCombat();
            Assert.AreEqual((0, 5, 0), CountStates(session));

            // Turn 1 BeginTurn: deals initial 2 granted, 3 withheld
            session.BeginTurn();
            Assert.AreEqual((2, 3, 0), CountStates(session));

            // Expend 1 available maneuver on Turn 1
            var slotsAfterDeal = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader");
            int firstAvail = slotsAfterDeal.ToList().FindIndex(s => s != null && string.Equals(s.State, "available", StringComparison.OrdinalIgnoreCase));
            session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: firstAvail, source: "Crusader"));
            Assert.AreEqual((1, 3, 1), CountStates(session));

            // Turn 1 EndTurn: grants 1 withheld -> 2 available, 2 withheld, 1 expended
            var end1 = session.EndTurn();
            Assert.AreNotEqual(TimelineRefreshRequirement.None, end1.RefreshRequirement);
            Assert.AreEqual((2, 2, 1), CountStates(session));

            // Turn 2 BeginTurn: does not grant or re-deal
            session.BeginTurn();
            Assert.AreEqual((2, 2, 1), CountStates(session));

            // Turn 2 EndTurn: grants 1 withheld -> 3 available, 1 withheld, 1 expended
            session.EndTurn();
            Assert.AreEqual((3, 1, 1), CountStates(session));

            // Turn 3 BeginTurn & EndTurn: grants last withheld -> 4 available, 0 withheld, 1 expended
            session.BeginTurn();
            Assert.AreEqual((3, 1, 1), CountStates(session));
            session.EndTurn();
            Assert.AreEqual((4, 0, 1), CountStates(session));

            // Turn 4 BeginTurn & EndTurn: no withheld remain -> recovers expended & deals fresh 2 available, 3 withheld
            session.BeginTurn();
            Assert.AreEqual((4, 0, 1), CountStates(session));
            session.EndTurn();
            Assert.AreEqual((2, 3, 0), CountStates(session));

            // EndCombat: all readied maneuvers return to available out of combat
            session.EndCombat();
            Assert.AreEqual((5, 0, 0), CountStates(session));
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStudy_Adept_ProjectsIntoTargetKnownSlots_AsFeatBoundSlot() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Steel Wind" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            var warbladeSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            var featSlot = warbladeSlots.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(featSlot, "Feat-bound slot should exist in Warblade known slots.");
            Assert.AreEqual("Steel Wind", featSlot.Element);
            Assert.IsTrue(featSlot.IsFeatBound);
            Assert.AreEqual(ProgressionSlotKey.Advancement(1), featSlot.GrantSlot);
            Assert.IsTrue(warbladeSlots.Any(s => s != null && string.Equals(s.Element, "Steel Wind", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStudy_NonAdept_ProjectsIntoFeatsKnownSlots_AsFeatBoundSlot() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Moment of Perfect Mind" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            var featSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Feats");
            var featSlot = featSlots.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(featSlot, "Feat-bound slot should exist in Feats known slots.");
            Assert.AreEqual("Moment of Perfect Mind", featSlot.Element);
            Assert.IsTrue(featSlot.IsFeatBound);
            Assert.AreEqual(ProgressionSlotKey.Advancement(1), featSlot.GrantSlot);
            Assert.IsTrue(featSlots.Any(s => s != null && string.Equals(s.Element, "Moment of Perfect Mind", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Tome of Battle, p. 32
        [TestMethod]
        public void FeatBoundSlot_CannotBeOverwrittenOrCleared_ThrowsInvalidOperationException() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Steel Wind" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            var warbladeSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            int featSlotIndex = -1;
            for (int i = 0; i < warbladeSlots.Count; i++) {
                if (warbladeSlots[i] != null && warbladeSlots[i].IsFeatBound) {
                    featSlotIndex = i;
                    break;
                }
            }
            Assert.IsTrue(featSlotIndex >= 0, "Feat-bound slot must be found.");

            // Attempting to overwrite throws
            Assert.ThrowsException<InvalidOperationException>(() => {
                session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: featSlotIndex, element: "Iron Heart Surge", source: "Warblade"));
            });

            // Attempting to clear throws
            Assert.ThrowsException<InvalidOperationException>(() => {
                engine.ClearSlot(character.Subsystems["martial_maneuvers"], "maneuvers", featSlotIndex, "Warblade");
            });
        }

        // Source: Tome of Battle, pp. 32, 38, 40
        [TestMethod]
        public void FeatBoundSlot_ReadiedState_PreservedAcrossRecalculations() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Steel Wind" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            var warbladeSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            int featSlotIndex = warbladeSlots.ToList().FindIndex(s => s != null && s.IsFeatBound);
            Assert.IsTrue(featSlotIndex >= 0);

            // Ready the feat-bound maneuver
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: featSlotIndex, source: "Warblade"));
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", featSlotIndex, "Warblade")?.State ?? "empty"));

            // Recalculate session preserves readied state
            session.Recalculate();
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", featSlotIndex, "Warblade")?.State ?? "empty"));

            // Initiate maneuver transitions state to Expended
            session.StartCombat();
            var req = session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: featSlotIndex, source: "Warblade"));
            Assert.AreNotEqual(TimelineRefreshRequirement.None, req);
            Assert.AreEqual("expended", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", featSlotIndex, "Warblade")?.State ?? "empty"));

            // Warblade recovery restores it
            session.ExecuteSubsystemVerb("martial_maneuvers", "recover", new SubsystemTarget(slotGroup: "maneuvers", source: "Warblade"));
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", featSlotIndex, "Warblade")?.State ?? "empty"));
        }

        // Source: Tome of Battle, pp. 22, 32
        [TestMethod]
        public void MartialAdept_LevelUp_PreservesFeatBoundSlots_AndPreventsRetraining() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade"); // Level 1: 3 class + 1 feat = 4
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Steel Wind" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            // Populate class slots 0, 1, 2
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: 0, element: "Moment of Perfect Mind", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: 1, element: "Steely Strike", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: 2, element: "Wind Stride", source: "Warblade"));

            var featSlot = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(featSlot);
            Assert.AreEqual("Steel Wind", featSlot.Element);

            // Level up to Warblade 4 (Table 1-3 allows retraining 1 maneuver at 4th level)
            character.classLevels.Add("Warblade"); // Level 2: 4 class + 1 feat = 5
            character.classLevels.Add("Warblade"); // Level 3: 5 class + 1 feat = 6
            character.classLevels.Add("Warblade"); // Level 4: 5 class + 1 feat = 6
            session.Recalculate();

            Assert.AreEqual(6, session.GetStatistic("maneuvers known:warblade").Value);

            // Normal class slots can be retrained (e.g. slot 0 to Iron Heart Surge)
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: 0, element: "Iron Heart Surge", source: "Warblade"));
            Assert.AreEqual("Iron Heart Surge", session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.Element);

            // Feat-bound slot remains in known slots and cannot be retrained or cleared
            int featIndex = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").ToList().FindIndex(s => s != null && s.IsFeatBound);
            Assert.IsTrue(featIndex >= 0);
            Assert.AreEqual("Steel Wind", session.GetSubsystemSlot("martial_maneuvers", "maneuvers", featIndex, "Warblade")?.Element);

            Assert.ThrowsException<InvalidOperationException>(() => {
                session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: featIndex, element: "Mountain Hammer", source: "Warblade"));
            });

            Assert.ThrowsException<InvalidOperationException>(() => {
                engine.ClearSlot(character.Subsystems["martial_maneuvers"], "maneuvers", featIndex, "Warblade");
            });
        }

        // Source: Tome of Battle, p. 32
        [TestMethod]
        public void Multiclass_TwoAdeptClasses_ProjectsIntoChosenClass() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Crusader"); // Level 3: Warblade and Crusader both present
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(3),
                "Martial Study",
                new Dictionary<string, string> { { "class", "Crusader" }, { "maneuver", "Mountain Hammer" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            // Mountain Hammer must project into Crusader known slots, NOT Warblade
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader").Any(s => s != null && string.Equals(s.Element, "Mountain Hammer", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s != null && string.Equals(s.Element, "Mountain Hammer", StringComparison.OrdinalIgnoreCase)));

            var crusaderFeatSlot = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader").FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(crusaderFeatSlot);
            Assert.AreEqual("Mountain Hammer", crusaderFeatSlot.Element);
            Assert.AreEqual(ProgressionSlotKey.Advancement(3), crusaderFeatSlot.GrantSlot);
        }

        // Source: Tome of Battle, p. 32
        [TestMethod]
        public void SerializationRoundTrip_PreservesFeatBoundSlotProperties() {
            var character = new Character { name = "Martial Study Hero", race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Steel Wind" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;

            int featIndex = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").ToList().FindIndex(s => s != null && s.IsFeatBound);
            Assert.IsTrue(featIndex >= 0);
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: featIndex, source: "Warblade"));

            // Full character serialization round-trip
            JToken json = character.ToJson();
            var restoredChar = new Character((JObject)json);
            var restoredSession = new CharacterSession(restoredChar, catalog);
            var restoredEngine = restoredSession.GetSubsystem("martial_maneuvers")!;

            var restoredSlot = restoredSession.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(restoredSlot);
            Assert.AreEqual("Steel Wind", restoredSlot.Element);
            Assert.IsTrue(restoredSlot.IsFeatBound);
            Assert.AreEqual(ProgressionSlotKey.Advancement(1), restoredSlot.GrantSlot);
            Assert.AreEqual("available", restoredSlot.State);
        }

        // Source: Tome of Battle, p. 32
        [TestMethod]
        public void FeatChoice_UpdatedOrCleared_UpdatesProjectedSlot() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(
                slot1,
                "Martial Study",
                new Dictionary<string, string> { { "maneuver", "Steel Wind" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;

            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s != null && string.Equals(s.Element, "Steel Wind", StringComparison.OrdinalIgnoreCase)));

            // Changing the feat choice updates the projected slot name
            session.SetFeatChoice(slot1, "maneuver", "Stone Bones");
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s != null && string.Equals(s.Element, "Stone Bones", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s != null && string.Equals(s.Element, "Steel Wind", StringComparison.OrdinalIgnoreCase)));

            // Clearing the feat choice removes the projected slot
            session.SetFeatChoice(slot1, "maneuver", "");
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s != null && string.Equals(s.Element, "Stone Bones", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s != null && s.IsFeatBound));
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStance_Adept_ProjectsIntoAdeptStanceSlots_AsFeatBoundSlot() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Punishing Stance" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            // Warblade has 1 base stance known, feat grants +1 -> total 2
            Assert.AreEqual(2, session.GetStatistic("stances known:warblade").Value);

            var stanceSlots = session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade");
            var featSlot = stanceSlots.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(featSlot, "Feat-bound stance slot should exist in Warblade stance slots.");
            Assert.AreEqual("Punishing Stance", featSlot.Element);
            Assert.IsTrue(featSlot.IsFeatBound);
            Assert.AreEqual(ProgressionSlotKey.Advancement(1), featSlot.GrantSlot);
            Assert.IsTrue(stanceSlots.Any(s => s != null && string.Equals(s.Element, "Punishing Stance", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStance_NonAdept_ProjectsIntoFeatsStanceSlots_AsFeatBoundSlot() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Bolstering Voice" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            // Non-adept: stances known:feats = 1, active stances = 1
            Assert.AreEqual(1, session.GetStatistic("stances known:feats").Value);
            Assert.AreEqual(1, session.GetStatistic("active stances").Value);

            var featSlots = session.GetSubsystemSlots("martial_maneuvers", "stances", "Feats");
            var featSlot = featSlots.FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(featSlot, "Feat-bound stance slot should exist in Feats stance slots.");
            Assert.AreEqual("Bolstering Voice", featSlot.Element);
            Assert.IsTrue(featSlot.IsFeatBound);
            Assert.AreEqual(ProgressionSlotKey.Advancement(1), featSlot.GrantSlot);
            Assert.IsTrue(featSlots.Any(s => s != null && string.Equals(s.Element, "Bolstering Voice", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStance_FeatBoundSlot_CannotBeOverwrittenOrCleared_ThrowsInvalidOperationException() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Punishing Stance" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            var warbladeSlots = session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade");
            int featSlotIndex = -1;
            for (int i = 0; i < warbladeSlots.Count; i++) {
                if (warbladeSlots[i] != null && warbladeSlots[i].IsFeatBound) {
                    featSlotIndex = i;
                    break;
                }
            }
            Assert.IsTrue(featSlotIndex >= 0, "Feat-bound stance slot must be found.");

            // Attempting to overwrite throws
            Assert.ThrowsException<InvalidOperationException>(() => {
                session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances"), new SubsystemTarget(slotIndex: featSlotIndex, element: "Hunter's Sense", source: "Warblade"));
            });

            // Attempting to clear throws
            Assert.ThrowsException<InvalidOperationException>(() => {
                engine.ClearSlot(character.Subsystems["martial_maneuvers"], "stances", featSlotIndex, "Warblade");
            });
        }

        // Source: Tome of Battle, pp. 5, 23, 32, 52
        [TestMethod]
        public void MartialStance_FeatBoundSlot_ActiveState_PreservedAcrossRecalculations() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Punishing Stance" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            var warbladeSlots = session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade");
            int featSlotIndex = warbladeSlots.ToList().FindIndex(s => s != null && s.IsFeatBound);
            Assert.IsTrue(featSlotIndex >= 0);

            // Adopt the feat-bound stance
            session.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: featSlotIndex, source: "Warblade"));
            Assert.AreEqual("active", (session.GetSubsystemSlot("martial_maneuvers", "stances", featSlotIndex, "Warblade")?.State ?? "empty"));

            // Recalculate session preserves active stance
            session.Recalculate();
            Assert.AreEqual("active", (session.GetSubsystemSlot("martial_maneuvers", "stances", featSlotIndex, "Warblade")?.State ?? "empty"));
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStance_LateMulticlassAdept_RemainsInFeatsPool() {
            // Level 1 Fighter with Martial Stance, then gains Warblade at Level 2
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Fighter");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Bolstering Voice" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;

            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "stances", "Feats").Any(s => s != null && string.Equals(s.Element, "Bolstering Voice", StringComparison.OrdinalIgnoreCase)));

            // Multiclass to Warblade at level 2
            character.classLevels.Add("Warblade");
            session.Recalculate();

            // Stance must remain in Feats pool, not migrated to Warblade
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "stances", "Feats").Any(s => s != null && string.Equals(s.Element, "Bolstering Voice", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").Any(s => s != null && string.Equals(s.Element, "Bolstering Voice", StringComparison.OrdinalIgnoreCase)));
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStance_Multiclass_TwoAdeptClasses_ProjectsIntoChosenClass() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Crusader"); // Level 3: Warblade and Crusader both present
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(3),
                "Martial Stance",
                new Dictionary<string, string> { { "class", "Crusader" }, { "stance", "Iron Guard's Glare" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            // Iron Guard's Glare must project into Crusader stance slots, NOT Warblade
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "stances", "Crusader").Any(s => s != null && string.Equals(s.Element, "Iron Guard's Glare", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").Any(s => s != null && string.Equals(s.Element, "Iron Guard's Glare", StringComparison.OrdinalIgnoreCase)));

            var crusaderFeatSlot = session.GetSubsystemSlots("martial_maneuvers", "stances", "Crusader").FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(crusaderFeatSlot);
            Assert.AreEqual("Iron Guard's Glare", crusaderFeatSlot.Element);
            Assert.AreEqual(ProgressionSlotKey.Advancement(3), crusaderFeatSlot.GrantSlot);
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStance_SerializationRoundTrip_PreservesFeatBoundSlotProperties() {
            var character = new Character { name = "Martial Stance Hero", race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Punishing Stance" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;

            int featIndex = session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").ToList().FindIndex(s => s != null && s.IsFeatBound);
            Assert.IsTrue(featIndex >= 0);
            session.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: featIndex, source: "Warblade"));

            // Full character serialization round-trip
            JToken json = character.ToJson();
            var restoredChar = new Character((JObject)json);
            var restoredSession = new CharacterSession(restoredChar, catalog);
            var restoredEngine = restoredSession.GetSubsystem("martial_maneuvers")!;

            var restoredSlot = restoredSession.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").FirstOrDefault(s => s != null && s.IsFeatBound);
            Assert.IsNotNull(restoredSlot);
            Assert.AreEqual("Punishing Stance", restoredSlot.Element);
            Assert.IsTrue(restoredSlot.IsFeatBound);
            Assert.AreEqual(ProgressionSlotKey.Advancement(1), restoredSlot.GrantSlot);
            Assert.AreEqual("active", restoredSlot.State);
        }

        // Source: Tome of Battle, pp. 32, 52
        [TestMethod]
        public void MartialStance_FeatChoice_UpdatedOrCleared_UpdatesProjectedSlot() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(
                slot1,
                "Martial Stance",
                new Dictionary<string, string> { { "stance", "Punishing Stance" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;

            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").Any(s => s != null && string.Equals(s.Element, "Punishing Stance", StringComparison.OrdinalIgnoreCase)));

            // Changing the feat choice updates the projected stance name
            session.SetFeatChoice(slot1, "stance", "Hunter's Sense");
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").Any(s => s != null && string.Equals(s.Element, "Hunter's Sense", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").Any(s => s != null && string.Equals(s.Element, "Punishing Stance", StringComparison.OrdinalIgnoreCase)));

            // Clearing the feat choice removes the projected slot
            session.SetFeatChoice(slot1, "stance", "");
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").Any(s => s != null && string.Equals(s.Element, "Hunter's Sense", StringComparison.OrdinalIgnoreCase)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").Any(s => s != null && s.IsFeatBound));
        }

        [TestMethod]
        public void ProjectFeatSlots_SameManeuverAsClassProgression_DoesNotHijackClassSlot() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade"); // Level 1 Warblade: 3 class slots + 1 feat slot = 4
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(
                slot1,
                "Martial Study",
                new Dictionary<string, string> { { "class", "Warblade" }, { "maneuver", "Steel Wind" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            // Populate class slot 0 with the EXACT same maneuver name ("Steel Wind")
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: 0, element: "Steel Wind", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: 1, element: "Steely Strike", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: 2, element: "Moment of Perfect Mind", source: "Warblade"));

            session.Recalculate();

            var knownSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").ToList();
            Assert.AreEqual(4, knownSlots.Count, "Warblade should have 3 class slots + 1 feat slot.");

            // Slot 0 (class progression slot) must NOT be feat-bound
            Assert.IsNotNull(knownSlots[0]);
            Assert.AreEqual("Steel Wind", knownSlots[0].Element);
            Assert.IsFalse(knownSlots[0].IsFeatBound, "Class progression slot should never be hijacked into a feat-bound slot.");
            Assert.IsNull(knownSlots[0].GrantSlot);

            // Feat slot (slot 3) must be the dedicated feat-bound slot
            Assert.IsNotNull(knownSlots[3]);
            Assert.AreEqual("Steel Wind", knownSlots[3].Element);
            Assert.IsTrue(knownSlots[3].IsFeatBound, "Feat slot should be dedicated and marked IsFeatBound.");
            Assert.AreEqual(slot1, knownSlots[3].GrantSlot);

            // Class slot 0 should still be retrainable / modifiable as a normal class slot
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers"), new SubsystemTarget(slotIndex: 0, element: "Douse the Flames", source: "Warblade"));
            Assert.AreEqual("Douse the Flames", session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.Element);
            Assert.AreEqual("Steel Wind", session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 3, "Warblade")?.Element);
        }

        [TestMethod]
        public void ProjectFeatSlots_SameStanceAsClassProgression_DoesNotHijackClassSlot() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade"); // Level 1 Warblade: 1 class stance + 1 feat stance = 2
            var slot1 = ProgressionSlotKey.Advancement(1);
            character.feats.Add(new FeatAssignment(
                slot1,
                "Martial Stance",
                new Dictionary<string, string> { { "class", "Warblade" }, { "stance", "Punishing Stance" } }));

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.IsNotNull(engine);

            // Populate class stance slot 0 with the EXACT same stance name ("Punishing Stance")
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances"), new SubsystemTarget(slotIndex: 0, element: "Punishing Stance", source: "Warblade"));

            session.Recalculate();

            var stanceSlots = session.GetSubsystemSlots("martial_maneuvers", "stances", "Warblade").ToList();
            Assert.AreEqual(2, stanceSlots.Count, "Warblade should have 1 class stance slot + 1 feat stance slot.");

            // Slot 0 (class progression slot) must NOT be feat-bound
            Assert.IsNotNull(stanceSlots[0]);
            Assert.AreEqual("Punishing Stance", stanceSlots[0].Element);
            Assert.IsFalse(stanceSlots[0].IsFeatBound, "Class progression stance slot should never be hijacked into a feat-bound slot.");
            Assert.IsNull(stanceSlots[0].GrantSlot);

            // Feat slot (slot 1) must be dedicated feat-bound slot
            Assert.IsNotNull(stanceSlots[1]);
            Assert.AreEqual("Punishing Stance", stanceSlots[1].Element);
            Assert.IsTrue(stanceSlots[1].IsFeatBound, "Feat stance slot should be dedicated and marked IsFeatBound.");
            Assert.AreEqual(slot1, stanceSlots[1].GrantSlot);
        }

        // Source: Tome of Battle, pp. 8-10, 38, 40
        [TestMethod]
        public void Crusader_CombatLifecycle_WithholdsOnStart_DealsOnFirstTurn_GrantsOnEndTurn_ResetsOnEndAndTenRoundOoc() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Crusader"); // Level 1: 5 maneuvers known, 5 readied, 2 granted

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;
            engine.SetRandom(new Random(42));

            string[] maneuvers = {
                "Crusader's Strike",
                "Douse the Flames",
                "Leading the Attack",
                "Stone Bones",
                "Vanguard Strike"
            };
            for (int i = 0; i < maneuvers.Length; i++) {
                session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: i, element: maneuvers[i], source: "Crusader"));
            }

            // Combat start (before first turn): withholds all 5 readied maneuvers
            var startRes = session.StartCombat();
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, startRes.RefreshRequirement);
            var slots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader").ToList();
            Assert.AreEqual(0, slots.Count(s => s.State == "available"));
            Assert.AreEqual(5, slots.Count(s => s.State == "withheld"));

            // Turn 1 BeginTurn: deals 2 available, 3 withheld
            session.BeginTurn();
            slots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader").ToList();
            Assert.AreEqual(2, slots.Count(s => s.State == "available"));
            Assert.AreEqual(3, slots.Count(s => s.State == "withheld"));

            // Turn 1 EndTurn: grants 1 withheld -> 3 available, 2 withheld
            session.EndTurn();
            slots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader").ToList();
            Assert.AreEqual(3, slots.Count(s => s.State == "available"));
            Assert.AreEqual(2, slots.Count(s => s.State == "withheld"));

            // Turns 2, 3, 4: turn 2 end -> 4/1, turn 3 end -> 5/0, turn 4 end -> empty withheld triggers reshuffle -> 2 available, 3 withheld
            for (int t = 0; t < 3; t++) {
                session.BeginTurn();
                session.EndTurn();
            }
            slots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader").ToList();
            Assert.AreEqual(2, slots.Count(s => s.State == "available"));
            Assert.AreEqual(3, slots.Count(s => s.State == "withheld"));

            // Combat end: resets all !unreadied maneuvers to available
            var endRes = session.EndCombat();
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, endRes.RefreshRequirement);
            slots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Crusader").ToList();
            Assert.AreEqual(5, slots.Count(s => s.State == "available"));

            // Out of combat: expend 1, advance 10 rounds -> resets to available
            session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Crusader"));
            Assert.AreEqual("expended", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Crusader")?.State ?? "empty"));
            var oocRes = session.AdvanceTimeline(10);
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, oocRes.RefreshRequirement);
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Crusader")?.State ?? "empty"));
        }

        // Source: Tome of Battle, pp. 38, 40
        [TestMethod]
        public void Swordsage_CombatLifecycle_ResetsReadiedOnStartEndAndTenRoundOoc_NoOpPerRound() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Swordsage"); // Level 1: 6 maneuvers known, 4 readied

            var session = new CharacterSession(character, catalog);
            var engine = session.GetSubsystem("martial_maneuvers")!;

            string[] maneuvers = {
                "Burning Blade",
                "Distracting Ember",
                "Moment of Perfect Mind",
                "Sapphire Nightmare Blade",
                "Shadow Blade Technique",
                "Sudden Leap"
            };
            for (int i = 0; i < 4; i++) {
                session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", i < 2 ? "expended" : "available"), new SubsystemTarget(slotIndex: i, element: maneuvers[i], source: "Swordsage"));
            }
            for (int i = 4; i < 6; i++) {
                session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "unreadied"), new SubsystemTarget(slotIndex: i, element: maneuvers[i], source: "Swordsage"));
            }

            // Combat start: resets !unreadied (expended -> available), leaves unreadied untouched
            var startRes = session.StartCombat();
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, startRes.RefreshRequirement);
            var slots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Swordsage").ToList();
            Assert.AreEqual(4, slots.Count(s => s.State == "available"));
            Assert.AreEqual(2, slots.Count(s => s.State == "unreadied"));

            // In combat round advance: no-op for Swordsage
            session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Swordsage"));
            session.AdvanceTimeline(1);
            Assert.AreEqual("expended", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Swordsage")?.State ?? "empty"));

            // Combat end: resets expended -> available, leaves unreadied untouched
            var endRes = session.EndCombat();
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, endRes.RefreshRequirement);
            slots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Swordsage").ToList();
            Assert.AreEqual(4, slots.Count(s => s.State == "available"));
            Assert.AreEqual(2, slots.Count(s => s.State == "unreadied"));

            // Out of combat: 9 rounds does not reset, 10th round resets
            session.ExecuteSubsystemVerb("martial_maneuvers", "expend", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Swordsage"));
            session.AdvanceTimeline(9);
            Assert.AreEqual("expended", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Swordsage")?.State ?? "empty"));

            session.AdvanceTimeline(1);
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Swordsage")?.State ?? "empty"));
            Assert.AreEqual("unreadied", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 4, "Swordsage")?.State ?? "empty"));
        }

        // Source: Tome of Battle, pp. 10, 16, 22
        [TestMethod]
        public void SingleClass_Adepts_GetProgressionSlots_ReturnsExactManeuverAndStanceCountsPerLevel() {
            // Warblade 1..5: maneuvers delta (3, 1, 1, 0, 1), stances delta (1, 0, 0, 1, 0)
            var warblade = new Character();
            warblade.classLevels.Clear();
            for (int i = 0; i < 5; i++) warblade.classLevels.Add("Warblade");
            // Even with Martial Study at level 3, class-granted maneuver count at level 3 must remain 1
            warblade.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(3),
                "Martial Study",
                new Dictionary<string, string> { { "class", "Warblade" }, { "maneuver", "Burning Blade" } }));
            var wbSession = new CharacterSession(warblade, catalog);

            int[] expectedWbManeuvers = { 3, 1, 1, 0, 1 };
            int[] expectedWbStances = { 1, 0, 0, 1, 0 };
            for (int lvlIdx = 0; lvlIdx < 5; lvlIdx++) {
                var descriptors = wbSession.GetProgressionSlots(lvlIdx);
                var man = descriptors.FirstOrDefault(d => d.SlotGroup == "maneuvers");
                var sta = descriptors.FirstOrDefault(d => d.SlotGroup == "stances");

                Assert.IsNotNull(man, $"Expected maneuvers descriptor at Warblade level {lvlIdx + 1}");
                Assert.AreEqual("martial_maneuvers", man!.SubsystemId);
                Assert.AreEqual("Maneuvers Known", man.Label);
                Assert.AreEqual("Warblade", man.Source);
                Assert.AreEqual(ProgressionSlotKey.Class("Warblade", lvlIdx + 1), man.GrantKey);
                Assert.AreEqual(expectedWbManeuvers[lvlIdx], man.SlotCount, $"Warblade maneuvers at level {lvlIdx + 1}");
                Assert.AreEqual((lvlIdx + 1) >= 4 && (lvlIdx + 1) % 2 == 0, man.CanSwap);

                Assert.IsNotNull(sta, $"Expected stances descriptor at Warblade level {lvlIdx + 1}");
                Assert.AreEqual("Stances Known", sta!.Label);
                Assert.AreEqual(expectedWbStances[lvlIdx], sta.SlotCount, $"Warblade stances at level {lvlIdx + 1}");
                Assert.IsFalse(sta.CanSwap);
            }

            // Crusader 1..2: maneuvers delta (5, 0), stances delta (1, 0)
            var crusader = new Character();
            crusader.classLevels.Clear();
            crusader.classLevels.Add("Crusader");
            crusader.classLevels.Add("Crusader");
            var crSession = new CharacterSession(crusader, catalog);
            Assert.AreEqual(5, crSession.GetProgressionSlots(0).First(d => d.SlotGroup == "maneuvers").SlotCount);
            Assert.AreEqual(1, crSession.GetProgressionSlots(0).First(d => d.SlotGroup == "stances").SlotCount);
            Assert.AreEqual(0, crSession.GetProgressionSlots(1).First(d => d.SlotGroup == "maneuvers").SlotCount);
            Assert.AreEqual(0, crSession.GetProgressionSlots(1).First(d => d.SlotGroup == "stances").SlotCount);

            // Swordsage 1..2: maneuvers delta (6, 1), stances delta (1, 1)
            var swordsage = new Character();
            swordsage.classLevels.Clear();
            swordsage.classLevels.Add("Swordsage");
            swordsage.classLevels.Add("Swordsage");
            var ssSession = new CharacterSession(swordsage, catalog);
            Assert.AreEqual(6, ssSession.GetProgressionSlots(0).First(d => d.SlotGroup == "maneuvers").SlotCount);
            Assert.AreEqual(1, ssSession.GetProgressionSlots(0).First(d => d.SlotGroup == "stances").SlotCount);
            Assert.AreEqual(1, ssSession.GetProgressionSlots(1).First(d => d.SlotGroup == "maneuvers").SlotCount);
            Assert.AreEqual(1, ssSession.GetProgressionSlots(1).First(d => d.SlotGroup == "stances").SlotCount);

            // Non-adept Fighter returns empty
            var fighter = new Character();
            fighter.classLevels.Clear();
            fighter.classLevels.Add("Fighter");
            var fgSession = new CharacterSession(fighter, catalog);
            Assert.AreEqual(0, fgSession.GetProgressionSlots(0).Count);
        }

        // Source: Tome of Battle, p. 22
        [TestMethod]
        public void SetProgressionSlot_And_ClearProgressionSlot_PersistClassGrantedSlotsDeterministicallyByOrdinal() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            var session = new CharacterSession(character, catalog);

            var wb1Key = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1Key, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1Key, 2, "Leading the Attack");
            session.SetProgressionSlot("martial_maneuvers", "stances", wb1Key, 0, "Punishing Stance");

            var slots = session.GetProgressionSlots(0);
            var man = slots.First(d => d.SlotGroup == "maneuvers");
            Assert.AreEqual(3, man.SelectedElements.Count);
            Assert.AreEqual("Steel Wind", man.SelectedElements[0]);
            Assert.AreEqual("", man.SelectedElements[1]);
            Assert.AreEqual("Leading the Attack", man.SelectedElements[2]);

            var sta = slots.First(d => d.SlotGroup == "stances");
            Assert.AreEqual("Punishing Stance", sta.SelectedElements[0]);

            var engine = session.GetSubsystem("martial_maneuvers")!;
            var taggedManeuvers = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade")
                .Where(s => s.GrantSlot != null && s.GrantSlot.Equals(wb1Key))
                .ToList();
            Assert.AreEqual(3, taggedManeuvers.Count);
            Assert.IsTrue(taggedManeuvers.All(s => !s.IsFeatBound), "Class-granted slots must not be marked IsFeatBound.");

            // Clearing ordinal 0 must not shift ordinal 2
            session.ClearProgressionSlot("martial_maneuvers", "maneuvers", wb1Key, 0);
            man = session.GetProgressionSlots(0).First(d => d.SlotGroup == "maneuvers");
            Assert.AreEqual("", man.SelectedElements[0]);
            Assert.AreEqual("", man.SelectedElements[1]);
            Assert.AreEqual("Leading the Attack", man.SelectedElements[2]);
        }

        // Source: Tome of Battle, pp. 10, 22, 31
        [TestMethod]
        public void Multiclass_ClassGrantedSlots_PreserveClassLevelProvenance_And_FeatSourcedManeuversStayLocked() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Warblade"); // Level 1: Warblade 1
            character.classLevels.Add("Crusader"); // Level 2: Crusader 1
            character.classLevels.Add("Warblade"); // Level 3: Warblade 2
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string> { { "class", "Warblade" }, { "maneuver", "Burning Blade" } }));

            var session = new CharacterSession(character, catalog);
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            var cr1 = ProgressionSlotKey.Class("Crusader", 1);
            var wb2 = ProgressionSlotKey.Class("Warblade", 2);

            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", cr1, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb2, 0, "Action Before Thought");

            Assert.AreEqual(wb1, session.GetProgressionSlots(0).First(d => d.SlotGroup == "maneuvers").GrantKey);
            Assert.AreEqual(cr1, session.GetProgressionSlots(1).First(d => d.SlotGroup == "maneuvers").GrantKey);
            Assert.AreEqual(wb2, session.GetProgressionSlots(2).First(d => d.SlotGroup == "maneuvers").GrantKey);

            // GetSessionAtLevel(2) must include Warblade 1, Crusader 1, and Advancement(1) feat, but exclude Warblade 2
            var lvl2Session = session.GetSessionAtLevel(2);
            var lvl2WbSlots = lvl2Session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            Assert.IsTrue(lvl2WbSlots.Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
            Assert.IsTrue(lvl2WbSlots.Any(s => s.Element == "Burning Blade" && Equals(s.GrantSlot, ProgressionSlotKey.Advancement(1))));
            Assert.IsFalse(lvl2WbSlots.Any(s => s.Element == "Action Before Thought"));

            // Retrain level 3 (Warblade 2) to Fighter -> prunes Warblade 2, keeps Warblade 1, Crusader 1, and feat-sourced Burning Blade
            session.SetClassLevel(2, "Fighter");

            var engine = session.GetSubsystem("martial_maneuvers")!;
            var wbSlotsAfter = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            Assert.IsFalse(wbSlotsAfter.Any(s => Equals(s.GrantSlot, wb2)), "Orphaned Warblade 2 slot must be pruned.");
            Assert.IsTrue(wbSlotsAfter.Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
            var featSlot = wbSlotsAfter.FirstOrDefault(s => Equals(s.GrantSlot, ProgressionSlotKey.Advancement(1)));
            Assert.IsNotNull(featSlot);
            Assert.AreEqual("Burning Blade", featSlot!.Element);
            Assert.IsTrue(featSlot.IsFeatBound);
        }

        // Source: Tome of Battle, pp. 10, 22
        [TestMethod]
        public void ReorderingClassLevels_PrunesOrphanedClassSlotsInRecalculate() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Crusader"); // Crusader 1
            character.classLevels.Add("Warblade"); // Warblade 1
            character.classLevels.Add("Warblade"); // Warblade 2

            var session = new CharacterSession(character, catalog);
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            var wb2 = ProgressionSlotKey.Class("Warblade", 2);

            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb2, 0, "Action Before Thought");

            // Change level 2 from Warblade to Crusader -> remaining Warblade is now Warblade 1; Warblade 2 is orphaned
            session.SetClassLevel(1, "Crusader");

            var wbSlots = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            Assert.IsTrue(wbSlots.Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
            Assert.IsFalse(wbSlots.Any(s => Equals(s.GrantSlot, wb2)));
        }

        // Source: Tome of Battle, p. 22
        [TestMethod]
        public void SetProgressionSwap_CommitsAtomically_RevertsOnClear_AndRoundTripsJson() {
            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 4; i++) character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 1, "Sudden Leap");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 2, "Leading the Attack");

            var engine = session.GetSubsystem("martial_maneuvers")!;
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Warblade"));
            Assert.AreEqual("available", (session.GetSubsystemSlot("martial_maneuvers", "maneuvers", 0, "Warblade")?.State ?? "empty"));

            // Commit atomic swap at Warblade 4: Steel Wind -> Mountain Hammer
            session.SetProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 4, "Steel Wind", "Mountain Hammer");

            var slot = session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").First(s => Equals(s.GrantSlot, wb1) && s.Element == "Mountain Hammer");
            Assert.AreEqual("unreadied", slot.State, "Swapped-in maneuver must reset to default state.");
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s.Element == "Steel Wind"));
            Assert.AreEqual(1, character.Subsystems["martial_maneuvers"].Swaps.Count);
            Assert.AreEqual("Steel Wind", character.Subsystems["martial_maneuvers"].Swaps[0].OldElement);
            Assert.AreEqual("Mountain Hammer", character.Subsystems["martial_maneuvers"].Swaps[0].NewElement);

            // JSON round-trip preserves Swaps
            var stateJson = (JObject)character.Subsystems["martial_maneuvers"].ToJson();
            var restoredState = new SubsystemState(stateJson);
            Assert.AreEqual(1, restoredState.Swaps.Count);
            Assert.AreEqual("maneuvers", restoredState.Swaps[0].SlotGroup);
            Assert.AreEqual("Warblade", restoredState.Swaps[0].Source);
            Assert.AreEqual(4, restoredState.Swaps[0].ClassLevel);
            Assert.AreEqual("Steel Wind", restoredState.Swaps[0].OldElement);
            Assert.AreEqual("Mountain Hammer", restoredState.Swaps[0].NewElement);

            // Clearing swap reverts back to Steel Wind and removes ledger entry
            session.ClearProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 4);
            Assert.AreEqual(0, character.Subsystems["martial_maneuvers"].Swaps.Count);
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s.Element == "Mountain Hammer"));

            // Empty either side also reverts cleanly
            session.SetProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 4, "Steel Wind", "Mountain Hammer");
            session.SetProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 4, "Steel Wind", "");
            Assert.AreEqual(0, character.Subsystems["martial_maneuvers"].Swaps.Count);
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
        }

        // Source: Tome of Battle, p. 22
        [TestMethod]
        public void ChainedSwaps_GetSessionAtLevel_RevertsInReverseOrder_And_RecalculatePrunesOrphanedSwaps() {
            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 6; i++) character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 1, "Sudden Leap");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 2, "Leading the Attack");

            // Chained swaps: Steel Wind -> Mountain Hammer (Wb 4) -> White Raven Tactics (Wb 6)
            session.SetProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 4, "Steel Wind", "Mountain Hammer");
            session.SetProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 6, "Mountain Hammer", "White Raven Tactics");

            // Level 3 snapshot: both swaps reverted in reverse order -> Steel Wind
            var lvl3Slots = session.GetSessionAtLevel(3).GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            Assert.IsTrue(lvl3Slots.Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
            Assert.IsFalse(lvl3Slots.Any(s => s.Element == "Mountain Hammer" || s.Element == "White Raven Tactics"));

            // Level 5 snapshot: Wb 6 reverted, Wb 4 kept -> Mountain Hammer
            var lvl5Slots = session.GetSessionAtLevel(5).GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            Assert.IsTrue(lvl5Slots.Any(s => s.Element == "Mountain Hammer" && Equals(s.GrantSlot, wb1)));
            Assert.IsFalse(lvl5Slots.Any(s => s.Element == "Steel Wind" || s.Element == "White Raven Tactics"));

            // Level 6 snapshot: live -> White Raven Tactics
            var lvl6Slots = session.GetSessionAtLevel(6).GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade");
            Assert.IsTrue(lvl6Slots.Any(s => s.Element == "White Raven Tactics" && Equals(s.GrantSlot, wb1)));

            // Drop levels 4, 5, 6 -> Recalculate prunes both swaps in reverse order -> Steel Wind
            session.RemoveLastLevel();
            session.RemoveLastLevel();
            session.RemoveLastLevel();

            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.AreEqual(0, character.Subsystems["martial_maneuvers"].Swaps.Count);
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s.Element == "White Raven Tactics" || s.Element == "Mountain Hammer"));
        }

        // Source: Tome of Battle, pp. 10, 22, 31
        [TestMethod]
        public void GetSwapOutCandidates_ExcludesFeatSourced_OtherClass_AndSameOrLaterLevelManeuvers() {
            var character = new Character();
            character.classLevels.Clear();
            character.classLevels.Add("Warblade"); // L1: Warblade 1
            character.classLevels.Add("Crusader"); // L2: Crusader 1
            character.classLevels.Add("Warblade"); // L3: Warblade 2
            character.classLevels.Add("Warblade"); // L4: Warblade 3
            character.classLevels.Add("Warblade"); // L5: Warblade 4 (swap level!)
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string> { { "class", "Warblade" }, { "maneuver", "Burning Blade" } }));

            var session = new CharacterSession(character, catalog);
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            var cr1 = ProgressionSlotKey.Class("Crusader", 1);
            var wb2 = ProgressionSlotKey.Class("Warblade", 2);
            var wb3 = ProgressionSlotKey.Class("Warblade", 3);

            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", cr1, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb2, 0, "Action Before Thought");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb3, 0, "Wall of Blades");

            // At levelIndex 4 (char level 5, Warblade 4):
            // Candidates must include Warblade 1..3 (Steel Wind, Action Before Thought, Wall of Blades)
            // Must exclude feat-sourced Burning Blade, Crusader's Strike (other class)
            var candidates = session.GetSwapOutCandidates(4, "martial_maneuvers", "maneuvers", "Warblade")
                .Select(e => e.Name)
                .ToList();
            CollectionAssert.Contains(candidates, "Steel Wind");
            CollectionAssert.Contains(candidates, "Action Before Thought");
            CollectionAssert.Contains(candidates, "Wall of Blades");
            CollectionAssert.DoesNotContain(candidates, "Burning Blade");
            CollectionAssert.DoesNotContain(candidates, "Crusader's Strike");

            // At levelIndex 3 (char level 4, Warblade 3): Wall of Blades (acquired at L4) is excluded
            var lvl3Candidates = session.GetSwapOutCandidates(3, "martial_maneuvers", "maneuvers", "Warblade")
                .Select(e => e.Name)
                .ToList();
            CollectionAssert.Contains(lvl3Candidates, "Steel Wind");
            CollectionAssert.Contains(lvl3Candidates, "Action Before Thought");
            CollectionAssert.DoesNotContain(lvl3Candidates, "Wall of Blades");
        }

        // Source: Tome of Battle, p. 22
        [TestMethod]
        public void ChainedSwaps_ClearingEarlierSwapOutOfOrder_RelinksLaterSwapAndPreservesChainConsistency() {
            var character = new Character();
            character.classLevels.Clear();
            for (int i = 0; i < 6; i++) character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);
            var wb1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 1, "Sudden Leap");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", wb1, 2, "Leading the Attack");

            // Chained swaps: Steel Wind -> Mountain Hammer (Wb 4) -> White Raven Tactics (Wb 6)
            session.SetProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 4, "Steel Wind", "Mountain Hammer");
            session.SetProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 6, "Mountain Hammer", "White Raven Tactics");

            // Clear earlier swap (Wb 4) out of order while Wb 6 swap is still active
            session.ClearProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 4);

            var engine = session.GetSubsystem("martial_maneuvers")!;
            Assert.AreEqual(1, character.Subsystems["martial_maneuvers"].Swaps.Count);
            Assert.AreEqual("Steel Wind", character.Subsystems["martial_maneuvers"].Swaps[0].OldElement);
            Assert.AreEqual("White Raven Tactics", character.Subsystems["martial_maneuvers"].Swaps[0].NewElement);
            Assert.AreEqual(6, character.Subsystems["martial_maneuvers"].Swaps[0].ClassLevel);
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s.Element == "White Raven Tactics" && Equals(s.GrantSlot, wb1)));

            // Clearing the remaining Wb 6 swap now reverts directly back to Steel Wind
            session.ClearProgressionSwap("martial_maneuvers", "maneuvers", "Warblade", 6);
            Assert.AreEqual(0, character.Subsystems["martial_maneuvers"].Swaps.Count);
            Assert.IsTrue(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s.Element == "Steel Wind" && Equals(s.GrantSlot, wb1)));
            Assert.IsFalse(session.GetSubsystemSlots("martial_maneuvers", "maneuvers", "Warblade").Any(s => s.Element == "White Raven Tactics"));
        }

        // Source: Tome of Battle, pp. 9, 15, 21
        [TestMethod]
        public void InitiatorClass_DisciplineAccess_ValidatesAllowedDisciplines() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Swordsage");

            var session = new CharacterSession(character, catalog);

            var wbCtx = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                choiceValue: "",
                acquisitionLevel: 1,
                targetSource: "Warblade",
                descriptor: new ChoiceDescriptor("maneuvers", "Maneuvers", "SubsystemElements", "maneuver", slotGroup: "maneuvers"),
                slot: ProgressionSlotKey.Class("Warblade", 1),
                slotIndex: 0);
            var wbWarnings = session.ValidateProgressionChoices(wbCtx, new[] { "Steel Wind", "Crusader's Strike", "Burning Blade" });
            Assert.AreEqual(0, wbWarnings["Steel Wind"].Count, "Warblade should allow Iron Heart.");
            Assert.IsTrue(wbWarnings["Crusader's Strike"].Any(w => w.Category == ValidationCategory.Invalid), "Warblade should disallow Devoted Spirit.");
            Assert.IsTrue(wbWarnings["Burning Blade"].Any(w => w.Category == ValidationCategory.Invalid), "Warblade should disallow Desert Wind.");

            var crCtx = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                choiceValue: "",
                acquisitionLevel: 2,
                targetSource: "Crusader",
                descriptor: new ChoiceDescriptor("maneuvers", "Maneuvers", "SubsystemElements", "maneuver", slotGroup: "maneuvers"),
                slot: ProgressionSlotKey.Class("Crusader", 1),
                slotIndex: 0);
            var crWarnings = session.ValidateProgressionChoices(crCtx, new[] { "Crusader's Strike", "Steel Wind" });
            Assert.AreEqual(0, crWarnings["Crusader's Strike"].Count, "Crusader should allow Devoted Spirit.");
            Assert.IsTrue(crWarnings["Steel Wind"].Any(w => w.Category == ValidationCategory.Invalid), "Crusader should disallow Iron Heart.");

            var ssCtx = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                choiceValue: "",
                acquisitionLevel: 3,
                targetSource: "Swordsage",
                descriptor: new ChoiceDescriptor("maneuvers", "Maneuvers", "SubsystemElements", "maneuver", slotGroup: "maneuvers"),
                slot: ProgressionSlotKey.Class("Swordsage", 1),
                slotIndex: 0);
            var ssWarnings = session.ValidateProgressionChoices(ssCtx, new[] { "Burning Blade", "Leading the Attack" });
            Assert.AreEqual(0, ssWarnings["Burning Blade"].Count, "Swordsage should allow Desert Wind.");
            Assert.IsTrue(ssWarnings["Leading the Attack"].Any(w => w.Category == ValidationCategory.Invalid), "Swordsage should disallow White Raven.");
        }

        // Source: Tome of Battle, pp. 31–32
        [TestMethod]
        public void MartialStudy_And_MartialStance_BypassClassDisciplineAccess_WhenBoundToAdept() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string> { { "class", "Warblade" } }));

            var session = new CharacterSession(character, catalog);
            var martialStudy = catalog.GetFeat("Martial Study");
            var maneuverDesc = martialStudy.Choices.First(c => c.Id == "maneuver");

            var featCtx = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                choiceValue: "Crusader's Strike",
                acquisitionLevel: 1,
                targetSource: "Warblade",
                descriptor: maneuverDesc,
                slot: ProgressionSlotKey.Advancement(1));

            var warnings = session.ValidateProgressionChoice(featCtx);
            Assert.AreEqual(0, warnings.Count, "Martial Study bound to Warblade should allow off-discipline maneuvers.");
        }

        // Source: Tome of Battle, pp. 50–93
        [TestMethod]
        public void AllStancesInCatalog_HaveBenefitsDefined() {
            var def = catalog.GetSubsystem("martial_maneuvers");
            var stances = def.Elements.Values.Where(e => string.Equals(e.Type, "Stance", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.AreEqual(46, stances.Count);
            foreach (var stance in stances) {
                var benefits = stance.GetEffects("benefits");
                Assert.IsTrue(benefits.Count > 0, $"Stance '{stance.Name}' is missing effects.benefits.");
            }
        }

        // Source: Tome of Battle, pp. 54, 57, 63, 69, 77, 86, 88, 90, 92, 93
        [TestMethod]
        public void ActiveStance_ProjectsStaticDynamicSpeedAndSourceScaledEffects() {
            // 1. Warblade 6: Tactics of the Wolf (+floor(IL/2) = +3 damage when flanking) & Punishing Stance (-2 AC, +1d6 melee)
            var wb = new Character { race = "Human" };
            wb.classLevels.Clear();
            for (int i = 0; i < 6; i++) wb.classLevels.Add("Warblade");
            var wbSession = new CharacterSession(wb, catalog);
            var wbStanceKey = ProgressionSlotKey.Class("Warblade", 1);
            wbSession.SetProgressionSlot("martial_maneuvers", "stances", wbStanceKey, 0, "Punishing Stance");
            wbSession.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 0, source: "Warblade"));

            var baselineAc = wbSession.GetStatistic("AC").Value;
            wbSession.ExecuteSubsystemVerb("martial_maneuvers", "exit_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 0, source: "Warblade"));
            var normalAc = wbSession.GetStatistic("AC").Value;
            Assert.AreEqual(normalAc - 2, baselineAc, "Punishing Stance should apply -2 AC.");

            var dummyMelee = new Attack("Longsword", 0, new DiceGroup(1, 8));
            wbSession.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 0, source: "Warblade"));
            Assert.IsTrue(wbSession.Dynamic.Effects.GetExtraDice(wbSession.Dynamic.EquippedItems, dummyMelee).Any(d => d.ToString() == "1d6"), "Punishing Stance should add 1d6 melee damage.");
            wbSession.ExecuteSubsystemVerb("martial_maneuvers", "exit_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 0, source: "Warblade"));

            // Tactics of the Wolf with flanking flag
            var wbStance4 = ProgressionSlotKey.Class("Warblade", 4);
            wbSession.SetProgressionSlot("martial_maneuvers", "stances", wbStance4, 0, "Tactics of the Wolf");
            wbSession.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 1, source: "Warblade"));
            wbSession.SetFlag("flanking", true);
            int wolfDmg = wbSession.Dynamic.Effects.GetDamageModifiers(wbSession.Dynamic.EquippedItems, dummyMelee).Sum(m => m.ComputeAmount(wbSession.Dynamic.Effects, wbSession.Dynamic.EquippedItems));
            Assert.AreEqual(3, wolfDmg, "Tactics of the Wolf should grant +3 damage (floor(6/2)) while flanking.");
            wbSession.SetFlag("flanking", false);

            // Blood in the Water with controllable parameter
            wbSession.SetProgressionSlot("martial_maneuvers", "stances", wbStance4, 0, "Blood in the Water");
            wbSession.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 1, source: "Warblade"));
            int bitwAtkBefore = wbSession.Dynamic.Effects.GetAttackModifiers(wbSession.Dynamic.EquippedItems, dummyMelee).Sum(m => m.ComputeAmount(wbSession.Dynamic.Effects, wbSession.Dynamic.EquippedItems));
            int bitwDmgBefore = wbSession.Dynamic.Effects.GetDamageModifiers(wbSession.Dynamic.EquippedItems, dummyMelee).Sum(m => m.ComputeAmount(wbSession.Dynamic.Effects, wbSession.Dynamic.EquippedItems));
            wbSession.SetParameter("Blood in the Water crits", 2);
            int bitwAtkAfter = wbSession.Dynamic.Effects.GetAttackModifiers(wbSession.Dynamic.EquippedItems, dummyMelee).Sum(m => m.ComputeAmount(wbSession.Dynamic.Effects, wbSession.Dynamic.EquippedItems));
            int bitwDmgAfter = wbSession.Dynamic.Effects.GetDamageModifiers(wbSession.Dynamic.EquippedItems, dummyMelee).Sum(m => m.ComputeAmount(wbSession.Dynamic.Effects, wbSession.Dynamic.EquippedItems));
            Assert.AreEqual(2, bitwAtkAfter - bitwAtkBefore, "Blood in the Water should grant +2 attack at 2 crits.");
            Assert.AreEqual(2, bitwDmgAfter - bitwDmgBefore, "Blood in the Water should grant +2 damage at 2 crits.");

            // 2. Swordsage 1: Flame's Blessing Tumble ranks conditional resistance
            var ss = new Character { race = "Human" };
            ss.classLevels.Clear();
            ss.classLevels.Add("Swordsage");
            var ssSession = new CharacterSession(ss, catalog);
            ssSession.SetProgressionSlot("martial_maneuvers", "stances", ProgressionSlotKey.Class("Swordsage", 1), 0, "Flame's Blessing");
            ssSession.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 0, source: "Swordsage"));
            ssSession.SetSkillRanks("Tumble", 0, 4);
            var ssText = ssSession.GetTextEffects();
            Assert.IsTrue(ssText.ContainsKey("Resist") && ssText["Resist"].Any(t => t.Description.IndexOf("fire 5", StringComparison.OrdinalIgnoreCase) >= 0), "Flame's Blessing should grant Resist fire 5 at 4 Tumble ranks.");

            // 3. Crusader 5: Leading the Charge (+IL = +5 damage when charging)
            var cr = new Character { race = "Human" };
            cr.classLevels.Clear();
            for (int i = 0; i < 5; i++) cr.classLevels.Add("Crusader");
            var crSession = new CharacterSession(cr, catalog);
            crSession.SetProgressionSlot("martial_maneuvers", "stances", ProgressionSlotKey.Class("Crusader", 1), 0, "Leading the Charge");
            crSession.ExecuteSubsystemVerb("martial_maneuvers", "adopt_stance", new SubsystemTarget(slotGroup: "stances", slotIndex: 0, source: "Crusader"));
            crSession.SetFlag("charging", true);
            int crDmg = crSession.Dynamic.Effects.GetDamageModifiers(crSession.Dynamic.EquippedItems, dummyMelee).Sum(m => m.ComputeAmount(crSession.Dynamic.Effects, crSession.Dynamic.EquippedItems));
            Assert.AreEqual(5, crDmg, "Leading the Charge should grant +5 damage (IL 5) while charging.");
        }

        // Source: Tome of Battle, pp. 38, 64; Rules Compendium, p. 7
        [TestMethod]
        public void AvailableCounters_ProjectReactSummary_AndUnreadiedOrExpendedDoNot() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            for (int i = 0; i < 5; i++) character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);

            // Unreadied and expended counters must not project a "React" summary entry
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "unreadied"), new SubsystemTarget(slotIndex: 0, element: "Moment of Perfect Mind", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "expended"), new SubsystemTarget(slotIndex: 1, element: "Action Before Thought", source: "Warblade"));

            var initialReact = session.GetTextEffects()[REACT];
            Assert.IsFalse(initialReact.Any(t => t.Name.Contains("counters")), "Unreadied or expended counters must not project a React summary.");

            // Ready Moment of Perfect Mind -> available Counter projects React with ActionType = "immediate"
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Warblade"));
            var reactAfterOne = session.GetTextEffects()[REACT].Single(t => t.Name.Contains("counters"));
            Assert.AreEqual("1 available counters", reactAfterOne.Name);
            Assert.AreEqual("immediate", reactAfterOne.ActionType);
            Assert.AreEqual("Available: Moment of Perfect Mind", reactAfterOne.Description);
            Assert.IsNull(reactAfterOne.Resource);
            Assert.AreEqual(0, reactAfterOne.associatedAction.Count);

            // Recover Action Before Thought -> 2 available Counters in Description
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 1, element: "Action Before Thought", source: "Warblade"));
            var reactAfterTwo = session.GetTextEffects()[REACT].Single(t => t.Name.Contains("counters"));
            Assert.AreEqual("2 available counters", reactAfterTwo.Name);
            Assert.AreEqual("immediate", reactAfterTwo.ActionType);
            Assert.IsTrue(reactAfterTwo.Description.Contains("Moment of Perfect Mind"));
            Assert.IsTrue(reactAfterTwo.Description.Contains("Action Before Thought"));

            // Off-turn immediate affordability: flat-footed -> false; not flat-footed & SwiftActions >= 1 -> true; SwiftActions == 0 -> false
            session.StartCombat();
            Assert.IsFalse(session.CanPayActionCost(reactAfterTwo.ActionType), "Flat-footed character cannot pay immediate action cost off-turn.");

            session.BeginTurn();
            session.EndTurn();
            Assert.IsFalse(session.Timeline.IsInTurn);
            Assert.IsFalse(session.HasFlag(FLAT_FOOTED));
            Assert.IsTrue(session.Timeline.SwiftActions >= 1);
            Assert.IsTrue(session.CanPayActionCost(reactAfterTwo.ActionType), "Off-turn character with SwiftActions >= 1 and not flat-footed can pay immediate action cost.");

            session.Timeline.ConsumeAction("immediate", session);
            Assert.AreEqual(0, session.Timeline.SwiftActions);
            Assert.IsFalse(session.CanPayActionCost(reactAfterTwo.ActionType), "Off-turn character with SwiftActions == 0 cannot pay immediate action cost.");
        }

        // Source: Tome of Battle, pp. 38, 69, 89; Rules Compendium, p. 7
        [TestMethod]
        public void AvailableStrikesAndBoosts_ProjectAtkOptionsGroupedByActionType_AndResolveAffordability() {
            var character = new Character { race = "Human" };
            character.classLevels.Clear();
            for (int i = 0; i < 5; i++) character.classLevels.Add("Warblade");

            var session = new CharacterSession(character, catalog);

            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 0, element: "Steel Wind", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 1, element: "Steely Strike", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 2, element: "Sudden Leap", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "unreadied"), new SubsystemTarget(slotIndex: 3, element: "Wall of Blades", source: "Warblade"));

            var atkOptions = session.GetTextEffects()[ATK_OPTIONS].Where(t => t.Name.Contains("maneuvers")).ToList();
            Assert.AreEqual(2, atkOptions.Count, "Available Strike and Boost maneuvers should be grouped into separate standard and swift Atk Options entries.");

            var stdEntry = atkOptions.Single(t => t.ActionType == "standard");
            Assert.AreEqual("2 available standard maneuvers", stdEntry.Name);
            Assert.IsTrue(stdEntry.Description.Contains("Steel Wind"));
            Assert.IsTrue(stdEntry.Description.Contains("Steely Strike"));
            Assert.IsNull(stdEntry.Resource);
            Assert.AreEqual(0, stdEntry.associatedAction.Count);

            var swiftEntry = atkOptions.Single(t => t.ActionType == "swift");
            Assert.AreEqual("1 available swift maneuvers", swiftEntry.Name);
            Assert.AreEqual("Available: Sudden Leap", swiftEntry.Description);
            Assert.IsNull(swiftEntry.Resource);
            Assert.AreEqual(0, swiftEntry.associatedAction.Count);

            // Affordability resolves independently per actionType
            session.StartCombat();
            session.BeginTurn();
            Assert.IsTrue(session.CanPayActionCost(stdEntry.ActionType));
            Assert.IsTrue(session.CanPayActionCost(swiftEntry.ActionType));

            session.Timeline.ConsumeAction("standard", session);
            Assert.IsFalse(session.CanPayActionCost(stdEntry.ActionType), "Spending standard action makes standard maneuvers unaffordable.");
            Assert.IsTrue(session.CanPayActionCost(swiftEntry.ActionType), "Swift maneuvers remain affordable after spending standard action.");
        }

        // Source: Tome of Battle, pp. 58-60 (Doom Charge, Law Bearer, Radiant Charge, Tide of Chaos)
        [TestMethod]
        public void DevotedSpirit_AlignmentAndCountPrerequisites_EvaluatedViaUnifiedPrerequisiteSet() {
            // Level 9 Crusader can learn 5th-level maneuvers (Doom Charge is Devoted Spirit 5: 1 Devoted Spirit maneuver + evil alignment)
            var character = new Character { race = "Human", alignment = "Lawful Good" };
            character.classLevels.Clear();
            for (int i = 0; i < 9; i++) character.classLevels.Add("Crusader");

            var session = new CharacterSession(character, catalog);
            var desc = new ChoiceDescriptor("maneuvers", "Maneuvers", "martial_maneuvers", "maneuver", slotGroup: "maneuvers");
            var slot9 = ProgressionSlotKey.Class("Crusader", 9);

            // 1. Lawful Good with 0 Devoted Spirit maneuvers -> both count and alignment fail
            var bothUnmet = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Subsystem, "Doom Charge", 9, "Crusader", desc, slot: slot9));
            Assert.IsTrue(bothUnmet.Any(w => w.Category == ValidationCategory.Prerequisite && w.Message.Contains("1 Devoted Spirit maneuver")),
                $"Expected Devoted Spirit count warning, got: {string.Join("; ", bothUnmet.Select(w => w.Message))}");
            Assert.IsTrue(bothUnmet.Any(w => w.Category == ValidationCategory.Prerequisite && w.Message.Contains("Alignment: evil")),
                $"Expected evil alignment warning, got: {string.Join("; ", bothUnmet.Select(w => w.Message))}");

            // 2. Learn 1 Devoted Spirit maneuver at Crusader 1 -> Lawful Good still fails alignment only
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", ProgressionSlotKey.Class("Crusader", 1), 0, "Crusader's Strike");
            var alignOnly = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Subsystem, "Doom Charge", 9, "Crusader", desc, slot: slot9));
            Assert.IsFalse(alignOnly.Any(w => w.Message.Contains("Devoted Spirit maneuver")),
                $"Expected count prerequisite satisfied, got: {string.Join("; ", alignOnly.Select(w => w.Message))}");
            Assert.IsTrue(alignOnly.Any(w => w.Category == ValidationCategory.Prerequisite && w.Message.Contains("Alignment: evil")),
                $"Expected evil alignment warning, got: {string.Join("; ", alignOnly.Select(w => w.Message))}");

            // 3. Change alignment to Lawful Evil -> both prerequisites satisfied
            character.alignment = "Lawful Evil";
            var allMet = session.ValidateProgressionChoice(
                new ProgressionChoiceContext(ProgressionChoiceDomain.Subsystem, "Doom Charge", 9, "Crusader", desc, slot: slot9));
            Assert.AreEqual(0, allMet.Count,
                $"Expected zero warnings for Lawful Evil Crusader with 1 Devoted Spirit maneuver, got: {string.Join("; ", allMet.Select(w => w.Message))}");
        }
    }
}
