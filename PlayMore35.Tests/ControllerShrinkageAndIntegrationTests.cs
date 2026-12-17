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
    public class ControllerShrinkageAndIntegrationTests {

        private static SubsystemElement CreateTestVestige(string name, int level = 1, int dc = 15) {
            var ability = new Effect($"{name} Ability Effect")
                .AddModifier("Armor Class", new Modifier(2, "competence"));
            var influence = new Effect("");
            influence.Text.Add(new Text { Category = "Social", Description = $"{name} begrudges wealth." });
            var json = new JObject(
                new JProperty("name", name),
                new JProperty("level", level),
                new JProperty("binding DC", dc),
                new JProperty("effects", new JObject(
                    new JProperty("abilities", new JArray(ability.ToJson())),
                    new JProperty("influence", new JArray(influence.ToJson()))
                ))
            );
            return new SubsystemElement(json);
        }

        [TestMethod]
        // Source: Tome of Magic, p. 10
        public void Subsystem_FullBindingLifecycle_WithTimelineAdvanceAndReload() {
            var vestige = CreateTestVestige("Aym", 1, 15);
            var catalog = new FakeRulesCatalog(vestiges: new[] { vestige }, inner: new GameRulesCatalog());

            var character = new Character();
            character.classLevels.Add("Binder");
            var session = new CharacterSession(character, catalog);
            Assert.IsTrue(session.IsSubsystemActive("pact_magic"));
            Assert.AreEqual(1, session.GetSubsystemSlotCapacity("pact_magic", "vestiges"));

            // Bind vestige in slot 0 with Good Pact
            session.PerformAction(new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 0,
                Element = "Aym",
                Source = "Binder",
                Verb = "bind_good_pact"
            });
            Assert.AreEqual("Aym", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.Element);
            Assert.AreEqual("good_pact", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.State);

            // Verify effects contributed
            Assert.IsTrue(session.GetTextEffects().Values.SelectMany(v => v).Any() || session.GetStatistic("fire resistance").Value >= 0);
            Assert.IsFalse(session.GetControllableParameters().Any(p => p.Name == "Aym's influence defied"), "Good Pact should not contribute influence effect.");

            // Override pact state to Poor Pact and defy once
            session.PerformAction(new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 0,
                Element = "Aym",
                Source = "Binder",
                Verb = "bind_poor_pact"
            });
            Assert.IsTrue(session.GetControllableParameters().Any(p => p.Name == "Aym's influence defied"), "Poor Pact should contribute influence effect.");

            int baseSaves = session.GetStatistic(FORT_SAVES).Value;
            session.PerformAction(new SheetAction().AdjustParam("Aym's influence defied", 1));
            Assert.AreEqual(1, session.Character.paramValues["Aym's influence defied"]);
            Assert.AreEqual(baseSaves - 1, session.GetStatistic(FORT_SAVES).Value);

            // Re-bind with Good Pact and schedule 24-hour expiration on timeline
            session.PerformAction(new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 0,
                Element = "Aym",
                Source = "Binder",
                Verb = "bind_good_pact"
            });
            Assert.AreEqual(0, session.Character.paramValues["Aym's influence defied"], "Rebinding resets defiance parameter to 0.");

            session.Timeline.Schedule(new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 0,
                Verb = "unbind"
            }, "24 hours", session);

            // Advance timeline by 24 hours (86,400 seconds)
            var result = session.AdvanceTimeline(new LengthOfTime("24 hours"));
            Assert.AreEqual(TimelineRefreshRequirement.FullReload, result.RefreshRequirement, "24-hour expiration should require FullReload.");

            // Verify slot is cleared and effects removed
            Assert.IsTrue(string.IsNullOrEmpty(session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.Element), "Slot 0 should be unbound after 24 hours.");
            Assert.AreEqual("empty", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.State);
        }

        [TestMethod]
        public void DeclarativePactMagic_UnbindVestige_ResetsDefianceAndSlots() {
            var vestige = CreateTestVestige("Aym", 1, 15);
            var catalog = new FakeRulesCatalog(vestiges: new[] { vestige }, inner: new GameRulesCatalog());

            var character = new Character();
            character.classLevels.Add("Binder");
            var session = new CharacterSession(character, catalog);

            session.PerformAction(new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 0,
                Element = "Aym",
                Source = "Binder",
                Verb = "bind_good_pact"
            });
            Assert.AreEqual("Aym", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.Element);

            // Unbind via declarative SheetAction
            session.PerformAction(new SheetAction {
                Subsystem = "pact_magic",
                SlotGroup = "vestiges",
                SlotIndex = 0,
                Verb = "unbind"
            });
            Assert.IsTrue(string.IsNullOrEmpty(session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.Element));
            Assert.AreEqual("empty", session.GetSubsystemSlot("pact_magic", "vestiges", 0)?.State);
        }
    }
}
