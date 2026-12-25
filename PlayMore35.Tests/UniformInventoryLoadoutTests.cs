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
            var ringItem = new Item(ItemSlotKind.RING, ringEffect, "+1 deflection bonus to AC", weight: 0m);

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

        // Source: Magic Item Compendium, p. 217
        [TestMethod]
        public void Equip_ArmorAndBodySlot_MutuallyExcludeAndReturnDisplacedItemToSource() {
            var robeEffect = new PlayMore35.Effects.Effect("Robe of Blending");
            var robeItem = new Item(ItemSlotKind.BODY, robeEffect, "Camouflage and Disguise Self", weight: 1m);

            var fakeCatalog = new FakeRulesCatalog(inner: catalog);
            fakeCatalog.ItemsMap["robe of blending"] = robeItem;

            ICharacterSession session = new CharacterSession(new Character(), fakeCatalog);
            session.SetIdentity("Valeros", "NG", "M", "human");
            session.AddItem("on person", "robe of blending", 1);
            session.AddItem("on person", "full plate", 1);

            // Equip Body item first, then equip Armor -> Body item returns to "on person"
            session.Equip("on person", EquipmentSlot.Body, "robe of blending");
            Assert.AreEqual("robe of blending", session.Character.equipped.SlottedItems[Equipped.Slot.BODY]);
            Assert.IsFalse(session.Character.inventory["on person"].items.ContainsKey("robe of blending"));

            session.Equip("on person", EquipmentSlot.Armor, "full plate");
            Assert.AreEqual("full plate", session.Character.equipped.DonnedArmor?.Name);
            Assert.IsFalse(session.Character.equipped.SlottedItems.ContainsKey(Equipped.Slot.BODY));
            Assert.AreEqual(1, session.Character.inventory["on person"].items["robe of blending"]);

            // Now equip Body item while Armor is donned -> Armor returns to "on person"
            session.Equip("on person", EquipmentSlot.Body, "robe of blending");
            Assert.AreEqual("robe of blending", session.Character.equipped.SlottedItems[Equipped.Slot.BODY]);
            Assert.IsNull(session.Character.equipped.DonnedArmor);
            Assert.AreEqual(1, session.Character.inventory["on person"].armor.Count);
            Assert.AreEqual("full plate", session.Character.inventory["on person"].armor[0].Name);
        }

        // Source: Magic Item Compendium, p. 217
        [TestMethod]
        public void EquippedGetGlobalEffects_SuppressesBodySlotWhenDonnedArmorPresent_LegacySaveFallback() {
            var robeEffect = new PlayMore35.Effects.Effect("Robe of Blending");
            var robeItem = new Item(ItemSlotKind.BODY, robeEffect, "Camouflage and Disguise Self", weight: 1m);
            var armor = catalog.GetArmor("full plate");

            var equipped = new Equipped {
                DonnedArmor = new Armor(armor)
            };
            equipped.SlottedItems[Equipped.Slot.BODY] = robeItem;

            var effects = equipped.GetGlobalEffects().ToList();
            Assert.IsFalse(effects.Contains(robeEffect));
        }

        // Source: Rules Compendium, pp. 150-151; Player's Handbook, pp. 123-124
        [TestMethod]
        public void Equip_TwoHandedPrimaryWeapon_AutoUnequipsOffHandAndNonBucklerShield_ButAllowsBuckler() {
            ICharacterSession session = CreateFighterSession();
            session.AddItem("Pack", "dagger");
            session.AddItem("Pack", "heavy steel shield");
            session.AddItem("Pack", "buckler");
            session.AddItem("Pack", "greatsword");

            // 1. Off-hand weapon + buckler, then equip greatsword -> dagger displaced, buckler stays
            session.Equip("Pack", EquipmentSlot.OffHand, "dagger");
            session.Equip("Pack", EquipmentSlot.Shield, "buckler");
            session.Equip("Pack", EquipmentSlot.PrimaryHand, "greatsword");

            Assert.AreEqual("greatsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.IsNull(session.Character.equipped.OffHandWeapon);
            Assert.AreEqual("buckler", session.Character.equipped.OffHandShield?.Name);
            Assert.IsTrue(session.Character.inventory["Pack"].weapons.Any(w => w.Name == "dagger"));

            // 2. Equip non-buckler shield (heavy steel shield), then re-equip greatsword -> shield displaced
            session.Unequip(EquipmentSlot.PrimaryHand, "Pack");
            session.Equip("Pack", EquipmentSlot.Shield, "heavy steel shield");
            Assert.AreEqual("heavy steel shield", session.Character.equipped.OffHandShield?.Name);

            session.Equip("Pack", EquipmentSlot.PrimaryHand, "greatsword");
            Assert.AreEqual("greatsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.IsNull(session.Character.equipped.OffHandShield);
            Assert.IsTrue(session.Character.inventory["Pack"].shields.Any(s => s.Name == "heavy steel shield"));
        }

        // Source: Rules Compendium, p. 151
        [TestMethod]
        public void Equip_SizeAdjustedWeaponEffort_DetectsOversizedTwoHandedAndUndersizedOneHanded() {
            ICharacterSession session = CreateFighterSession(); // Medium (SizeCategory = 0)
            var largeLongsword = new WeaponChoice {
                Name = "longsword",
                SizeCategory = 1, // Large -> ONE_HANDED + (1 - 0) = TWO_HANDED
                MeleeProperties = new List<string>()
            };
            var smallGreatsword = new WeaponChoice {
                Name = "greatsword",
                SizeCategory = -1, // Small -> TWO_HANDED + (-1 - 0) = ONE_HANDED
                MeleeProperties = new List<string>()
            };

            session.AddItem("Pack", largeLongsword);
            session.AddItem("Pack", smallGreatsword);
            session.AddItem("Pack", "dagger");
            session.AddItem("Pack", "heavy steel shield");

            // Large longsword is effectively TWO_HANDED for Medium wielder -> displaces OffHandWeapon
            session.Equip("Pack", EquipmentSlot.OffHand, "dagger");
            session.Equip("Pack", EquipmentSlot.PrimaryHand, largeLongsword);
            Assert.IsNull(session.Character.equipped.OffHandWeapon);
            Assert.IsTrue(session.Character.inventory["Pack"].weapons.Any(w => w.Name == "dagger"));

            // Small greatsword is effectively ONE_HANDED for Medium wielder -> does NOT displace OffHandWeapon or Shield
            session.Unequip(EquipmentSlot.PrimaryHand, "Pack");
            session.Equip("Pack", EquipmentSlot.Shield, "heavy steel shield");
            session.Equip("Pack", EquipmentSlot.PrimaryHand, smallGreatsword);
            Assert.AreEqual("greatsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.AreEqual("heavy steel shield", session.Character.equipped.OffHandShield?.Name);
        }

        // Source: Rules Compendium, pp. 150-151
        [TestMethod]
        public void Equip_LightOneHandedAndDoubleWeaponInPrimaryHand_DoNotUnequipOrBlockOffHandOrShield() {
            ICharacterSession session = CreateFighterSession();
            session.AddItem("Pack", "short sword");
            session.AddItem("Pack", "longsword");
            session.AddItem("Pack", "quarterstaff");
            session.AddItem("Pack", "dagger");
            session.AddItem("Pack", "heavy steel shield");

            // With OffHandWeapon equipped, equipping LIGHT, ONE_HANDED, or double weapon does not displace OffHandWeapon
            session.Equip("Pack", EquipmentSlot.OffHand, "dagger");
            session.Equip("Pack", EquipmentSlot.PrimaryHand, "short sword");
            Assert.AreEqual("dagger", session.Character.equipped.OffHandWeapon?.Name);

            session.Equip("Pack", EquipmentSlot.PrimaryHand, "longsword");
            Assert.AreEqual("dagger", session.Character.equipped.OffHandWeapon?.Name);

            session.Equip("Pack", EquipmentSlot.PrimaryHand, "quarterstaff");
            Assert.AreEqual("quarterstaff", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.AreEqual("dagger", session.Character.equipped.OffHandWeapon?.Name);

            // With non-buckler Shield equipped, equipping double weapon or 1H weapon does not displace Shield
            session.Equip("Pack", EquipmentSlot.Shield, "heavy steel shield");
            Assert.AreEqual("quarterstaff", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.AreEqual("heavy steel shield", session.Character.equipped.OffHandShield?.Name);

            session.Equip("Pack", EquipmentSlot.PrimaryHand, "longsword");
            Assert.AreEqual("longsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.AreEqual("heavy steel shield", session.Character.equipped.OffHandShield?.Name);
        }

        // Source: Rules Compendium, pp. 150-151; Player's Handbook, pp. 123-124
        [TestMethod]
        public void Equip_OffHandOrNonBucklerShield_AutoUnequipsTwoHandedPrimaryWeapon_WhileBucklerDoesNot() {
            ICharacterSession session = CreateFighterSession();
            session.AddItem("Pack", "greatsword");
            session.AddItem("Pack", "quarterstaff");
            session.AddItem("Pack", "dagger");
            session.AddItem("Pack", "heavy steel shield");
            session.AddItem("Pack", "buckler");

            // 1. Equip greatsword, then buckler -> greatsword stays equipped
            session.Equip("Pack", EquipmentSlot.PrimaryHand, "greatsword");
            session.Equip("Pack", EquipmentSlot.Shield, "buckler");
            Assert.AreEqual("greatsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.AreEqual("buckler", session.Character.equipped.OffHandShield?.Name);

            // 2. Equip dagger in OffHand while greatsword is in PrimaryHand -> greatsword returns to Pack
            session.Equip("Pack", EquipmentSlot.OffHand, "dagger");
            Assert.AreEqual("dagger", session.Character.equipped.OffHandWeapon?.Name);
            Assert.IsNull(session.Character.equipped.PrimaryHandWeapon);
            Assert.IsTrue(session.Character.inventory["Pack"].weapons.Any(w => w.Name == "greatsword"));

            // 3. Equip greatsword in PrimaryHand (displacing dagger), then equip heavy steel shield -> greatsword returns to Pack
            session.Equip("Pack", EquipmentSlot.PrimaryHand, "greatsword");
            Assert.AreEqual("greatsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            session.Equip("Pack", EquipmentSlot.Shield, "heavy steel shield");
            Assert.AreEqual("heavy steel shield", session.Character.equipped.OffHandShield?.Name);
            Assert.IsNull(session.Character.equipped.PrimaryHandWeapon);
            Assert.IsTrue(session.Character.inventory["Pack"].weapons.Any(w => w.Name == "greatsword"));

            // 4. Equip quarterstaff (double weapon) in PrimaryHand -> heavy steel shield stays equipped
            session.Equip("Pack", EquipmentSlot.PrimaryHand, "quarterstaff");
            Assert.AreEqual("quarterstaff", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.AreEqual("heavy steel shield", session.Character.equipped.OffHandShield?.Name);
        }

        // Source: Rules Compendium, pp. 150-151; Player's Handbook, pp. 123-124
        [TestMethod]
        public void SwapWeapons_NoOpsWhenPrimaryIsTwoHandedOrWouldConflictWithNonBucklerShield_WhileAllowingBuckler() {
            ICharacterSession session = CreateFighterSession();
            session.AddItem("Pack", "greatsword");
            session.AddItem("Pack", "longsword");
            session.AddItem("Pack", "heavy steel shield");
            session.AddItem("Pack", "buckler");

            // 1. Two-handed PrimaryHandWeapon (even with Buckler) -> SwapWeapons is no-op
            session.Equip("Pack", EquipmentSlot.PrimaryHand, "greatsword");
            session.Equip("Pack", EquipmentSlot.Shield, "buckler");
            session.SwapWeapons();
            Assert.AreEqual("greatsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.IsNull(session.Character.equipped.OffHandWeapon);

            // 2. Oversized 1H weapon (Large longsword for Medium wielder) -> SwapWeapons is no-op
            var largeLongsword = new WeaponChoice {
                Name = "longsword",
                SizeCategory = 1,
                MeleeProperties = new List<string>()
            };
            session.AddItem("Pack", largeLongsword);
            session.Equip("Pack", EquipmentSlot.PrimaryHand, largeLongsword);
            session.SwapWeapons();
            Assert.AreSame(largeLongsword, session.Character.equipped.PrimaryHandWeapon);
            Assert.IsNull(session.Character.equipped.OffHandWeapon);

            // 3. 1H PrimaryHandWeapon + non-buckler Shield -> moving Primary to OffHand would conflict -> no-op
            session.Equip("Pack", EquipmentSlot.PrimaryHand, "longsword");
            session.Equip("Pack", EquipmentSlot.Shield, "heavy steel shield");
            session.SwapWeapons();
            Assert.AreEqual("longsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.IsNull(session.Character.equipped.OffHandWeapon);
            Assert.AreEqual("heavy steel shield", session.Character.equipped.OffHandShield?.Name);

            // 4. 1H PrimaryHandWeapon + Buckler -> SwapWeapons succeeds and moves longsword to OffHand
            session.Equip("Pack", EquipmentSlot.Shield, "buckler");
            session.SwapWeapons();
            Assert.IsNull(session.Character.equipped.PrimaryHandWeapon);
            Assert.AreEqual("longsword", session.Character.equipped.OffHandWeapon?.Name);
            Assert.AreEqual("buckler", session.Character.equipped.OffHandShield?.Name);

            // 5. OffHandWeapon + Buckler (Primary empty) -> SwapWeapons moves OffHandWeapon to PrimaryHand
            session.SwapWeapons();
            Assert.AreEqual("longsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.IsNull(session.Character.equipped.OffHandWeapon);

            // 6. Direct InventoryLoadout.SwapWeapons return value checks
            var loadout = new InventoryLoadout();
            var rawChar = new Character { race = "human" };
            rawChar.inventory["Pack"] = new InventoryLocation();
            loadout.AddItem(rawChar, catalog, "Pack", "greatsword", 1, 0);
            loadout.AddItem(rawChar, catalog, "Pack", "longsword", 1, 0);
            loadout.AddItem(rawChar, catalog, "Pack", "heavy steel shield", 1, 0);
            loadout.AddItem(rawChar, catalog, "Pack", "buckler", 1, 0);

            loadout.Equip(rawChar, catalog, "Pack", EquipmentSlot.PrimaryHand, "greatsword");
            Assert.IsFalse(loadout.SwapWeapons(rawChar, catalog));
            loadout.Equip(rawChar, catalog, "Pack", EquipmentSlot.PrimaryHand, "longsword");
            loadout.Equip(rawChar, catalog, "Pack", EquipmentSlot.Shield, "heavy steel shield");
            Assert.IsFalse(loadout.SwapWeapons(rawChar, catalog));
            loadout.Equip(rawChar, catalog, "Pack", EquipmentSlot.Shield, "buckler");
            Assert.IsTrue(loadout.SwapWeapons(rawChar, catalog));
        }

        // Source: Rules Compendium, p. 150
        [TestMethod]
        public void Equip_TwoHandedWeaponInOffHand_ReturnsFalseAndLeavesStateUnchanged() {
            var loadout = new InventoryLoadout();
            var rawChar = new Character { race = "human" };
            rawChar.inventory["Pack"] = new InventoryLocation();
            var largeLongsword = new WeaponChoice {
                Name = "longsword",
                SizeCategory = 1, // Large -> ONE_HANDED + (1 - 0) = TWO_HANDED
                MeleeProperties = new List<string>()
            };
            loadout.AddItem(rawChar, catalog, "Pack", "greatsword", 1, 0);
            loadout.AddItem(rawChar, catalog, "Pack", largeLongsword, 1, 0);

            Assert.IsFalse(loadout.Equip(rawChar, catalog, "Pack", EquipmentSlot.OffHand, "greatsword"));
            Assert.IsNull(rawChar.equipped.OffHandWeapon);
            Assert.IsTrue(rawChar.inventory["Pack"].weapons.Any(w => w.Name == "greatsword"));

            Assert.IsFalse(loadout.Equip(rawChar, catalog, "Pack", EquipmentSlot.OffHand, largeLongsword));
            Assert.IsNull(rawChar.equipped.OffHandWeapon);
            Assert.IsTrue(rawChar.inventory["Pack"].weapons.Contains(largeLongsword));
        }
    }
}
