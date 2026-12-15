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
            var engine = session.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(engine);

            // Warblade 1 has 3 readied slots; assign 4 maneuvers in readied state and 1 unreadied
            engine!.AssignSlot("maneuvers", 0, "Steel Wind", "readied", "Warblade");
            engine.AssignSlot("maneuvers", 1, "Moment of Perfect Mind", "readied", "Warblade");
            engine.AssignSlot("maneuvers", 2, "Sapphire Nightmare Blade", "readied", "Warblade");
            engine.AssignSlot("maneuvers", 3, "Sudden Leap", "unreadied", "Warblade");
            engine.AssignSlot("maneuvers", 4, "Wolf Fang Strike", "readied", "Warblade");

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
            var engine = session.GetSubsystem("martial_maneuvers");
            Assert.IsNotNull(engine);

            engine!.AssignSlot("stances", 0, "Punishing Stance", "inactive", "Warblade");
            engine.AssignSlot("stances", 1, "Blood in the Water", "inactive", "Warblade");

            var model = new SublimeWayModel(session);
            Assert.AreEqual(2, model.Stances.Count);
            Assert.AreEqual(0, model.ActiveStanceCount);
            Assert.AreEqual(1, model.MaxActiveStances);
            Assert.IsFalse(model.IsStancesOverCapacity);

            model.ToggleStance(model.Stances[0]);
            Assert.AreEqual(1, model.ActiveStanceCount);
            Assert.IsFalse(model.IsStancesOverCapacity);

            // Force two active stances to verify over-capacity detection
            engine.SetSlotState("stances", 1, "active", "Warblade");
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
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var key = ProgressionSlotKey.Class("Warblade", 1);
            engine.SetProgressionSlot("maneuvers", "Warblade", key, 0, "Steel Wind");
            engine.SetProgressionSlot("maneuvers", "Warblade", key, 1, "Moment of Perfect Mind");
            session.Recalculate();
            engine.ExecuteVerb("ready", "maneuvers", 0, source: "Warblade");
            engine.ExecuteVerb("ready", "maneuvers", 1, source: "Warblade");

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
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var key = ProgressionSlotKey.Class("Crusader", 1);
            engine.SetProgressionSlot("maneuvers", "Crusader", key, 0, "Crusader's Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", key, 1, "Vanguard Strike");
            engine.SetProgressionSlot("maneuvers", "Crusader", key, 2, "Douse the Flames");
            engine.SetProgressionSlot("maneuvers", "Crusader", key, 3, "Leading the Attack");
            session.Recalculate();
            for (int i = 0; i < 4; i++) {
                engine.ExecuteVerb("ready", "maneuvers", i, source: "Crusader");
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
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var key = ProgressionSlotKey.Class("Swordsage", 1);
            engine.SetProgressionSlot("maneuvers", "Swordsage", key, 0, "Shadow Blade Technique");
            session.Recalculate();
            engine.ExecuteVerb("ready", "maneuvers", 0, source: "Swordsage");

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
            var engine = session.GetSubsystem("martial_maneuvers")!;
            var crusaderKey = ProgressionSlotKey.Class("Crusader", 1);
            engine.SetProgressionSlot("maneuvers", "Crusader", crusaderKey, 0, "Crusader's Strike");
            var warbladeKey = ProgressionSlotKey.Class("Warblade", 1);
            engine.SetProgressionSlot("maneuvers", "Warblade", warbladeKey, 0, "Steel Wind");
            session.Recalculate();
            engine.ExecuteVerb("ready", "maneuvers", 0, source: "Crusader");
            engine.ExecuteVerb("ready", "maneuvers", 0, source: "Warblade");
            engine.ExecuteVerb("ready", "maneuvers", 0, source: "Feats");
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
    }
}
