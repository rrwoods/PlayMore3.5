using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Subsystems;

namespace PlayMore35.Tests {
    [TestClass]
    public class SubsystemSlotTests {
        [TestMethod]
        public void DefaultConstructor_GrantSlotIsNull() {
            var slot = new SubsystemSlot();
            Assert.IsNull(slot.GrantSlot);
            Assert.IsFalse(slot.IsGrantedByEquippedItem);
        }

        [TestMethod]
        public void ParameterizedConstructor_SetsGrantSlot() {
            var grantKey = ProgressionSlotKey.Class("Warblade", 1);
            var slot = new SubsystemSlot("Steel Wind", "available", "Warblade", grantKey);

            Assert.AreEqual("Steel Wind", slot.Element);
            Assert.AreEqual("available", slot.State);
            Assert.AreEqual("Warblade", slot.Source);
            Assert.AreEqual(grantKey, slot.GrantSlot);
        }

        [TestMethod]
        public void IsGrantedByEquippedItem_DerivedFromItemGrantSlot() {
            var itemSlot = new SubsystemSlot("Iron Heart Surge", "available", "Item", ProgressionSlotKey.Item("Crown of White Raven"));
            Assert.IsTrue(itemSlot.IsGrantedByEquippedItem);

            var classSlot = new SubsystemSlot("Steel Wind", "available", "Warblade", ProgressionSlotKey.Class("Warblade", 1));
            Assert.IsFalse(classSlot.IsGrantedByEquippedItem);

            var advancementSlot = new SubsystemSlot("Burning Blade", "available", "Advancement", ProgressionSlotKey.Advancement(1));
            Assert.IsFalse(advancementSlot.IsGrantedByEquippedItem);
        }

        [TestMethod]
        public void JsonRoundTrip_WithGrantSlot_SerializesAndDeserializes() {
            var grantKey = ProgressionSlotKey.Item("Crown of White Raven");
            var original = new SubsystemSlot("Iron Heart Surge", "available", "Item", grantKey);

            var json = (JObject)original.ToJson();
            Assert.IsNotNull(json["slot"]);
            Assert.AreEqual("Item", (string)json["slot"]!["kind"]!);
            Assert.AreEqual("Crown of White Raven", (string)json["slot"]!["source"]!);
            Assert.AreEqual(-1, (int)json["slot"]!["level"]!);

            var restored = new SubsystemSlot(json);
            Assert.AreEqual(original, restored);
            Assert.IsNotNull(restored.GrantSlot);
            Assert.AreEqual(SlotKind.Item, restored.GrantSlot!.Kind);
            Assert.AreEqual("Crown of White Raven", restored.GrantSlot.Source);
            Assert.AreEqual(-1, restored.GrantSlot.Level);
            Assert.IsTrue(restored.IsGrantedByEquippedItem);
        }

        [TestMethod]
        public void JsonRoundTrip_WithoutGrantSlot_OmitsSlotProperty() {
            var original = new SubsystemSlot("Steel Wind", "available", "Warblade");

            var json = (JObject)original.ToJson();
            Assert.IsNull(json["slot"]);

            var restored = new SubsystemSlot(json);
            Assert.AreEqual(original, restored);
            Assert.IsNull(restored.GrantSlot);
        }

        [TestMethod]
        public void Equality_IncludesGrantSlot() {
            var key1 = ProgressionSlotKey.Class("Warblade", 1);
            var key2 = ProgressionSlotKey.Class("Warblade", 2);

            var slot1 = new SubsystemSlot("Steel Wind", "available", "Warblade", key1);
            var slot2 = new SubsystemSlot("Steel Wind", "available", "Warblade", key1);
            var slotDiffGrant = new SubsystemSlot("Steel Wind", "available", "Warblade", key2);
            var slotNullGrant = new SubsystemSlot("Steel Wind", "available", "Warblade");

            Assert.AreEqual(slot1, slot2);
            Assert.AreEqual(slot1.GetHashCode(), slot2.GetHashCode());
            Assert.AreNotEqual(slot1, slotDiffGrant);
            Assert.AreNotEqual(slot1, slotNullGrant);
        }

        [TestMethod]
        public void JsonRoundTrip_WithLevel_SerializesAndDeserializes() {
            var original = new SubsystemSlot("Magic Missile", "prepared", "Wizard", level: 1);

            var json = (JObject)original.ToJson();
            Assert.AreEqual(1, (int?)json["level"]);

            var restored = new SubsystemSlot(json);
            Assert.AreEqual(original, restored);
            Assert.AreEqual(1, restored.Level);
        }

        [TestMethod]
        public void JsonRoundTrip_WithoutLevel_OmitsLevelProperty() {
            var original = new SubsystemSlot("Steel Wind", "available", "Warblade");

            var json = (JObject)original.ToJson();
            Assert.IsNull(json["level"]);

            var restored = new SubsystemSlot(json);
            Assert.AreEqual(original, restored);
            Assert.IsNull(restored.Level);
        }

        [TestMethod]
        public void Equality_IncludesLevel() {
            var slotL1 = new SubsystemSlot("Magic Missile", "prepared", "Wizard", level: 1);
            var slotL1Copy = new SubsystemSlot("Magic Missile", "prepared", "Wizard", level: 1);
            var slotL2 = new SubsystemSlot("Magic Missile", "prepared", "Wizard", level: 2);
            var slotNull = new SubsystemSlot("Magic Missile", "prepared", "Wizard");

            Assert.AreEqual(slotL1, slotL1Copy);
            Assert.AreEqual(slotL1.GetHashCode(), slotL1Copy.GetHashCode());
            Assert.AreNotEqual(slotL1, slotL2);
            Assert.AreNotEqual(slotL1, slotNull);
        }

        [TestMethod]
        public void JsonRoundTrip_MinimumPrerequisiteCount_PreservesWhenNonZero_AndOmitsWhenZero() {
            var slotWithPrereq = new SubsystemSlot("Martial Spirit", "active", "Feats", ProgressionSlotKey.Advancement(1), minimumPrerequisiteCount: 1);
            var jsonWithPrereq = (JObject)slotWithPrereq.ToJson();
            Assert.AreEqual(1, (int?)jsonWithPrereq["minimum_prerequisite_count"]);
            var restoredWithPrereq = new SubsystemSlot(jsonWithPrereq);
            Assert.AreEqual(1, restoredWithPrereq.MinimumPrerequisiteCount);
            Assert.AreEqual(slotWithPrereq, restoredWithPrereq);

            var slotDefault = new SubsystemSlot("Martial Spirit", "active", "Feats", ProgressionSlotKey.Advancement(1));
            var jsonDefault = (JObject)slotDefault.ToJson();
            Assert.IsNull(jsonDefault["minimum_prerequisite_count"]);
            var restoredDefault = new SubsystemSlot(jsonDefault);
            Assert.AreEqual(0, restoredDefault.MinimumPrerequisiteCount);
            Assert.AreNotEqual(slotWithPrereq, slotDefault);
        }
    }
}
