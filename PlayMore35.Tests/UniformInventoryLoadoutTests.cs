using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;

namespace PlayMore35.Tests {
    [TestClass]
    public class UniformInventoryLoadoutTests {
        private IRulesCatalog catalog = null!;

        [TestInitialize]
        public void Setup() {
            catalog = new GameRulesCatalog();
        }

        private ICharacterSession CreateFighterSession() {
            var character = new Character();
            ICharacterSession session = new CharacterSession(character, catalog);
            session.SetIdentity("Valeros", "NG", "M", "human");
            session.SetClassLevel(0, "Fighter");
            session.SetAssignedAbilityScore("STR", 16);
            session.SetAssignedAbilityScore("DEX", 14);
            session.SetAssignedAbilityScore("CON", 12);
            session.SetAssignedAbilityScore("INT", 10);
            session.SetAssignedAbilityScore("WIS", 10);
            session.SetAssignedAbilityScore("CHA", 10);
            session.AddLocation("Pack");
            session.AddLocation("Horse");
            session.CountWeight("Horse", false);
            return session;
        }

        [TestMethod]
        public void AddItem_CoversWeaponsArmorShieldsSlottedAndSlotless_AndDerivesWeight() {
            ICharacterSession session = CreateFighterSession();

            session.AddItem("Pack", "longsword");
            session.AddItem("Pack", "full plate");
            session.AddItem("Pack", "heavy steel shield");
            session.AddItem("Pack", "torc of displacement and Con +2");
            session.AddItem("Pack", "cold weather outfit");

            var pack = session.Character.inventory["Pack"];
            Assert.AreEqual(1, pack.weapons.Count);
            Assert.AreEqual("longsword", pack.weapons[0].Name);
            Assert.AreEqual(1, pack.armor.Count);
            Assert.AreEqual("full plate", pack.armor[0].Name);
            Assert.AreEqual(1, pack.shields.Count);
            Assert.AreEqual("heavy steel shield", pack.shields[0].Name);
            Assert.AreEqual(1, pack.items["torc of displacement and Con +2"]);
            Assert.AreEqual(1, pack.items["cold weather outfit"]);

            // 4 (longsword) + 50 (full plate) + 15 (heavy steel shield) + 7 (cold weather outfit) = 76 lbs
            Assert.IsTrue(session.TotalWeight > 0m);
            Assert.AreEqual(0m, session.EquippedWeight);
        }

        [TestMethod]
        public void EquipAndUnequip_CoversAllFiveItemCategories_AndDerivesDynamicState() {
            ICharacterSession session = CreateFighterSession();
            int baseCon = session.GetStatistic("CON score").Value;
            int baseAc = session.GetStatistic("AC").Value;

            session.AddItem("Pack", "longsword");
            session.AddItem("Pack", "full plate");
            session.AddItem("Pack", "heavy steel shield");
            session.AddItem("Pack", "torc of displacement and Con +2");
            session.AddItem("Pack", "cold weather outfit");

            session.Equip("Pack", EquipmentSlot.PrimaryHand, "longsword");
            session.Equip("Pack", EquipmentSlot.Armor, "full plate");
            session.Equip("Pack", EquipmentSlot.Shield, "heavy steel shield");
            session.Equip("Pack", EquipmentSlot.Neck, "torc of displacement and Con +2");
            session.Equip("Pack", EquipmentSlot.Slotless, "cold weather outfit");

            Assert.AreEqual("longsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.AreEqual("full plate", session.Character.equipped.DonnedArmor?.Name);
            Assert.AreEqual("heavy steel shield", session.Character.equipped.OffHandShield?.Name);
            Assert.AreEqual("torc of displacement and Con +2", session.Character.equipped.SlottedItems[Equipped.Slot.NECK]);
            CollectionAssert.Contains(session.Character.equipped.SlotlessItems, "cold weather outfit");

            Assert.AreEqual(baseCon + 2, session.GetStatistic("CON score").Value);
            Assert.IsTrue(session.GetStatistic("AC").Value > baseAc);
            Assert.IsTrue(session.EquippedWeight > 0m);
            Assert.IsTrue(session.GetVisibleRoutines().Any(r => r.DisplayName.Contains("longsword")));

            session.Unequip(EquipmentSlot.PrimaryHand, "Pack");
            session.Unequip(EquipmentSlot.Armor, "Pack");
            session.Unequip(EquipmentSlot.Shield, "Pack");
            session.Unequip(EquipmentSlot.Neck, "Pack");
            session.Unequip("cold weather outfit", "Pack");

            Assert.IsNull(session.Character.equipped.PrimaryHandWeapon);
            Assert.IsNull(session.Character.equipped.DonnedArmor);
            Assert.IsNull(session.Character.equipped.OffHandShield);
            Assert.IsFalse(session.Character.equipped.SlottedItems.ContainsKey(Equipped.Slot.NECK));
            Assert.AreEqual(0, session.Character.equipped.SlotlessItems.Count);
            Assert.AreEqual(baseCon, session.GetStatistic("CON score").Value);
            Assert.AreEqual(baseAc, session.GetStatistic("AC").Value);
            Assert.AreEqual(0m, session.EquippedWeight);
        }

        [TestMethod]
        public void MoveItemAndRemoveItem_CoverAllCategories_AndDeriveWeight() {
            ICharacterSession session = CreateFighterSession();
            var mwkSword = new WeaponChoice {
                Name = "longsword",
                MeleeProperties = new List<string> { "mwk" }
            };

            session.AddItem("Pack", mwkSword);
            session.AddItem("Pack", "full plate");
            session.AddItem("Pack", "heavy steel shield");
            session.AddItem("Pack", "cold weather outfit", 2);

            decimal initialWeight = session.TotalWeight;
            Assert.IsTrue(initialWeight > 0m);

            session.MoveItem("Pack", "Horse", mwkSword);
            session.MoveItem("Pack", "Horse", "full plate");
            session.MoveItem("Pack", "Horse", "heavy steel shield");
            session.MoveItem("Pack", "Horse", "cold weather outfit", 1);

            Assert.IsTrue(session.TotalWeight < initialWeight);
            Assert.AreEqual(1, session.Character.inventory["Horse"].weapons.Count);
            Assert.AreEqual(1, session.Character.inventory["Horse"].armor.Count);
            Assert.AreEqual(1, session.Character.inventory["Horse"].shields.Count);
            Assert.AreEqual(1, session.Character.inventory["Horse"].items["cold weather outfit"]);

            int removed = session.RemoveItem("Pack", "cold weather outfit", 5);
            Assert.AreEqual(1, removed);
            Assert.AreEqual(0m, session.TotalWeight);
        }

        [TestMethod]
        public void SwapWeapons_SwapsPrimaryAndOffHand_AndUpdatesAttackRoutines() {
            ICharacterSession session = CreateFighterSession();

            session.AddItem("Pack", "longsword");
            session.AddItem("Pack", "dagger");
            session.Equip("Pack", EquipmentSlot.PrimaryHand, "longsword");
            session.Equip("Pack", EquipmentSlot.OffHand, "dagger");

            session.SwapWeapons();

            Assert.AreEqual("dagger", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.AreEqual("longsword", session.Character.equipped.OffHandWeapon?.Name);
            Assert.IsTrue(session.GetVisibleRoutines().Any());
        }

        [TestMethod]
        public void Equip_AutoInfersSlot_AndSwapsOccupiedSlotsAndTowerShieldExclusion() {
            ICharacterSession session = CreateFighterSession();

            session.AddItem("Pack", "longsword");
            session.AddItem("Pack", "dagger");
            session.AddItem("Pack", "full plate");
            session.AddItem("Pack", "chainmail");
            session.AddItem("Pack", "tower shield");
            session.AddItem("Pack", "torc of displacement and Con +2");
            session.AddItem("Pack", "cold weather outfit");

            session.Equip("Pack", "longsword");
            session.Equip("Pack", "full plate");
            session.Equip("Pack", "torc of displacement and Con +2");
            session.Equip("Pack", "cold weather outfit");

            Assert.AreEqual("longsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.AreEqual("full plate", session.Character.equipped.DonnedArmor?.Name);
            Assert.AreEqual("torc of displacement and Con +2", session.Character.equipped.SlottedItems[Equipped.Slot.NECK]);
            CollectionAssert.Contains(session.Character.equipped.SlotlessItems, "cold weather outfit");

            // Swap armor via Equip: full plate returns to Pack
            session.Equip("Pack", "chainmail");
            Assert.AreEqual("chainmail", session.Character.equipped.DonnedArmor?.Name);
            Assert.AreEqual(1, session.Character.inventory["Pack"].armor.Count);
            Assert.AreEqual("full plate", session.Character.inventory["Pack"].armor[0].Name);

            // Equip off-hand weapon, then equip tower shield -> off-hand weapon returns to Pack
            session.Equip("Pack", EquipmentSlot.OffHand, "dagger");
            Assert.AreEqual("dagger", session.Character.equipped.OffHandWeapon?.Name);
            session.Equip("Pack", "tower shield");
            Assert.AreEqual("tower shield", session.Character.equipped.OffHandShield?.Name);
            Assert.IsNull(session.Character.equipped.OffHandWeapon);
            Assert.IsTrue(session.Character.inventory["Pack"].weapons.Any(w => w.Name == "dagger"));
        }

        [TestMethod]
        public void UniformCommands_NoOpOnInvalidInputs_LeaveStateIntact() {
            ICharacterSession session = CreateFighterSession();
            session.AddItem("Pack", "longsword");
            session.AddItem("Pack", "torc of displacement and Con +2");

            // Wrong slot for neck item
            session.Equip("Pack", EquipmentSlot.Feet, "torc of displacement and Con +2");
            Assert.IsFalse(session.Character.equipped.SlottedItems.ContainsKey(Equipped.Slot.FEET));
            Assert.AreEqual(1, session.Character.inventory["Pack"].items["torc of displacement and Con +2"]);

            // Move to same location is no-op
            session.MoveItem("Pack", "Pack", "longsword");
            Assert.AreEqual(1, session.Character.inventory["Pack"].weapons.Count);

            // Unequip empty slot is no-op
            session.Unequip(EquipmentSlot.PrimaryHand, "Pack");
            Assert.AreEqual(1, session.Character.inventory["Pack"].weapons.Count);

            // Swap when both hands empty is no-op
            session.SwapWeapons();
            Assert.IsNull(session.Character.equipped.PrimaryHandWeapon);
            Assert.IsNull(session.Character.equipped.OffHandWeapon);
        }

        [TestMethod]
        public void NewCharacter_SeedsOnPersonLocation_AndJsonLoadDoesNotMutateInventory() {
            ICharacterSession newSession = new CharacterSession(new Character(), catalog);
            Assert.IsTrue(newSession.Character.inventory.ContainsKey("on person"));
            Assert.IsTrue(newSession.Character.inventory["on person"].weighs);

            var emptySaveJson = new JObject {
                ["inventory"] = new JObject()
            };
            ICharacterSession emptyLoadedSession = new CharacterSession(new Character(emptySaveJson), catalog);
            Assert.AreEqual(0, emptyLoadedSession.Character.inventory.Count);
            Assert.IsFalse(emptyLoadedSession.Character.inventory.ContainsKey("on person"));

            var customSaveJson = new JObject {
                ["inventory"] = new JObject {
                    ["Pack"] = new InventoryLocation().ToJson()
                }
            };
            ICharacterSession customLoadedSession = new CharacterSession(new Character(customSaveJson), catalog);
            Assert.AreEqual(1, customLoadedSession.Character.inventory.Count);
            Assert.IsTrue(customLoadedSession.Character.inventory.ContainsKey("Pack"));
            Assert.IsFalse(customLoadedSession.Character.inventory.ContainsKey("on person"));
        }

        [TestMethod]
        public void Equip_RingItem_EquipsIntoBothRing1AndRing2_ViaCharacterSession() {
            var ringEffect = new PlayMore35.Effects.Effect("Ring of Protection +1");
            var ringItem = new Item(ItemSlotKind.RING, ringEffect, weight: 0m);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["ring of protection +1"] = ringItem;

            ICharacterSession session = new CharacterSession(new Character(), fakeCatalog);
            Assert.AreEqual(ItemSlotKind.RING, session.SlotForItem("ring of protection +1"));
            CollectionAssert.AreEquivalent(
                new[] { EquipmentSlot.Ring1, EquipmentSlot.Ring2 },
                EquipmentSlotExtensions.SlotsFor(ItemSlotKind.RING).ToArray());
            Assert.AreEqual(ItemSlotKind.RING, EquipmentSlot.Ring1.GetSlotKind());
            Assert.AreEqual(ItemSlotKind.RING, EquipmentSlot.Ring2.GetSlotKind());

            session.AddItem("on person", "ring of protection +1", 2);

            session.Equip("on person", EquipmentSlot.Ring1, "ring of protection +1");
            session.Equip("on person", EquipmentSlot.Ring2, "ring of protection +1");

            Assert.AreEqual("ring of protection +1", session.Character.equipped.SlottedItems[Equipped.Slot.RING1]);
            Assert.AreEqual("ring of protection +1", session.Character.equipped.SlottedItems[Equipped.Slot.RING2]);
            Assert.IsFalse(session.Character.inventory["on person"].items.ContainsKey("ring of protection +1"));

            // Reject equipping a ring into a non-ring slot
            session.AddItem("on person", "ring of protection +1", 1);
            session.Equip("on person", EquipmentSlot.Neck, "ring of protection +1");
            Assert.IsFalse(session.Character.equipped.SlottedItems.ContainsKey(Equipped.Slot.NECK));
            Assert.AreEqual(1, session.Character.inventory["on person"].items["ring of protection +1"]);
        }
    }
}
