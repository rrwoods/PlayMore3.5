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

        [TestMethod]
        public void OutOfCombat_PartitionsReadiedAndKnown_AndFlagsOverCapacity() {
            var session = CreateSession("Warblade");

            // Warblade 1 has 3 readied slots; assign 4 maneuvers in readied state and 1 unreadied
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "readied"), new SubsystemTarget(slotIndex: 0, element: "Steel Wind", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "readied"), new SubsystemTarget(slotIndex: 1, element: "Moment of Perfect Mind", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "readied"), new SubsystemTarget(slotIndex: 2, element: "Sapphire Nightmare Blade", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "unreadied"), new SubsystemTarget(slotIndex: 3, element: "Sudden Leap", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("maneuvers", "readied"), new SubsystemTarget(slotIndex: 4, element: "Wolf Fang Strike", source: "Warblade"));

            var model = new SublimeWayModel(session);

            Assert.IsFalse(model.IsInCombat);
            Assert.AreEqual("Warblade", model.SelectedSource);
            Assert.AreEqual(3, model.ReadiedCapacity);
            Assert.AreEqual(4, model.ReadiedManeuvers.Count);
            Assert.AreEqual(1, model.KnownManeuvers.Count);
            Assert.AreEqual("Sudden Leap", model.KnownManeuvers[0].Element.Name);
            Assert.IsTrue(model.IsReadiedOverCapacity);
        }

        [TestMethod]
        public void Stances_TracksActiveCountCapacityOverCapacity_AndToggles() {
            var session = CreateSession("Warblade");

            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances", "inactive"), new SubsystemTarget(slotIndex: 0, element: "Punishing Stance", source: "Warblade"));
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances", "inactive"), new SubsystemTarget(slotIndex: 1, element: "Blood in the Water", source: "Warblade"));

            var model = new SublimeWayModel(session);
            Assert.AreEqual(2, model.Stances.Count);
            Assert.AreEqual(0, model.ActiveStanceCount);
            Assert.AreEqual(1, model.MaxActiveStances);
            Assert.IsFalse(model.IsStancesOverCapacity);

            model.ToggleStance(model.Stances[0]);
            Assert.AreEqual(1, model.ActiveStanceCount);
            Assert.IsFalse(model.IsStancesOverCapacity);

            // Force two active stances to verify over-capacity detection
            session.ExecuteSubsystemStep("martial_maneuvers", SubsystemStep.Assign("stances", "active"), new SubsystemTarget(slotIndex: 1, element: "Blood in the Water", source: "Warblade"));
            model.Refresh();
            Assert.AreEqual(2, model.ActiveStanceCount);
            Assert.IsTrue(model.IsStancesOverCapacity);

            model.ToggleStance(model.Stances[0]);
            Assert.AreEqual(1, model.ActiveStanceCount);
            Assert.IsFalse(model.IsStancesOverCapacity);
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
            Assert.IsNull(model.ActiveRoundGrantVerb);
            Assert.IsFalse(model.CanGrantNext);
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

        [TestMethod]
        public void InCombat_Crusader_PartitionsWithheld_AndResolvesOnCombatRoundGrantVerb() {
            var session = CreateSession("Crusader");
            var key = ProgressionSlotKey.Class("Crusader", 1);
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 0, "Crusader's Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 1, "Vanguard Strike");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 2, "Douse the Flames");
            session.SetProgressionSlot("martial_maneuvers", "maneuvers", key, 3, "Leading the Attack");
            for (int i = 0; i < 4; i++) {
                session.ExecuteSubsystemVerb("martial_maneuvers", "ready", new SubsystemTarget(slotGroup: "maneuvers", slotIndex: i, source: "Crusader"));
            }

            session.StartCombat();

            var model = new SublimeWayModel(session);
            Assert.IsTrue(model.IsInCombat);
            Assert.IsTrue(model.HasWithheldLane);
            Assert.AreEqual("advance_turn", model.ActiveRoundGrantVerb);
            Assert.IsTrue(model.CanGrantNext);
            Assert.AreEqual(SublimeWayRecoverMode.None, model.RecoverMode);
            Assert.IsFalse(model.CanRecoverAll);
            Assert.IsTrue(model.AvailableManeuvers.Count > 0);
            Assert.IsTrue(model.WithheldManeuvers.Count > 0);

            int beforeWithheld = model.WithheldManeuvers.Count;
            int beforeAvailable = model.AvailableManeuvers.Count;
            model.GrantNext();
            Assert.AreEqual(beforeWithheld - 1, model.WithheldManeuvers.Count);
            Assert.AreEqual(beforeAvailable + 1, model.AvailableManeuvers.Count);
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
            Assert.AreEqual("advance_turn", model.ActiveRoundGrantVerb);
            Assert.AreEqual(SublimeWayRecoverMode.None, model.RecoverMode);

            model.SelectSource("Warblade");
            Assert.IsFalse(model.HasWithheldLane);
            Assert.IsNull(model.ActiveRoundGrantVerb);
            Assert.AreEqual(SublimeWayRecoverMode.BulkAll, model.RecoverMode);

            model.SelectSource("Feats");
            Assert.IsFalse(model.HasWithheldLane);
            Assert.IsNull(model.ActiveRoundGrantVerb);
            Assert.AreEqual(SublimeWayRecoverMode.None, model.RecoverMode);
            Assert.AreEqual(1, model.AvailableManeuvers.Count);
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
    }
}
