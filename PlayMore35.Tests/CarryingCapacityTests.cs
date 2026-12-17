using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;

namespace PlayMore35.Tests {
    [TestClass]
    public class CarryingCapacityTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        private CharacterSession CreateStr14Session(out Character character) {
            character = new Character();
            character.inventory["Backpack"] = new InventoryLocation() { weighs = true };
            var session = new CharacterSession(character, catalog);
            session.SetIdentity("", "", "", "human");
            session.SetAssignedAbilityScore("STR", 14); // 58 / 116 / 175
            return session;
        }

        [TestMethod]
        public void GetCarryingCapacityStatus_ReturnsThresholdsAndLightCategory_ForStr14() {
            var session = CreateStr14Session(out _);
            session.AddItem("Backpack", "bedroll", 1); // 5 lbs
            session.Recalculate();

            var status = session.GetCarryingCapacityStatus();

            Assert.AreEqual(5m, status.TotalLoad);
            Assert.AreEqual(0m, status.EquippedWeight);
            Assert.AreEqual(58, status.LightLoad);
            Assert.AreEqual(116, status.MediumLoad);
            Assert.AreEqual(175, status.HeavyLoad);
            Assert.AreEqual(LoadCategory.Light, status.Category);
            Assert.IsFalse(status.IsEncumberedByArmor);
        }

        [TestMethod]
        public void GetCarryingCapacityStatus_ClassifiesBoundaryFractionalMediumHeavyAndOverloaded() {
            var session = CreateStr14Session(out _);

            // 58.0 lbs -> Light
            session.AddItem("Backpack", "bedroll", 11); // 55 lbs
            session.AddItem("Backpack", "piton", 6);    // 3 lbs
            session.Recalculate();
            Assert.AreEqual(58.0m, session.GetCarryingCapacityStatus().TotalLoad);
            Assert.AreEqual(LoadCategory.Light, session.GetCarryingCapacityStatus().Category);

            // 58.5 lbs -> Medium (direct decimal comparison > 58)
            session.AddItem("Backpack", "piton", 1);
            session.Recalculate();
            Assert.AreEqual(58.5m, session.GetCarryingCapacityStatus().TotalLoad);
            Assert.AreEqual(LoadCategory.Medium, session.GetCarryingCapacityStatus().Category);

            // 117.0 lbs -> Heavy (> 116, <= 175)
            session.AddItem("Backpack", "piton", 117); // +58.5 -> 117.0
            session.Recalculate();
            Assert.AreEqual(117.0m, session.GetCarryingCapacityStatus().TotalLoad);
            Assert.AreEqual(LoadCategory.Heavy, session.GetCarryingCapacityStatus().Category);

            // 176.0 lbs -> Overloaded (> 175)
            session.AddItem("Backpack", "piton", 118); // +59.0 -> 176.0
            session.Recalculate();
            Assert.AreEqual(176.0m, session.GetCarryingCapacityStatus().TotalLoad);
            Assert.AreEqual(LoadCategory.Overloaded, session.GetCarryingCapacityStatus().Category);
        }

        [TestMethod]
        public void GetCarryingCapacityStatus_TracksArmorEncumbranceForMediumAndHeavyArmor() {
            var session = CreateStr14Session(out Character character);

            session.AddItem("Backpack", "chain shirt");
            session.Equip("Backpack", EquipmentSlot.Armor, character.inventory["Backpack"].armor[0]);
            Assert.IsFalse(session.GetCarryingCapacityStatus().IsEncumberedByArmor);

            session.Unequip(EquipmentSlot.Armor, "Backpack");
            session.AddItem("Backpack", "hide armor");
            session.Equip("Backpack", EquipmentSlot.Armor, character.inventory["Backpack"].armor[1]);
            Assert.IsTrue(session.GetCarryingCapacityStatus().IsEncumberedByArmor);
        }
    }
}
