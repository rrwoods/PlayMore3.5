using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Rules;
using PlayMore35.Subsystems;
using PlayMore35.UI.Subsystems.SublimeWay;

namespace PlayMore35.Tests {
    [TestClass]
    public class SublimeWayModelTests {
        private static CharacterSession CreateSession(params string[] classLevels) {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            foreach (var cls in classLevels) {
                character.classLevels.Add(cls);
            }
            var session = new CharacterSession(character, catalog);
            session.Recalculate();
            return session;
        }

        // Source: Tome of Battle, pp. 22, 38
        [TestMethod]
        public void OutOfCombat_PartitionsReadiedAndKnown_AndFlagsOverCapacity() {
            var session = CreateSession("Warblade");
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 1, "Wolf Fang Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 2, "Moment of Perfect Mind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key1, 3, "Sudden Leap");

            var model = new SublimeWayModel(session);

            Assert.IsFalse(model.IsInCombat);
            Assert.AreEqual("Warblade", model.SelectedSource);
            Assert.AreEqual(3, model.ReadiedCapacity);
            Assert.AreEqual(0, model.ReadiedManeuvers.Count);
            Assert.AreEqual(4, model.KnownManeuvers.Count);
            Assert.IsFalse(model.IsReadiedOverCapacity);

            // Ready 3 maneuvers -> at capacity (3/3)
            model.ExecuteManeuverVerb(model.KnownManeuvers.First(m => m.Element.Name == "Steel Wind"), "ready");
            model.ExecuteManeuverVerb(model.KnownManeuvers.First(m => m.Element.Name == "Wolf Fang Strike"), "ready");
            model.ExecuteManeuverVerb(model.KnownManeuvers.First(m => m.Element.Name == "Moment of Perfect Mind"), "ready");

            Assert.AreEqual(3, model.ReadiedManeuvers.Count);
            Assert.AreEqual(1, model.KnownManeuvers.Count);
            Assert.IsFalse(model.IsReadiedOverCapacity);
            Assert.AreEqual(3, model.Sources[0].ReadiedCount);
            Assert.AreEqual(3, model.Sources[0].ReadiedCapacity);

            // Ready 4th maneuver -> engine swaps out oldest readied (Steel Wind), keeping 3/3
            model.ExecuteManeuverVerb(model.KnownManeuvers.First(m => m.Element.Name == "Sudden Leap"), "ready");
            Assert.AreEqual(3, model.ReadiedManeuvers.Count);
            Assert.AreEqual(1, model.KnownManeuvers.Count);
            Assert.AreEqual("Steel Wind", model.KnownManeuvers[0].Element.Name);
            Assert.IsFalse(model.IsReadiedOverCapacity);

            // Simulate over-capacity state (e.g., capacity reduced after readying) -> over-capacity flagged
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "available"), new SubsystemTarget(slotIndex: 0, element: "Steel Wind", source: "Warblade"));
            model.Refresh();
            Assert.AreEqual(4, model.ReadiedManeuvers.Count);
            Assert.AreEqual(0, model.KnownManeuvers.Count);
            Assert.IsTrue(model.IsReadiedOverCapacity);

            // Unready Sudden Leap -> back to 3/3, warning cleared
            model.ExecuteManeuverVerb(model.ReadiedManeuvers.First(m => m.Element.Name == "Sudden Leap"), "unready");
            Assert.AreEqual(3, model.ReadiedManeuvers.Count);
            Assert.AreEqual(1, model.KnownManeuvers.Count);
            Assert.IsFalse(model.IsReadiedOverCapacity);
        }

        // Source: Tome of Battle, pp. 23, 38, 43
        [TestMethod]
        public void Stances_TracksActiveCountCapacityOverCapacity_AndToggles() {
            // Single-stance Warblade 1 with 2 stances
            var session = CreateSession("Warblade");
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "stances", key1, 0, "Punishing Stance");
            session.SetProgressionSlot("martial_maneuvers", "stances", key1, 1, "Blood in the Water");

            var model = new SublimeWayModel(session);
            Assert.AreEqual(2, model.Stances.Count);
            Assert.AreEqual(0, model.ActiveStanceCount);
            Assert.AreEqual(1, model.MaxActiveStances);
            Assert.IsFalse(model.IsStancesOverCapacity);

            model.ToggleStance(model.Stances.Single(s => s.Element.Name == "Punishing Stance"));
            Assert.AreEqual(1, model.ActiveStanceCount);
            CollectionAssert.AreEqual(new[] { "Punishing Stance" }, model.Stances.Where(s => s.IsActive).Select(s => s.Element.Name).ToArray());

            // Switching stance deactivates previous stance
            model.ToggleStance(model.Stances.Single(s => s.Element.Name == "Blood in the Water"));
            Assert.AreEqual(1, model.ActiveStanceCount);
            CollectionAssert.AreEqual(new[] { "Blood in the Water" }, model.Stances.Where(s => s.IsActive).Select(s => s.Element.Name).ToArray());

            // Toggling active stance exits it
            model.ToggleStance(model.Stances.Single(s => s.Element.Name == "Blood in the Water"));
            Assert.AreEqual(0, model.ActiveStanceCount);
            Assert.IsFalse(model.Stances.Any(s => s.IsActive));

            // Warblade 20 (Stance Mastery: 2 active stances)
            var session20 = CreateSession(Enumerable.Repeat("Warblade", 20).ToArray());
            session20.SetProgressionSlot("martial_maneuvers", "stances", ProgressionSlotKey.Class("Warblade", 1), 0, "Punishing Stance");
            session20.SetProgressionSlot("martial_maneuvers", "stances", ProgressionSlotKey.Class("Warblade", 4), 0, "Blood in the Water");
            session20.SetProgressionSlot("martial_maneuvers", "stances", ProgressionSlotKey.Class("Warblade", 10), 0, "Hearing the Air");

            var model20 = new SublimeWayModel(session20);
            Assert.AreEqual(2, model20.MaxActiveStances);
            Assert.AreEqual(0, model20.ActiveStanceCount);

            model20.ToggleStance(model20.Stances.Single(s => s.Element.Name == "Punishing Stance"));
            model20.ToggleStance(model20.Stances.Single(s => s.Element.Name == "Blood in the Water"));
            Assert.AreEqual(2, model20.ActiveStanceCount);
            CollectionAssert.AreEquivalent(
                new[] { "Punishing Stance", "Blood in the Water" },
                model20.Stances.Where(s => s.IsActive).Select(s => s.Element.Name).ToArray());
            Assert.IsFalse(model20.IsStancesOverCapacity);

            // Force 3rd active stance when max is 2 to verify over-capacity detection
            session20.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances", "active"), new SubsystemTarget(slotIndex: 2, element: "Hearing the Air", source: "Warblade"));
            model20.Refresh();
            Assert.AreEqual(3, model20.ActiveStanceCount);
            Assert.IsTrue(model20.IsStancesOverCapacity);
        }

        [TestMethod]
        public void InCombat_Warblade_PartitionsAvailableAndExpended_AndResolvesBulkRecover() {
            var session = CreateSession("Warblade");
            var key = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 1, "Moment of Perfect Mind");
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Warblade"));
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 1, source: "Warblade"));

            session.StartCombat();

            var model = new SublimeWayModel(session);
            Assert.IsTrue(model.IsInCombat);
            Assert.IsFalse(model.HasWithheldLane);
            Assert.AreEqual(SublimeWayRecoverMode.BulkAll, model.RecoverMode);
            Assert.IsFalse(model.CanRecoverAll);
            Assert.AreEqual(2, model.AvailableManeuvers.Count);
            Assert.AreEqual(0, model.WithheldManeuvers.Count);
            Assert.AreEqual(0, model.ExpendedManeuvers.Count);

            model.ExecuteManeuverVerb(model.AvailableManeuvers[0], "expend");
            Assert.AreEqual(1, model.AvailableManeuvers.Count);
            Assert.AreEqual(1, model.ExpendedManeuvers.Count);
            Assert.IsTrue(model.CanRecoverAll);

            model.RecoverAll();
            Assert.AreEqual(2, model.AvailableManeuvers.Count);
            Assert.AreEqual(0, model.ExpendedManeuvers.Count);
            Assert.IsFalse(model.CanRecoverAll);
        }

        // Source: Tome of Battle, pp. 9, 10
        [TestMethod]
        public void InCombat_Crusader_PartitionsWithheld_DealsOnFirstBeginTurn_AndGrantsOnEndTurn() {
            var session = CreateSession("Crusader");
            var key = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 1, "Vanguard Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 2, "Charging Minotaur");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 3, "Douse the Flames");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 4, "Leading the Attack");
            for (int i = 0; i < 5; i++) {
                session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Crusader"));
            }

            session.StartCombat();

            var model = new SublimeWayModel(session);
            Assert.IsTrue(model.IsInCombat);
            Assert.IsTrue(model.HasWithheldLane);
            Assert.AreEqual(SublimeWayRecoverMode.None, model.RecoverMode);
            Assert.IsFalse(model.CanRecoverAll);
            Assert.AreEqual(0, model.AvailableManeuvers.Count);
            Assert.AreEqual(5, model.WithheldManeuvers.Count);
            Assert.AreEqual(0, model.ExpendedManeuvers.Count);

            // First BeginTurn deals 2 granted, 3 withheld
            session.BeginTurn();
            model.Refresh();
            Assert.AreEqual(2, model.AvailableManeuvers.Count);
            Assert.AreEqual(3, model.WithheldManeuvers.Count);
            Assert.AreEqual(0, model.ExpendedManeuvers.Count);

            // Initiate 1 maneuver -> moves to Expended
            model.ExecuteManeuverVerb(model.AvailableManeuvers[0], "expend");
            Assert.AreEqual(1, model.AvailableManeuvers.Count);
            Assert.AreEqual(1, model.ExpendedManeuvers.Count);

            // EndTurn draws from Withheld -> Available
            session.EndTurn();
            model.Refresh();
            Assert.AreEqual(2, model.AvailableManeuvers.Count);
            Assert.AreEqual(2, model.WithheldManeuvers.Count);

            // Exhaust remaining Withheld, then EndTurn triggers Reshuffle (deal 2 granted, 3 withheld, 0 expended)
            session.BeginTurn();
            session.EndTurn();
            session.BeginTurn();
            session.EndTurn();
            model.Refresh();
            Assert.AreEqual(4, model.AvailableManeuvers.Count);
            Assert.AreEqual(0, model.WithheldManeuvers.Count);
            Assert.AreEqual(1, model.ExpendedManeuvers.Count);

            session.BeginTurn();
            session.EndTurn();
            model.Refresh();
            Assert.AreEqual(2, model.AvailableManeuvers.Count);
            Assert.AreEqual(3, model.WithheldManeuvers.Count);
            Assert.AreEqual(0, model.ExpendedManeuvers.Count);
        }

        [TestMethod]
        public void InCombat_Swordsage_ResolvesSelectRecoverMode() {
            var session = CreateSession("Swordsage");
            var key = ProgressionSlotKey.Class("Swordsage", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 0, "Shadow Blade Technique");
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Swordsage"));

            session.StartCombat();

            var model = new SublimeWayModel(session);
            Assert.IsFalse(model.HasWithheldLane);
            Assert.AreEqual(SublimeWayRecoverMode.Select, model.RecoverMode);
            Assert.IsFalse(model.CanRecoverAll);

            model.ExecuteManeuverVerb(model.AvailableManeuvers[0], "expend");
            Assert.AreEqual(0, model.AvailableManeuvers.Count);
            Assert.AreEqual(1, model.ExpendedManeuvers.Count);

            model.ExecuteManeuverVerb(model.ExpendedManeuvers[0], "recover");
            Assert.AreEqual(1, model.AvailableManeuvers.Count);
            Assert.AreEqual(0, model.ExpendedManeuvers.Count);
        }

        [TestMethod]
        public void SelectSource_SwitchesSummariesLanesAndVerbsAcrossSources() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Crusader");
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    ["class"] = "Feats",
                    ["maneuver"] = "Shadow Blade Technique"
                }));

            var session = new CharacterSession(character, catalog);
            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 0, "Crusader's Strike");
            var warbladeKey = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", warbladeKey, 0, "Steel Wind");
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Crusader"));
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Warblade"));
            session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: 0, source: "Feats"));
            session.StartCombat();

            var model = new SublimeWayModel(session);
            Assert.AreEqual(3, model.Sources.Count);
            Assert.IsTrue(model.Sources.Any(s => s.Name == "Feats" && s.IsFeatSource));

            model.SelectSource("Crusader");
            Assert.IsTrue(model.HasWithheldLane);
            Assert.AreEqual(SublimeWayRecoverMode.None, model.RecoverMode);

            model.SelectSource("Warblade");
            Assert.IsFalse(model.HasWithheldLane);
            Assert.AreEqual(SublimeWayRecoverMode.BulkAll, model.RecoverMode);

            model.SelectSource("Feats");
            Assert.IsFalse(model.HasWithheldLane);
            Assert.AreEqual(SublimeWayRecoverMode.None, model.RecoverMode);
            Assert.AreEqual(1, model.AvailableManeuvers.Count);

            // Feats (Martial Study): Initiate moves to Expended with no recovery
            model.ExecuteManeuverVerb(model.AvailableManeuvers[0], "expend");
            Assert.AreEqual(0, model.AvailableManeuvers.Count);
            Assert.AreEqual(1, model.ExpendedManeuvers.Count);
        }

        // Source: Tome of Battle, pp. 10, 22, 31, 39
        [TestMethod]
        public void Sources_PartitionsMulticlassAndFeatSources_WithInitiatorLevelAndCapacity() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            for (int i = 0; i < 5; i++) character.classLevels.Add("Crusader");
            for (int i = 0; i < 3; i++) character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    ["class"] = "Feats",
                    ["maneuver"] = "Shadow Blade Technique"
                }));

            var session = new CharacterSession(character, catalog);
            session.Recalculate();

            var model = new SublimeWayModel(session);
            Assert.AreEqual(3, model.Sources.Count);

            var crusader = model.Sources.Single(s => s.Name == "Crusader");
            Assert.AreEqual("Crusader", crusader.DisplayName);
            Assert.AreEqual(6, crusader.InitiatorLevel);
            Assert.AreEqual(0, crusader.ReadiedCount);
            Assert.AreEqual(5, crusader.ReadiedCapacity);

            var warblade = model.Sources.Single(s => s.Name == "Warblade");
            Assert.AreEqual("Warblade", warblade.DisplayName);
            Assert.AreEqual(5, warblade.InitiatorLevel);
            Assert.AreEqual(0, warblade.ReadiedCount);
            Assert.AreEqual(3, warblade.ReadiedCapacity);

            var feats = model.Sources.Single(s => s.Name == "Feats");
            Assert.IsTrue(feats.IsFeatSource);
            Assert.AreEqual("Martial Study (Feat)", feats.DisplayName);

            model.SelectSource("Warblade");
            Assert.AreEqual("Warblade", model.SelectedSource);

            model.SelectSource("Feats");
            Assert.AreEqual("Feats", model.SelectedSource);
        }

        // Source: Tome of Battle, pp. 9, 10, 21, 22
        [TestMethod]
        public void CombatTransition_SwitchesLanesForCrusaderAndNonCrusader() {
            var session = CreateSession("Crusader", "Warblade");

            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 1, "Vanguard Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 2, "Charging Minotaur");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 3, "Douse the Flames");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", crusaderKey, 4, "Leading the Attack");

            var warbladeKey = ProgressionSlotKey.Class("Warblade", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", warbladeKey, 0, "Steel Wind");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", warbladeKey, 1, "Wolf Fang Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", warbladeKey, 2, "Moment of Perfect Mind");

            for (int i = 0; i < 5; i++) session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Crusader"));
            for (int i = 0; i < 3; i++) session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Warblade"));

            var model = new SublimeWayModel(session);

            // Out of combat -> Readied / Known
            Assert.IsFalse(model.IsInCombat);
            Assert.AreEqual(5, model.ReadiedManeuvers.Count);
            Assert.AreEqual(0, model.AvailableManeuvers.Count);
            Assert.IsFalse(model.HasWithheldLane);

            // Enter combat -> Crusader withholds all 5 before first turn, then deals 2 granted, 3 withheld on first BeginTurn
            session.StartCombat();
            model.Refresh();

            Assert.IsTrue(model.IsInCombat);
            Assert.AreEqual("Crusader", model.SelectedSource);
            Assert.IsTrue(model.HasWithheldLane);
            Assert.AreEqual(SublimeWayRecoverMode.None, model.RecoverMode);
            Assert.IsFalse(model.CanRecoverAll);
            Assert.AreEqual(0, model.AvailableManeuvers.Count);
            Assert.AreEqual(5, model.WithheldManeuvers.Count);
            Assert.AreEqual(0, model.ExpendedManeuvers.Count);

            session.BeginTurn();
            model.Refresh();
            Assert.AreEqual(2, model.AvailableManeuvers.Count);
            Assert.AreEqual(3, model.WithheldManeuvers.Count);
            Assert.AreEqual(0, model.ExpendedManeuvers.Count);

            // Switch to Warblade -> Available / Expended only, Recover All (BulkAll)
            model.SelectSource("Warblade");
            Assert.IsFalse(model.HasWithheldLane);
            Assert.AreEqual(SublimeWayRecoverMode.BulkAll, model.RecoverMode);
            Assert.IsFalse(model.CanRecoverAll);
            Assert.AreEqual(3, model.AvailableManeuvers.Count);
            Assert.AreEqual(0, model.ExpendedManeuvers.Count);

            // End combat -> returns to Readied / Known
            session.EndCombat();
            model.Refresh();
            Assert.IsFalse(model.IsInCombat);
            Assert.AreEqual(3, model.ReadiedManeuvers.Count);
            Assert.AreEqual(0, model.AvailableManeuvers.Count);
            Assert.IsFalse(model.HasWithheldLane);
        }

        [TestMethod]
        public void Sources_ResolvesDisplayNameFromSubsystemDefinition_AndFallsBackToName() {
            var catalog = new GameRulesCatalog();
            var character = new Character { race = "human" };
            character.classLevels.Clear();
            character.classLevels.Add("Warblade");
            character.feats.Add(new FeatAssignment(
                ProgressionSlotKey.Advancement(1),
                "Martial Study",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    ["class"] = "Feats",
                    ["maneuver"] = "Shadow Blade Technique"
                }));

            var session = new CharacterSession(character, catalog);
            session.Recalculate();

            var model = new SublimeWayModel(session);
            var warblade = model.Sources.Single(s => s.Name == "Warblade");
            var feats = model.Sources.Single(s => s.Name == "Feats");

            Assert.AreEqual("Warblade", warblade.DisplayName);
            Assert.AreEqual("Martial Study (Feat)", feats.DisplayName);
        }

        [TestMethod]
        public void DetailsDisplay_ExposedFromSessionSubsystemDefinition() {
            var activeSession = CreateSession("Warblade");
            var activeModel = new SublimeWayModel(activeSession);

            Assert.IsNotNull(activeModel.DetailsDisplay);
            Assert.AreSame(activeSession.GetSubsystem("martial_maneuvers")!.Definition.DetailsDisplay, activeModel.DetailsDisplay);

            var fighterSession = CreateSession("Fighter");
            var fighterModel = new SublimeWayModel(fighterSession);

            Assert.AreSame(fighterSession.GetSubsystem("martial_maneuvers")?.Definition?.DetailsDisplay, fighterModel.DetailsDisplay);
        }

        // Source: Tome of Battle, pp. 38-39; Rules Compendium, p. 7
        [TestMethod]
        public void ExecuteManeuverVerb_Expend_ConsumesDeclaredActionType_AndRemainsNonLocking() {
            var session = CreateSession(Enumerable.Repeat("Swordsage", 17).ToArray());
            var key = ProgressionSlotKey.Class("Swordsage", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 0, "Steel Wind"); // standard
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 1, "Shadow Stride"); // move
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 2, "Time Stands Still"); // full-round
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 3, "Sudden Leap"); // swift
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 4, "Moment of Perfect Mind"); // immediate
            for (int i = 0; i < 5; i++) {
                session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Swordsage"));
            }

            session.StartCombat();
            session.BeginTurn();

            var model = new SublimeWayModel(session);
            Assert.AreEqual(1, session.Timeline.StandardActions);
            Assert.AreEqual(1, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.SwiftActions);

            // Standard maneuver consumes 1 standard action
            model.ExecuteManeuverVerb(model.AvailableManeuvers.Single(m => m.Element.Name == "Steel Wind"), "expend");
            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.AreEqual(1, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.SwiftActions);

            // Move maneuver consumes 1 move action
            model.ExecuteManeuverVerb(model.AvailableManeuvers.Single(m => m.Element.Name == "Shadow Stride"), "expend");
            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.SwiftActions);

            // Swift maneuver consumes 1 swift action
            model.ExecuteManeuverVerb(model.AvailableManeuvers.Single(m => m.Element.Name == "Sudden Leap"), "expend");
            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(0, session.Timeline.SwiftActions);

            // Full-round maneuver when actions are 0 is still non-locking (expends the slot)
            model.ExecuteManeuverVerb(model.AvailableManeuvers.Single(m => m.Element.Name == "Time Stands Still"), "expend");
            Assert.IsTrue(model.ExpendedManeuvers.Any(m => m.Element.Name == "Time Stands Still"));

            // Recover verb does NOT consume action allowances
            session.EndTurn();
            session.BeginTurn();
            Assert.AreEqual(1, session.Timeline.StandardActions);
            Assert.AreEqual(1, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.SwiftActions);

            model.ExecuteManeuverVerb(model.ExpendedManeuvers.Single(m => m.Element.Name == "Time Stands Still"), "recover");
            Assert.AreEqual(1, session.Timeline.StandardActions);
            Assert.AreEqual(1, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.SwiftActions);

            // Full-round maneuver consumes both standard and move
            model.ExecuteManeuverVerb(model.AvailableManeuvers.Single(m => m.Element.Name == "Time Stands Still"), "expend");
            Assert.AreEqual(0, session.Timeline.StandardActions);
            Assert.AreEqual(0, session.Timeline.MoveActions);
            Assert.AreEqual(1, session.Timeline.SwiftActions);

            // Off-turn immediate maneuver consumes upcoming turn's swift action
            session.EndTurn();
            Assert.AreEqual(1, session.Timeline.SwiftActions);
            model.ExecuteManeuverVerb(model.AvailableManeuvers.Single(m => m.Element.Name == "Moment of Perfect Mind"), "expend");
            Assert.AreEqual(0, session.Timeline.SwiftActions);
        }

        // Source: Tome of Battle, pp. 38-39; Rules Compendium, pp. 7, 70
        [TestMethod]
        public void CanPayActionCost_ReflectsTurnStateActionBudgetAndFlatFooted() {
            var session = CreateSession(Enumerable.Repeat("Swordsage", 17).ToArray());
            Assert.IsTrue(session.Catalog.TryGetSubsystem("martial_maneuvers", out var def));
            var stdElem = def.Elements["Steel Wind"];
            var moveElem = def.Elements["Shadow Stride"];
            var fullElem = def.Elements["Time Stands Still"];
            var swiftElem = def.Elements["Sudden Leap"];
            var immElem = def.Elements["Moment of Perfect Mind"];

            var model = new SublimeWayModel(session);

            // Out of combat -> all payable
            Assert.IsTrue(model.CanPayActionCost(stdElem));
            Assert.IsTrue(model.CanPayActionCost(moveElem));
            Assert.IsTrue(model.CanPayActionCost(fullElem));
            Assert.IsTrue(model.CanPayActionCost(swiftElem));
            Assert.IsTrue(model.CanPayActionCost(immElem));

            // Combat start (off-turn, flat-footed) -> none payable
            session.StartCombat();
            Assert.IsFalse(model.CanPayActionCost(stdElem));
            Assert.IsFalse(model.CanPayActionCost(moveElem));
            Assert.IsFalse(model.CanPayActionCost(fullElem));
            Assert.IsFalse(model.CanPayActionCost(swiftElem));
            Assert.IsFalse(model.CanPayActionCost(immElem));

            // Begin turn (clears flat-footed) -> all payable
            session.BeginTurn();
            Assert.IsTrue(model.CanPayActionCost(stdElem));
            Assert.IsTrue(model.CanPayActionCost(moveElem));
            Assert.IsTrue(model.CanPayActionCost(fullElem));
            Assert.IsTrue(model.CanPayActionCost(swiftElem));
            Assert.IsTrue(model.CanPayActionCost(immElem));

            // Consume standard -> standard & full-round unpayable; move, swift, immediate still payable
            session.ConsumeAction("standard");
            Assert.IsFalse(model.CanPayActionCost(stdElem));
            Assert.IsFalse(model.CanPayActionCost(fullElem));
            Assert.IsTrue(model.CanPayActionCost(moveElem));
            Assert.IsTrue(model.CanPayActionCost(swiftElem));
            Assert.IsTrue(model.CanPayActionCost(immElem));

            // End turn (off-turn, not flat-footed) -> immediate payable, others unpayable
            session.EndTurn();
            Assert.IsFalse(model.CanPayActionCost(stdElem));
            Assert.IsFalse(model.CanPayActionCost(moveElem));
            Assert.IsFalse(model.CanPayActionCost(fullElem));
            Assert.IsFalse(model.CanPayActionCost(swiftElem));
            Assert.IsTrue(model.CanPayActionCost(immElem));
        }
    }
}
