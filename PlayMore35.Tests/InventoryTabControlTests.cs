using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Rules;
using PlayMore35.UI;

namespace PlayMore35.Tests {
    [TestClass]
    public class InventoryTabControlTests {
        private static CharacterSession CreateSession() {
            var gameCatalog = new GameRulesCatalog();
            var catalog = new FakeRulesCatalog(inner: gameCatalog);
            catalog.WeaponsMap["longsword"] = gameCatalog.GetWeapon("longsword");
            catalog.ItemsMap["robe of blending"] = new Item(ItemSlotKind.BODY, new PlayMore35.Effects.Effect("Robe of Blending"), "Camouflage and Disguise Self", weight: 1m);
            catalog.ItemsMap["ring of protection +1"] = new Item(ItemSlotKind.RING, new PlayMore35.Effects.Effect("Ring of Protection +1"), "+1 deflection bonus to AC", weight: 0m);
            var character = new Character { race = "human" };
            var session = new CharacterSession(character, catalog);
            session.SetIdentity("Test Hero", "Neutral", "M", "human");
            session.SetAssignedAbilityScore("STR", 14);
            session.Recalculate();
            return session;
        }

        [TestMethod]
        public void InventoryTabControl_MountsThreeColumnLayoutInMainForm() {
            var session = CreateSession();
            using var form = new MainForm(session);
            form.Show();

            var tabMain = form.Controls.Find("tabMain", true).OfType<TabControl>().Single();
            var pagInventory = tabMain.TabPages["pagInventory"];
            Assert.IsNotNull(pagInventory);

            var invControl = pagInventory.Controls.OfType<InventoryTabControl>().FirstOrDefault();
            Assert.IsNotNull(invControl, "pagInventory should host an InventoryTabControl.");
            Assert.AreEqual(DockStyle.Fill, invControl.Dock);

            var headers = GetDescendants<Label>(invControl)
                .Select(l => l.Text)
                .ToList();
            CollectionAssert.Contains(headers, "EQUIPPED GEAR");
            CollectionAssert.Contains(headers, "POSSESSIONS");
            CollectionAssert.Contains(headers, "LOAD");
            CollectionAssert.Contains(headers, "MONEY");
        }

        [TestMethod]
        public void EquippedGear_DisplaysCombatWornAndSlotless_WithUnequipReturningToActiveLocation() {
            var session = CreateSession();
            session.AddItem("on person", "longsword");
            session.AddItem("on person", "full plate");
            session.AddItem("on person", "torc of displacement and Con +2");
            session.AddItem("on person", "cold weather outfit");
            session.Equip("on person", EquipmentSlot.PrimaryHand, "longsword");
            session.Equip("on person", EquipmentSlot.Armor, "full plate");
            session.Equip("on person", EquipmentSlot.Neck, "torc of displacement and Con +2");
            session.Equip("on person", EquipmentSlot.Slotless, "cold weather outfit");

            int refreshCount = 0;
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session, () => refreshCount++);
            host.Controls.Add(inv);
            host.Show();

            var headers = GetDescendants<Label>(inv).Select(l => l.Text).ToList();
            CollectionAssert.Contains(headers, "COMBAT LOADOUT");
            CollectionAssert.Contains(headers, "MAGIC ITEM SLOTS");
            CollectionAssert.Contains(headers, "SLOTLESS (1)");

            var unequipButtons = GetDescendants<Button>(inv).Where(b => b.Text == "Unequip").ToList();
            Assert.AreEqual(4, unequipButtons.Count);
            Assert.IsTrue(unequipButtons.All(b => b.Width == 70), "All Unequip buttons should have Width = 70.");

            // Unequip Primary Hand (longsword)
            var primaryUnequip = unequipButtons.First(b => GetDescendants<Label>(b.Parent!).Any(l => l.Text == "PRIMARY HAND"));
            primaryUnequip.PerformClick();
            Assert.IsNull(session.Character.equipped.PrimaryHandWeapon);
            Assert.IsTrue(session.Character.inventory["on person"].weapons.Any(w => w.Name == "longsword"));
            Assert.IsTrue(refreshCount > 0);

            // Unequip Slotless item
            var slotlessUnequip = GetDescendants<Button>(inv)
                .First(b => b.Text == "Unequip" && GetDescendants<Label>(b.Parent!).Any(l => l.Text.Contains("cold weather outfit")));
            slotlessUnequip.PerformClick();
            Assert.AreEqual(0, session.Character.equipped.SlotlessItems.Count);
            Assert.AreEqual(1, session.Character.inventory["on person"].items["cold weather outfit"]);
        }

        [TestMethod]
        public void EquippedGear_SwapHands_DisabledWhenIllegal_AndSwapsWhenLegal() {
            var session = CreateSession();
            int refreshCount = 0;
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session, () => refreshCount++);
            host.Controls.Add(inv);
            host.Show();

            Button FindSwapButton() => GetDescendants<Button>(inv).Single(b => b.Text == "⇄ Swap Hands");

            // Empty hands -> disabled
            Assert.IsFalse(FindSwapButton().Enabled);

            // 2H weapon in Primary Hand -> disabled
            session.AddItem("on person", "greatsword");
            session.Equip("on person", EquipmentSlot.PrimaryHand, "greatsword");
            inv.RefreshFromSession();
            Assert.IsFalse(FindSwapButton().Enabled);

            // 1H weapon + non-buckler shield -> disabled
            session.Unequip(EquipmentSlot.PrimaryHand, "on person");
            session.AddItem("on person", "longsword");
            session.AddItem("on person", "heavy steel shield");
            session.Equip("on person", EquipmentSlot.PrimaryHand, "longsword");
            session.Equip("on person", EquipmentSlot.Shield, "heavy steel shield");
            inv.RefreshFromSession();
            Assert.IsFalse(FindSwapButton().Enabled);

            // 1H weapon + buckler -> enabled, clicking swaps to Off-Hand
            session.AddItem("on person", "buckler");
            session.Equip("on person", EquipmentSlot.Shield, "buckler");
            inv.RefreshFromSession();
            Assert.IsTrue(FindSwapButton().Enabled);

            int beforeRefresh = refreshCount;
            FindSwapButton().PerformClick();
            Assert.IsNull(session.Character.equipped.PrimaryHandWeapon);
            Assert.AreEqual("longsword", session.Character.equipped.OffHandWeapon?.Name);
            Assert.IsTrue(refreshCount > beforeRefresh);
        }

        [TestMethod]
        public void EquippedGear_LinkedBlockingBanners_ShowAmberLockForConflicts_ExceptBuckler() {
            var session = CreateSession();
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session);
            host.Controls.Add(inv);
            host.Show();

            string? GetSlotBodyText(string slotHeader) {
                var headerLbl = GetDescendants<Label>(inv).First(l => l.Text == slotHeader.ToUpperInvariant());
                return GetDescendants<Label>(headerLbl.Parent!).First(l => l != headerLbl).Text;
            }

            // Armor -> Body blocked
            session.AddItem("on person", "full plate");
            session.Equip("on person", EquipmentSlot.Armor, "full plate");
            inv.RefreshFromSession();
            StringAssert.StartsWith(GetSlotBodyText("Body"), "🔒");

            // Body -> Armor blocked
            session.AddItem("on person", "robe of blending");
            session.Equip("on person", EquipmentSlot.Body, "robe of blending");
            inv.RefreshFromSession();
            StringAssert.StartsWith(GetSlotBodyText("Armor"), "🔒");

            // 2H Primary Hand -> Off-Hand & Shield blocked
            session.AddItem("on person", "greatsword");
            session.Equip("on person", EquipmentSlot.PrimaryHand, "greatsword");
            inv.RefreshFromSession();
            StringAssert.StartsWith(GetSlotBodyText("Off-Hand"), "🔒");
            StringAssert.StartsWith(GetSlotBodyText("Shield"), "🔒");

            // Off-Hand -> Shield blocked
            session.Unequip(EquipmentSlot.PrimaryHand, "on person");
            session.AddItem("on person", "dagger");
            session.Equip("on person", EquipmentSlot.OffHand, "dagger");
            inv.RefreshFromSession();
            StringAssert.StartsWith(GetSlotBodyText("Shield"), "🔒");

            // Non-buckler Shield -> Off-Hand blocked
            session.AddItem("on person", "heavy steel shield");
            session.Equip("on person", EquipmentSlot.Shield, "heavy steel shield");
            inv.RefreshFromSession();
            StringAssert.StartsWith(GetSlotBodyText("Off-Hand"), "🔒");

            // Buckler -> Off-Hand NOT blocked
            session.AddItem("on person", "buckler");
            session.Equip("on person", EquipmentSlot.Shield, "buckler");
            inv.RefreshFromSession();
            Assert.IsFalse(GetSlotBodyText("Off-Hand")!.StartsWith("🔒"), "Buckler should not block Off-Hand.");
        }

        [TestMethod]
        public void CarriedAndStored_LocationPillsAndAddItem_SwitchActiveLocationAndAddToActive() {
            var session = CreateSession();
            session.AddLocation("Backpack");
            session.AddItem("on person", "dagger");

            int refreshCount = 0;
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(
                session,
                () => refreshCount++,
                dlg => {
                    dlg.tabAddItem.SelectedTab = dlg.pagWeapons;
                    dlg.lstAddWeapon.SelectedItem = "longsword";
                    return DialogResult.OK;
                });
            host.Controls.Add(inv);
            host.Show();

            var pillOnPerson = GetDescendants<Button>(inv).Single(b => b.Text == "on person (1)");
            var pillBackpack = GetDescendants<Button>(inv).Single(b => b.Text == "Backpack (0)");
            Assert.IsNotNull(pillOnPerson);

            // Switch active location to Backpack
            pillBackpack.PerformClick();
            StringAssert.Contains(
                GetDescendants<Label>(inv).First(l => l.Text.Contains("Unequip →")).Text,
                "Unequip → Backpack");

            // Click "+ Add Item..." -> adds longsword to Backpack
            var btnAdd = GetDescendants<Button>(inv).Single(b => b.Text == "+ Add Item...");
            btnAdd.PerformClick();

            Assert.AreEqual(1, session.Character.inventory["Backpack"].weapons.Count);
            Assert.AreEqual("longsword", session.Character.inventory["Backpack"].weapons[0].Name);
            Assert.IsNotNull(GetDescendants<Button>(inv).SingleOrDefault(b => b.Text == "Backpack (1)"));
            Assert.IsTrue(refreshCount > 0);
        }

        [TestMethod]
        public void CarriedAndStored_SmartEquip_UsesOneClickForSingleSlotAndDropdownForMultiSlot() {
            var session = CreateSession();
            session.AddItem("on person", "full plate");
            session.AddItem("on person", "greatsword");
            session.AddItem("on person", "longsword");
            session.AddItem("on person", "ring of protection +1");

            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session);
            host.Controls.Add(inv);
            host.Show();

            Button GetEquipButtonForItem(string itemName) {
                var lbl = GetDescendants<Label>(inv).First(l => l.Text.StartsWith(itemName, StringComparison.OrdinalIgnoreCase));
                return GetDescendants<Button>(lbl.Parent!).First(b => b.Text == "Equip" || b.Text == "Equip ▾");
            }

            // Single-slot armor -> "Equip" 1-click
            var btnArmor = GetEquipButtonForItem("full plate");
            Assert.AreEqual("Equip", btnArmor.Text);
            btnArmor.PerformClick();
            Assert.AreEqual("full plate", session.Character.equipped.DonnedArmor?.Name);

            // 2H weapon -> "Equip" 1-click (Primary Hand only)
            var btnGreatsword = GetEquipButtonForItem("greatsword");
            Assert.AreEqual("Equip", btnGreatsword.Text);

            // 1H weapon -> "Equip ▾" with Primary Hand / Off-Hand
            var btnLongsword = GetEquipButtonForItem("longsword");
            Assert.AreEqual("Equip ▾", btnLongsword.Text);
            Assert.IsNotNull(btnLongsword.ContextMenuStrip);
            CollectionAssert.AreEqual(
                new[] { "Primary Hand", "Off-Hand" },
                btnLongsword.ContextMenuStrip.Items.Cast<ToolStripItem>().Select(i => i.Text).ToArray());
            btnLongsword.ContextMenuStrip.Items[1].PerformClick(); // Off-Hand
            Assert.AreEqual("longsword", session.Character.equipped.OffHandWeapon?.Name);

            // Ring -> "Equip ▾" with Ring 1 / Ring 2 driven by SlotsFor(ItemSlotKind.RING)
            var btnRing = GetEquipButtonForItem("ring of protection +1");
            Assert.AreEqual("Equip ▾", btnRing.Text);
            Assert.IsNotNull(btnRing.ContextMenuStrip);
            CollectionAssert.AreEqual(
                new[] { "Ring 1", "Ring 2" },
                btnRing.ContextMenuStrip.Items.Cast<ToolStripItem>().Select(i => i.Text).ToArray());
            btnRing.ContextMenuStrip.Items[1].PerformClick(); // Ring 2
            Assert.AreEqual("ring of protection +1", session.Character.equipped.SlottedItems[Equipped.Slot.RING2]);
        }

        [TestMethod]
        public void LoadAndMoneyCards_ComposeEncumbrancePanelLocationBreakdownAndGoldLedger() {
            var session = CreateSession();
            session.AddLocation("Horse");
            session.CountWeight("Horse", false);
            session.AddItem("on person", "longsword"); // 4 lb
            session.AddItem("on person", "dagger"); // 1 lb
            session.Equip("on person", EquipmentSlot.PrimaryHand, "dagger");
            session.AddItem("Horse", "bedroll"); // 5 lb (excluded)

            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session);
            host.Controls.Add(inv);
            host.Show();

            var encPanel = GetDescendants<EncumbrancePanel>(inv).SingleOrDefault();
            Assert.IsNotNull(encPanel, "LOAD card should compose EncumbrancePanel.");
            StringAssert.Contains(encPanel.SummaryText, "5"); // 1 equipped + 4 on person

            var labels = GetDescendants<Label>(inv).Select(l => l.Text).ToList();
            CollectionAssert.Contains(labels, "Equipped Gear: 1 lbs");
            CollectionAssert.Contains(labels, "on person: 4 lbs");
            CollectionAssert.Contains(labels, "Horse: 5 lbs (excluded)");

            var ledger = GetDescendants<TabularLedgerPanel>(inv).SingleOrDefault();
            Assert.IsNotNull(ledger, "MONEY card should compose TabularLedgerPanel.");
            var datePicker = GetDescendants<DateOverridePicker>(inv).SingleOrDefault();
            Assert.IsNotNull(datePicker, "MONEY card should compose DateOverridePicker.");

            var txtDesc = GetDescendants<TextBox>(inv).Single(t => t.Name == "txtMoneyDesc");
            var txtAmt = GetDescendants<TextBox>(inv).Single(t => t.Name == "txtMoneyAmt");
            var btnAdd = GetDescendants<Button>(inv).Single(b => b.Text == "Add");

            txtDesc.Text = "Quest reward";
            txtAmt.Text = "150";
            btnAdd.PerformClick();

            Assert.AreEqual(1, session.Character.transactions.Count);
            Assert.AreEqual(1, ledger.ViewModel.RowCount);
            Assert.IsTrue(
                GetDescendants<Label>(inv).Any(l => l.Text.Contains("Total Money:") && l.Text.Contains("150") && l.Text.Contains("gp")),
                "Total Money label should reflect updated gold total.");
        }

        [TestMethod]
        public void MainForm_EquippingWeaponInInventoryTab_RefreshesAttackRoutinesOnCharacterTab() {
            var session = CreateSession();
            session.AddItem("on person", "longsword");

            using var form = new MainForm(session);
            form.Show();

            var inv = GetDescendants<InventoryTabControl>(form).Single();
            var charTab = GetDescendants<CharacterTabControl>(form).Single();

            Assert.IsFalse(
                GetDescendants<Label>(charTab).Any(l => l.Text.IndexOf("longsword", StringComparison.OrdinalIgnoreCase) >= 0),
                "CharacterTabControl should not show longsword before equipping.");

            var lbl = GetDescendants<Label>(inv).First(l => l.Text.StartsWith("longsword", StringComparison.OrdinalIgnoreCase));
            var btnEquip = GetDescendants<Button>(lbl.Parent!).First(b => b.Text == "Equip ▾");
            btnEquip.ContextMenuStrip!.Items[0].PerformClick(); // Primary Hand

            Assert.AreEqual("longsword", session.Character.equipped.PrimaryHandWeapon?.Name);
            Assert.IsTrue(
                GetDescendants<Label>(charTab).Any(l => l.Text.IndexOf("longsword", StringComparison.OrdinalIgnoreCase) >= 0),
                "CharacterTabControl should refresh Attack Routines after equipping in InventoryTabControl.");
        }

        [TestMethod]
        public void CarriedAndStored_CountsTowardLoadToggle_UpdatesSessionAndLoadSummary() {
            var session = CreateSession();
            session.AddLocation("Backpack");
            session.AddItem("Backpack", "bedroll"); // 5 lb

            int refreshCount = 0;
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session, () => refreshCount++);
            host.Controls.Add(inv);
            host.Show();

            var pillBackpack = GetDescendants<Button>(inv).Single(b => b.Text == "Backpack (1)");
            pillBackpack.PerformClick();

            var chkCounts = GetDescendants<CheckBox>(inv).Single(c => c.Text == "Counts toward load");
            Assert.IsTrue(chkCounts.Checked);
            Assert.IsTrue(session.Character.inventory["Backpack"].weighs);
            Assert.IsTrue(GetDescendants<Label>(inv).Any(l => l.Text == "5 lbs"));

            int beforeRefresh = refreshCount;
            chkCounts.Checked = false;

            Assert.IsFalse(session.Character.inventory["Backpack"].weighs);
            Assert.AreEqual(0m, session.TotalWeight);
            Assert.IsTrue(GetDescendants<Label>(inv).Any(l => l.Text == "Backpack: 5 lbs (excluded)"));
            Assert.IsTrue(refreshCount > beforeRefresh);
        }

        [TestMethod]
        public void CarriedAndStored_SearchFilter_FiltersActiveLocationItemsCaseInsensitively() {
            var session = CreateSession();
            session.AddItem("on person", "longsword");
            session.AddItem("on person", "dagger");
            session.AddItem("on person", "bedroll");

            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session);
            host.Controls.Add(inv);
            host.Show();

            var txtSearch = GetDescendants<TextBox>(inv).Single(t => t.Name == "txtInventorySearch");
            var itemsHost = GetDescendants<Panel>(inv).Single(p => p.Name == "itemsHost");

            Assert.AreEqual(3, itemsHost.Controls.Count);

            txtSearch.Text = "SWORD";
            Assert.AreEqual(1, itemsHost.Controls.Count);
            Assert.IsTrue(GetDescendants<Label>(itemsHost).Any(l => l.Text.StartsWith("longsword")));

            txtSearch.Text = "";
            Assert.AreEqual(3, itemsHost.Controls.Count);
        }

        [TestMethod]
        public void CarriedAndStored_MoveAndRemove_UpdatesLocationsAndSession() {
            var session = CreateSession();
            session.AddLocation("Backpack");
            session.AddItem("on person", "bedroll", 3);
            session.AddItem("on person", "longsword");

            int refreshCount = 0;
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session, () => refreshCount++);
            host.Controls.Add(inv);
            host.Show();

            Button FindRowButton(string itemPrefix, string buttonText) {
                var lbl = GetDescendants<Label>(inv).First(l => l.Text.StartsWith(itemPrefix, StringComparison.OrdinalIgnoreCase));
                return GetDescendants<Button>(lbl.Parent!).Single(b => b.Text == buttonText);
            }

            // Stack of 3 bedrolls -> Move 1 and Move All (3)
            var btnMoveBedroll = FindRowButton("bedroll", "Move ▾");
            Assert.IsTrue(btnMoveBedroll.Enabled);
            Assert.IsNotNull(btnMoveBedroll.ContextMenuStrip);
            CollectionAssert.AreEqual(
                new[] { "Move 1 → Backpack", "Move All (3) → Backpack" },
                btnMoveBedroll.ContextMenuStrip.Items.Cast<ToolStripItem>().Select(i => i.Text).ToArray());

            btnMoveBedroll.ContextMenuStrip.Items[0].PerformClick(); // Move 1
            Assert.AreEqual(2, session.Character.inventory["on person"].items["bedroll"]);
            Assert.AreEqual(1, session.Character.inventory["Backpack"].items["bedroll"]);

            btnMoveBedroll = FindRowButton("bedroll", "Move ▾");
            btnMoveBedroll.ContextMenuStrip!.Items[1].PerformClick(); // Move All (2)
            Assert.IsFalse(session.Character.inventory["on person"].items.ContainsKey("bedroll"));
            Assert.AreEqual(3, session.Character.inventory["Backpack"].items["bedroll"]);

            // Remove longsword via ×
            int beforeRefresh = refreshCount;
            var btnRemoveSword = FindRowButton("longsword", "×");
            btnRemoveSword.PerformClick();
            Assert.AreEqual(0, session.Character.inventory["on person"].weapons.Count);
            Assert.IsTrue(refreshCount > beforeRefresh);
        }

        [TestMethod]
        public void CarriedAndStored_LocationsMenu_SupportsNewRenameAndDeleteGuards() {
            var session = CreateSession();
            var promptResponses = new Queue<string?>(new[] { "Backpack", "Pack" });

            int refreshCount = 0;
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(
                session,
                () => refreshCount++,
                promptText: (_, _, _) => promptResponses.Dequeue());
            host.Controls.Add(inv);
            host.Show();

            Button FindLocMenuButton() => GetDescendants<Button>(inv).Single(b => b.Text == "Locations ▾");

            // 1. Only 1 location ("on person", empty) -> Delete is disabled
            var menu = FindLocMenuButton().ContextMenuStrip!;
            Assert.AreEqual("+ New Location...", menu.Items[0].Text);
            Assert.AreEqual("Rename \"on person\"...", menu.Items[1].Text);
            Assert.AreEqual("Delete \"on person\"", menu.Items[2].Text);
            Assert.IsFalse(menu.Items[2].Enabled, "Delete should be disabled when only 1 location exists.");

            // 2. "+ New Location..." -> creates "Backpack" and makes it active
            menu.Items[0].PerformClick();
            Assert.IsTrue(session.Character.inventory.ContainsKey("Backpack"));
            menu = FindLocMenuButton().ContextMenuStrip!;
            Assert.AreEqual("Rename \"Backpack\"...", menu.Items[1].Text);
            Assert.AreEqual("Delete \"Backpack\"", menu.Items[2].Text);
            Assert.IsTrue(menu.Items[2].Enabled, "Delete should be enabled for empty location when >1 locations exist.");

            // 3. "Rename \"Backpack\"..." -> renames to "Pack"
            menu.Items[1].PerformClick();
            Assert.IsFalse(session.Character.inventory.ContainsKey("Backpack"));
            Assert.IsTrue(session.Character.inventory.ContainsKey("Pack"));

            // 4. Add item to "Pack" -> Delete becomes disabled
            session.AddItem("Pack", "bedroll");
            inv.RefreshFromSession();
            menu = FindLocMenuButton().ContextMenuStrip!;
            Assert.IsFalse(menu.Items[2].Enabled, "Delete should be disabled when active location is non-empty.");

            // 5. Remove item from "Pack" -> Delete enabled, clicking removes "Pack"
            session.RemoveItem("Pack", "bedroll");
            inv.RefreshFromSession();
            menu = FindLocMenuButton().ContextMenuStrip!;
            Assert.IsTrue(menu.Items[2].Enabled);
            menu.Items[2].PerformClick();
            Assert.IsFalse(session.Character.inventory.ContainsKey("Pack"));
            Assert.IsTrue(session.Character.inventory.ContainsKey("on person"));
        }

        [TestMethod]
        public void InventoryTabControl_LayoutProportionsMnemonicsAndNoOverlap() {
            var session = CreateSession();
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session);
            host.Controls.Add(inv);
            host.Show();
            host.PerformLayout();

            var tbl = GetDescendants<TableLayoutPanel>(inv).Single(t => t.Name == "tblInventoryColumns");
            Assert.AreEqual(3, tbl.ColumnStyles.Count);
            Assert.AreEqual(26f, tbl.ColumnStyles[0].Width);
            Assert.AreEqual(32f, tbl.ColumnStyles[1].Width);
            Assert.AreEqual(42f, tbl.ColumnStyles[2].Width);

            var carriedHeader = GetDescendants<Label>(inv).Single(l => l.Text == "POSSESSIONS");
            Assert.IsFalse(carriedHeader.UseMnemonic, "POSSESSIONS header should have UseMnemonic = false.");

            var txtSearch = GetDescendants<TextBox>(inv).Single(t => t.Name == "txtInventorySearch");
            var btnLocMenu = GetDescendants<Button>(inv).Single(b => b.Name == "btnLocationsMenu");
            Assert.IsTrue(txtSearch.Right <= btnLocMenu.Left, $"txtInventorySearch.Right ({txtSearch.Right}) should be <= btnLocationsMenu.Left ({btnLocMenu.Left}).");

            var btnSwap = GetDescendants<Button>(inv).Single(b => b.Text == "⇄ Swap Hands");
            int measuredSwapWidth = TextRenderer.MeasureText(btnSwap.Text, btnSwap.Font).Width;
            Assert.IsTrue(btnSwap.Width >= measuredSwapWidth, $"btnSwap.Width ({btnSwap.Width}) should be >= measured text width ({measuredSwapWidth}).");
        }

        [TestMethod]
        public void TabularLedgerPanel_NarrowModeAndMoneyInputAlignment() {
            var narrowLayout = TabularLedgerPanel.GetColumnLayout(500, isOverflow: false);
            Assert.IsTrue(narrowLayout.GameTimeWidth >= 78, $"In-Game width {narrowLayout.GameTimeWidth} should be >= 78.");
            Assert.IsTrue(narrowLayout.RealDateWidth >= 78, $"Real width {narrowLayout.RealDateWidth} should be >= 78.");
            Assert.IsTrue(narrowLayout.AmountWidth >= 62, $"Amount width {narrowLayout.AmountWidth} should be >= 62.");

            var session = CreateSession();
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session);
            host.Controls.Add(inv);
            host.Show();
            host.PerformLayout();

            var ledger = GetDescendants<TabularLedgerPanel>(inv).Single(l => l.Name == "inventoryLedgerGold");
            var txtDesc = GetDescendants<TextBox>(inv).Single(t => t.Name == "txtMoneyDesc");
            var txtAmt = GetDescendants<TextBox>(inv).Single(t => t.Name == "txtMoneyAmt");

            var ledgerLayout = ledger.GetColumnLayout();
            Assert.AreEqual(ledgerLayout.DescriptionLeft, txtDesc.Left, "txtMoneyDesc.Left should align with Description column.");
            Assert.AreEqual(ledgerLayout.AmountLeft, txtAmt.Left, "txtMoneyAmt.Left should align with Amount column.");
        }

        [TestMethod]
        public void InventoryTabControl_SubsectionHeaders_Use11ptBoldFont() {
            var session = CreateSession();
            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session);
            host.Controls.Add(inv);
            host.Show();

            var combatHeader = GetDescendants<Label>(inv).Single(l => l.Text == "COMBAT LOADOUT");
            var magicHeader = GetDescendants<Label>(inv).Single(l => l.Text == "MAGIC ITEM SLOTS");
            var slotlessHeader = GetDescendants<Label>(inv).Single(l => l.Text == "SLOTLESS (0)");

            foreach (var hdr in new[] { combatHeader, magicHeader, slotlessHeader }) {
                Assert.AreEqual(11f, hdr.Font.Size, 0.01f, $"{hdr.Text} should use 11pt font.");
                Assert.IsTrue(hdr.Font.Bold, $"{hdr.Text} should be bold.");
            }
        }

        [TestMethod]
        public void InventoryTabControl_TwoLineRows_ShowStatsDescriptionsWeightsAndDimZeroWeight() {
            var session = CreateSession();
            session.AddItem("on person", "longsword");
            session.AddItem("on person", "full plate");
            session.AddItem("on person", "heavy steel shield");
            session.AddItem("on person", "ring of protection +1");
            session.AddItem("on person", "tindertwig", 5);
            session.AddItem("on person", "bedroll");

            session.Equip("on person", EquipmentSlot.PrimaryHand, "longsword");
            session.Equip("on person", EquipmentSlot.Armor, "full plate");
            session.Equip("on person", EquipmentSlot.Shield, "heavy steel shield");
            session.Equip("on person", EquipmentSlot.Ring1, "ring of protection +1");
            session.Equip("on person", EquipmentSlot.Slotless, "bedroll");

            using var host = new Form { Size = new System.Drawing.Size(1280, 720) };
            var inv = new InventoryTabControl(session);
            host.Controls.Add(inv);
            host.Show();

            var allLabels = GetDescendants<Label>(inv).ToList();

            // Equipped Gear: weapon, armor, shield, worn ring, slotless bedroll
            Assert.IsTrue(allLabels.Any(l => l.Text.Contains("1d8 slashing, 19-20/x2")), "Equipped longsword should show damage/crit subtitle.");
            Assert.IsTrue(allLabels.Any(l => l.Text.Contains("+8 AC, Max Dex +1, ACP -6")), "Equipped full plate should show AC/Max Dex/ACP subtitle.");
            Assert.IsTrue(allLabels.Any(l => l.Text.Contains("+2 AC, ACP -2")), "Equipped heavy steel shield should show AC/ACP subtitle.");
            Assert.IsTrue(allLabels.Any(l => l.Text.Contains("+1 deflection bonus to AC")), "Equipped ring should show Item.Description.");
            Assert.IsTrue(allLabels.Any(l => l.Text.Contains("Bedding and thin blanket; doubles as emergency stretcher")), "Equipped slotless bedroll should show Item.Description.");

            // Equipped Gear weights
            Assert.IsTrue(allLabels.Any(l => l.Text == " • 4 lb"), "Equipped longsword should display 4 lb weight.");
            Assert.IsTrue(allLabels.Any(l => l.Text == " • 50 lb"), "Equipped full plate should display 50 lb weight.");
            Assert.IsTrue(allLabels.Any(l => l.Text == " • 5 lb"), "Equipped bedroll should display 5 lb weight.");

            // Possessions: tindertwig (0 lb) subtitle & dimmed weight
            Assert.IsTrue(allLabels.Any(l => l.Text.Contains("Lights torch as standard action; lights fires faster")), "Possessions item should show Item.Description.");

            var zeroWeightLabels = allLabels.Where(l => l.Text == " • 0 lb").ToList();
            Assert.IsTrue(zeroWeightLabels.Count >= 2, "Both equipped ring and carried tindertwig should display ' • 0 lb'.");
            var nonZeroWeightLabel = allLabels.First(l => l.Text == " • 4 lb");
            foreach (var zw in zeroWeightLabels) {
                Assert.IsTrue(
                    zw.ForeColor.GetBrightness() > nonZeroWeightLabel.ForeColor.GetBrightness() + 0.15f,
                    $"0 lb label color ({zw.ForeColor}) should be significantly dimmer (lighter against parchment) than >0 lb label color ({nonZeroWeightLabel.ForeColor}).");
            }
        }

        private static IEnumerable<T> GetDescendants<T>(Control root) where T : Control {
            foreach (Control child in root.Controls) {
                if (child is T match) {
                    yield return match;
                }
                foreach (var nested in GetDescendants<T>(child)) {
                    yield return nested;
                }
            }
        }
    }
}
