using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Subsystems;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using static PlayMore35.Global.FormUtils;
using static PlayMore35.Effects.Constants;
using PlayMore35.Effects;
using PlayMore35.Rules;
using PlayMore35.UI;
using PlayMore35.UI.Subsystems;

namespace PlayMore35 {
    public partial class MainForm : Form, ISubsystemUIHost {
        private bool loaded = false;

        private int locationWidthBuffer;

        private readonly SubsystemUIRegistry uiRegistry;
        private readonly Dictionary<string, TabPage> activeSubsystemTabs = new Dictionary<string, TabPage>(StringComparer.OrdinalIgnoreCase);

        private CharacterTabControl? characterTabControl;
        private InventoryTabControl? inventoryTabControl;

        private List<Label> slotBoxes;

        private Control dragging = null;
        private Size draggingFrom;
        private Dictionary<Control, ToolTip> toolTips = new Dictionary<Control, ToolTip>();

        private Dictionary<string, GroupBox> locationGroups = new Dictionary<string, GroupBox>();
        private Dictionary<string, ListBox> locationLists = new Dictionary<string, ListBox>();
        private Dictionary<string, CheckBox> locationWeights = new Dictionary<string, CheckBox>();
        private Dictionary<string, Button> addItemButtons = new Dictionary<string, Button>();
        private Control draggingItemFrom = null;
        private int numberDragging = 0;

        private AddItemDialog addItemDialog = new AddItemDialog();
        
        private ICharacterSession session;
        internal ICharacterSession Session => session;
        ICharacterSession ISubsystemUIHost.Session => session;

        public void RequestRecalculate() {
            session?.Recalculate();
        }

        public void RequestEffectsRefresh() {
            RefreshEffects();
        }

        public void RequestTimelineRefresh() {
            timelinePanel?.RefreshTimeline();
            RefreshLedgerGameTimes();
            RefreshActiveSubsystemTabs();
        }

        private void RefreshActiveSubsystemTabs() {
            foreach (var tab in activeSubsystemTabs.Values) {
                if (tab is ISubsystemTab refreshableTab) {
                    refreshableTab.RefreshTab();
                }
            }
        }

        private void RefreshLedgerGameTimes() {
            buildTabControl?.RefreshFromSession();
            DisplayGold(scrollToBottom: false);
            inventoryTabControl?.RefreshMoneyOnly();
        }

        private readonly string? initialCharacterPath;
        private string? lastCharacterDirectory;
        private readonly Func<string, DialogResult> promptSaveCharacter;

        public MainForm(
            ICharacterSession? session = null,
            SubsystemUIRegistry? uiRegistry = null,
            string? initialCharacterPath = null,
            Func<string, DialogResult>? promptSaveCharacter = null) {
            this.session = session;
            this.uiRegistry = uiRegistry ?? SubsystemUIRegistry.CreateDefault();
            this.initialCharacterPath = initialCharacterPath;
            this.promptSaveCharacter = promptSaveCharacter ?? (caption => MessageBox.Show("Save character first?", caption, MessageBoxButtons.YesNoCancel));
            InitializeComponent();
            Font = AppFonts.Default;
            menuStrip1.Font = AppFonts.Default;

            buildTabControl.CharacterStateChanged += BuildTabControl_CharacterStateChanged;

            ledgerGold.AlignInputControls(dtpTransactionDate, txtTransactionDesc, txtTransactionGp, btnAddTransaction);
            ledgerGold.ViewModel.EntriesChanged += (s, e) => {
                lblTotalGold.Text = ledgerGold.ViewModel.FormattedTotal;
            };
            if (this.session != null) {
                ledgerGold.ViewModel.BindSession(this.session, LedgerKind.Gold);
                buildTabControl.BindSession(this.session);
            }
            txtLocationName.Left = ledgerGold.Left - txtLocationName.Width - 12;
            btnAddLocation.Left = txtLocationName.Left;

            if (this.session != null) {
                MountCharacterTabControl();
                MountInventoryTabControl();
                UpdateSubsystemTabs();
                this.session.DeferRecalculation = (tabMain.SelectedTab == pagBuild);
            }
        }

        private void MountCharacterTabControl() {
            if (session == null) {
                return;
            }
            pagCharacter.SuspendLayout();
            try {
                if (characterTabControl != null) {
                    pagCharacter.Controls.Remove(characterTabControl);
                    characterTabControl.Dispose();
                }
                characterTabControl = new CharacterTabControl(session, RefreshEffects) {
                    Name = "characterTabControl",
                    Dock = DockStyle.Fill
                };
                pagCharacter.Controls.Add(characterTabControl);
                characterTabControl.BringToFront();
            } finally {
                pagCharacter.ResumeLayout(performLayout: true);
            }
        }

        private void MountInventoryTabControl() {
            if (session == null) {
                return;
            }
            pagInventory.SuspendLayout();
            try {
                if (inventoryTabControl != null) {
                    pagInventory.Controls.Remove(inventoryTabControl);
                    inventoryTabControl.Dispose();
                }
                inventoryTabControl = new InventoryTabControl(session, RefreshEffects) {
                    Name = "inventoryTabControl",
                    Dock = DockStyle.Fill
                };
                pagInventory.Controls.Add(inventoryTabControl);
                inventoryTabControl.BringToFront();
            } finally {
                pagInventory.ResumeLayout(performLayout: true);
            }
        }

        private void BuildTabControl_CharacterStateChanged(object? sender, EventArgs e) {
            if (session != null && !session.DeferRecalculation) {
                UpdateSubsystemTabs();
            }
        }

        private void BuildTab_Enter(object sender, EventArgs e) {
            if (session != null) {
                session.DeferRecalculation = true;
            }
            if (!loaded) {
                return;
            }

            buildTabControl.RefreshFromSession();
        }

        private void BuildTab_Leave(object? sender, EventArgs e) {
            if (session == null) {
                return;
            }
            session.DeferRecalculation = false;
            RefreshEffects();
        }

        public void RefreshEffects() {
            session.ForceHiddenFlagsOff();

            characterTabControl?.RefreshFromSession();
            inventoryTabControl?.RefreshFromSession();

            loaded = true;
            RefreshWeight();
            UpdateSubsystemTabs();
        }

        private void RefreshWeight() {
            foreach (var weight in locationWeights) {
                weight.Value.Text = $"Count weight ({session.WeightAtLocation(weight.Key)} lbs.)";
            }

            encumbrancePanel.UpdateLoad(session.GetCarryingCapacityStatus());
        }

        private void RemoveLocationGroup(string locationKey) {
            GroupBox locationGroup = locationGroups[locationKey];

            locationGroup.Controls.Remove(locationLists[locationKey]);
            locationLists.Remove(locationKey);

            locationGroup.Controls.Remove(locationWeights[locationKey]);
            locationWeights.Remove(locationKey);

            locationGroup.Controls.Remove(addItemButtons[locationKey]);
            addItemButtons.Remove(locationKey);

            pagInventory.Controls.Remove(locationGroup);
            locationGroups.Remove(locationKey);
        }

        private void InitializeInventory() {
            foreach (string locationKey in locationGroups.Keys.ToList()) {
                RemoveLocationGroup(locationKey);
            }

            int locationTop = grpSampleLocation.Top;
            int locationLeft = grpSampleLocation.Left;
            int locationBuffer = grpSampleLocation2.Left - grpSampleLocation.Right;
            locationWidthBuffer = grpSampleLocation.Width - lstSampleItems.Width;
            foreach (var location in session.Character.inventory) {
                GroupBox locationBox = AddLocationGroup(locationTop, locationLeft, location.Key, location.Value);
                locationLeft += locationBox.Width + locationBuffer;
            }
            DisplayGold();
            RefreshEquipment();
        }

        private static List<string> GetSelectedStrings(ListBox listBox) {
            List<string> selected = new List<string>(listBox.SelectedItems.Count);
            foreach (object item in listBox.SelectedItems) {
                selected.Add((string)item);
            }
            return selected;
        }

        private EventHandler AddItem(string locationName, InventoryLocation location) {
            return (object sender, EventArgs e) => {
                DialogResult result = addItemDialog.ShowDialog();
                if (result == DialogResult.Cancel) {
                    return;
                }

                if (addItemDialog.tabAddItem.SelectedTab == addItemDialog.pagWeapons) {
                    session.AddItem(locationName, new WeaponChoice {
                        Name = (string)addItemDialog.lstAddWeapon.SelectedItem,
                        SizeCategory = session.Catalog.GetRace(session.Character.race).SizeCategory,
                        MeleeProperties = GetSelectedStrings(addItemDialog.lstWeaponProperties)
                    });
                } else if (addItemDialog.tabAddItem.SelectedTab == addItemDialog.pagArmor) {
                    session.AddItem(locationName, new ArmorChoice {
                        Name = (string)addItemDialog.lstAddArmor.SelectedItem,
                        SizeCategory = session.Catalog.GetRace(session.Character.race).SizeCategory,
                        ArmorProperties = GetSelectedStrings(addItemDialog.lstArmorProperties)
                    });
                } else if (addItemDialog.tabAddItem.SelectedTab == addItemDialog.pagShields) {
                    session.AddItem(locationName, new ArmorChoice {
                        Name = (string)addItemDialog.lstAddShield.SelectedItem,
                        SizeCategory = session.Catalog.GetRace(session.Character.race).SizeCategory,
                        ArmorProperties = GetSelectedStrings(addItemDialog.lstShieldProperties),
                        IsShield = true
                    });
                } else if (addItemDialog.tabAddItem.SelectedTab == addItemDialog.pagItems) {
                    session.AddItem(locationName, (string)addItemDialog.lstAddItem.SelectedItem);
                }
                
                ListLocation(location, locationLists[locationName], locationGroups[locationName]);
                RefreshWeight();
            };
        }

        private EventHandler DeleteLocation(string locationName) {
            return (object sender, EventArgs e) => {
                session.RemoveLocation(locationName);
                RemoveLocationGroup(locationName);
            };
        }

        private EventHandler DeleteItemFrom(string locationName) {
            return (object sender, EventArgs e) => {
                ListBox locationList = locationLists[locationName];
                if (!(locationList.SelectedItem is ItemDrag selected)) {
                    return;
                }
                session.RemoveItem(locationName, selected.item);
                ListLocation(session.Character.inventory[locationName], locationList, locationGroups[locationName]);
            };
        }

        private GroupBox AddLocationGroup(int top, int left, string name, InventoryLocation location) {
            GroupBox locationBox = new GroupBox {
                Text = name,
                Top = top,
                Left = left,
                Width = 100,
                Height = 0,
                AutoSize = true,
                Cursor = grpSampleLocation.Cursor,
            };
            locationBox.MouseDown += new MouseEventHandler(Location_MouseDown);
            locationBox.MouseUp += new MouseEventHandler(Location_MouseUp);
            locationBox.MouseMove += new MouseEventHandler(Location_MouseMove);

            ToolStripMenuItem deleteLocation = new ToolStripMenuItem {
                Text = $"Delete location {name}"
            };
            deleteLocation.Click += DeleteLocation(name);
            locationBox.ContextMenuStrip = new ContextMenuStrip();
            locationBox.ContextMenuStrip.Items.Add(deleteLocation);

            CheckBox countWeight = new CheckBox() {
                Text = chkWeightCounts.Text,
                Location = chkWeightCounts.Location,
                Checked = location.weighs,
                AutoSize = true,
                Cursor = chkWeightCounts.Cursor,
            };
            countWeight.CheckedChanged += CountWeight_CheckedChanged(name);
            locationWeights[name] = countWeight;
            locationBox.Controls.Add(countWeight);

            ListBox locationList = new ListBox() {
                AllowDrop = true,
                AutoSize = true,
                Location = lstSampleItems.Location,
                Height = 1,
                Cursor = lstSampleItems.Cursor,
            };
            locationList.MouseMove += new MouseEventHandler(LocationItem_MouseMove);
            locationList.DragEnter += new DragEventHandler(Location_DragEnter);
            locationList.DragDrop += new DragEventHandler(Location_DragDrop);
            ToolStripMenuItem deleteItem = new ToolStripMenuItem {
                Text = "Remove item"
            };
            deleteItem.Click += DeleteItemFrom(name);
            locationList.ContextMenuStrip = new ContextMenuStrip();
            locationList.ContextMenuStrip.Items.Add(deleteItem);
            locationLists[name] = locationList;
            locationBox.Controls.Add(locationList);

            Button addItem = new Button() {
                Location = btnAddItem.Location,
                Size = btnAddItem.Size,
                Anchor = btnAddItem.Anchor,
                Text = btnAddItem.Text,
                Cursor = btnAddItem.Cursor,
            };
            addItem.Click += AddItem(name, location);
            addItemButtons[name] = addItem;
            locationBox.Controls.Add(addItem);

            ListLocation(location, locationList, locationBox);
            pagInventory.Controls.Add(locationBox);
            locationGroups[name] = locationBox;
            return locationBox;
        }

        private EventHandler CountWeight_CheckedChanged(string location) {
            return (object sender, EventArgs e) => {
                session.CountWeight(location, ((CheckBox)sender).Checked);
                RefreshEffects();
            };
        }

        private bool DraggingFromLocation() {
            if (!(draggingItemFrom is ListBox)) {
                return false;
            }
            return draggingItemFrom != lstSlotless;
        }

        // Begin dragging a location
        private void Location_MouseDown(object sender, MouseEventArgs e) {
            draggingFrom = new Size(e.Location);
            dragging = (Control)sender;
            ((Control)sender).BringToFront();
        }

        // Drag a location
        private void Location_MouseMove(object sender, MouseEventArgs e) {
            if (dragging == sender) {
                Point offset = e.Location - draggingFrom;
                ((Control)sender).Left += offset.X;
                ((Control)sender).Top += offset.Y;
            }
        }

        // Drop a location
        private void Location_MouseUp(object sender, MouseEventArgs e) {
            dragging = null;
        }

        private void BeginListItemDrag(ListBox list, Point location, int count) {
            int index = list.IndexFromPoint(location);
            if (index < 0) {
                return;
            }

            draggingItemFrom = list;
            numberDragging = count;
            list.DoDragDrop(list.Items[index], DragDropEffects.Move);
        }

        private void BeginControlItemDrag(Control source, ItemDrag payload) {
            draggingItemFrom = source;
            draggingItemFrom.DoDragDrop(payload, DragDropEffects.Move);
        }

        private static void HandleItemDragEnter(DragEventArgs e, Func<ItemDrag, bool> canAccept) {
            ItemDrag item = (ItemDrag)e.Data.GetData(typeof(ItemDrag));
            e.Effect = canAccept(item) ? DragDropEffects.Move : DragDropEffects.None;
        }

        private void CompleteItemDrop(Action applyDrop) {
            applyDrop();
            draggingItemFrom = null;
            RefreshInventory();
        }

        private void DropEquippedFromLocation(DragEventArgs e, Func<ItemDrag, bool> isValid, Action<ItemDrag, string> equip) {
            ItemDrag item = (ItemDrag)e.Data.GetData(typeof(ItemDrag));
            if (!isValid(item) || !DraggingFromLocation()) {
                return;
            }

            CompleteItemDrop(() => equip(item, draggingItemFrom.Parent.Text));
        }

        // Begin dragging an item from a location
        private void LocationItem_MouseMove(object sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) {
                return;
            }

            BeginListItemDrag((ListBox)sender, e.Location, (e.Button == MouseButtons.Right) ? 10 : 1);
        }

        // Drag an item into a location
        private void Location_DragEnter(object sender, DragEventArgs e) {
            e.Effect = DragDropEffects.Move;
        }

        // Drop an item into a location
        private void Location_DragDrop(object sender, DragEventArgs e) {
            ListBox targetList = (ListBox)sender;
            ItemDrag item = (ItemDrag)e.Data.GetData(typeof(ItemDrag));
            string to = targetList.Parent.Text;

            CompleteItemDrop(() => {
                if (draggingItemFrom is ListBox fromList) {
                    if (fromList == lstSlotless) {
                        session.Unequip((string)item.item, to);
                    } else {
                        session.MoveItem(fromList.Parent.Text, to, item.item, numberDragging);
                    }
                } else if (draggingItemFrom is Label fromSlot) {
                    if (fromSlot == txtPrimaryWeapon) {
                        session.Unequip(EquipmentSlot.PrimaryHand, to);
                    } else if (fromSlot == txtOffHandWeapon) {
                        session.Unequip(EquipmentSlot.OffHand, to);
                    } else if (fromSlot == txtArmor) {
                        session.Unequip(EquipmentSlot.Armor, to);
                    } else if (fromSlot == txtShield) {
                        session.Unequip(EquipmentSlot.Shield, to);
                    } else {
                        session.Unequip(EquipmentSlotExtensions.FromEquippedSlot(item.equippedSlot.Value), to);
                    }
                }
            });
        }

        // Begin dragging an equipped weapon
        private void Weapon_MouseDown(object sender, MouseEventArgs e) {
            BeginControlItemDrag((Control)sender, new ItemDrag {
                item = (sender == txtPrimaryWeapon)
                    ? session.Character.equipped.PrimaryHandWeapon
                    : session.Character.equipped.OffHandWeapon
            });
        }

        // Drag a weapon into a hand
        private void Weapon_DragEnter(object sender, DragEventArgs e) {
            HandleItemDragEnter(e, item => item.item is WeaponChoice);
        }

        // Drop a weapon into a hand
        private void Weapon_DragDrop(object sender, DragEventArgs e) {
            ItemDrag item = (ItemDrag)e.Data.GetData(typeof(ItemDrag));
            if (!(item.item is WeaponChoice weapon)) {
                return;
            }

            CompleteItemDrop(() => {
                if (
                    ((draggingItemFrom == txtPrimaryWeapon) && (sender == txtOffHandWeapon)) ||
                    ((draggingItemFrom == txtOffHandWeapon) && (sender == txtPrimaryWeapon))
                ) {
                    session.SwapWeapons();
                } else {
                    bool primary = sender == txtPrimaryWeapon;
                    session.Equip(draggingItemFrom.Parent.Text, primary ? EquipmentSlot.PrimaryHand : EquipmentSlot.OffHand, weapon);
                }
            });
        }

        // Begin dragging donned armor
        private void Armor_MouseDown(object sender, MouseEventArgs e) {
            BeginControlItemDrag((Control)sender, new ItemDrag { item = session.Character.equipped.DonnedArmor });
        }

        // Drag an armor into the armor box
        private void Armor_DragEnter(object sender, DragEventArgs e) {
            HandleItemDragEnter(e, item => item.item is ArmorChoice);
        }

        // Drop an armor into the armor box
        private void Armor_DragDrop(object sender, DragEventArgs e) {
            DropEquippedFromLocation(
                e,
                item => item.item is ArmorChoice,
                (item, from) => session.Equip(from, EquipmentSlot.Armor, (ArmorChoice)item.item)
            );
        }

        // Begin dragging equipped shield
        private void Shield_MouseDown(object sender, MouseEventArgs e) {
            BeginControlItemDrag((Control)sender, new ItemDrag { item = session.Character.equipped.OffHandShield });
        }

        // Drag a shield into the shield box
        private void Shield_DragEnter(object sender, DragEventArgs e) {
            HandleItemDragEnter(e, item => item.item is ArmorChoice armor && armor.IsShield);
        }

        // Drop a shield into the shield box
        private void Shield_DragDrop(object sender, DragEventArgs e) {
            DropEquippedFromLocation(
                e,
                item => item.item is ArmorChoice armor && armor.IsShield,
                (item, from) => session.Equip(from, EquipmentSlot.Shield, (ArmorChoice)item.item)
            );
        }

        // Begin dragging an item from a slot
        private void Slot_MouseDown(object sender, MouseEventArgs e) {
            Control source = (Control)sender;
            BeginControlItemDrag(source, new ItemDrag {
                item = source.Text, // is this cheating?
                equippedSlot = (Equipped.Slot)source.Tag
            });
        }

        // Drag an item into a slot
        private void Slot_DragEnter(object sender, DragEventArgs e) {
            Label targetBox = (Label)sender;
            ItemSlotKind? targetKind = EquipmentSlotExtensions.FromEquippedSlot((Equipped.Slot)targetBox.Tag).GetSlotKind();
            HandleItemDragEnter(e, item => targetKind != null && item.slotKind == targetKind.Value);
        }

        // Drop an item into a slot
        private void Slot_DragDrop(object sender, DragEventArgs e) {
            Equipped.Slot slot = (Equipped.Slot)((Label)sender).Tag;
            ItemSlotKind? targetKind = EquipmentSlotExtensions.FromEquippedSlot(slot).GetSlotKind();
            DropEquippedFromLocation(
                e,
                itemDrag => targetKind != null && itemDrag.slotKind == targetKind.Value,
                (itemDrag, from) => session.Equip(from, EquipmentSlotExtensions.FromEquippedSlot(slot), (string)itemDrag.item)
            );
        }

        // Begin dragging an item from slotless
        private void Slotless_MouseDown(object sender, MouseEventArgs e) {
            BeginListItemDrag((ListBox)sender, e.Location, 1);
        }

        // Drag an item into slotless
        private void Slotless_DragEnter(object sender, DragEventArgs e) {
            HandleItemDragEnter(e, item => (item.slotKind == ItemSlotKind.SLOTLESS) && (item.item is string));
        }

        // Drop an item into slotless
        private void Slotless_DragDrop(object sender, DragEventArgs e) {
            DropEquippedFromLocation(
                e,
                item => item.item is string,
                (item, from) => session.Equip(from, EquipmentSlot.Slotless, (string)item.item)
            );
        }

        private void RefreshInventory() {
            foreach (var location in session.Character.inventory) {
                ListLocation(location.Value, locationLists[location.Key], locationGroups[location.Key]);
            }
            RefreshEquipment();
        }

        private void DisplayGold(bool scrollToBottom = true) {
            ledgerGold.ViewModel.BindSession(session, LedgerKind.Gold);
            if (scrollToBottom) {
                ledgerGold.ScrollToBottom();
            }
        }

        private void AddTransaction_Click(object sender, EventArgs e) {
            HandleLedgerAdd(ledgerGold, dtpTransactionDate, txtTransactionDesc, txtTransactionGp);
        }

        private void HandleLedgerAdd(
            TabularLedgerPanel ledger,
            DateOverridePicker datePicker,
            TextBox descBox,
            TextBox amountBox
        ) {
            if (ledger.ViewModel.TryAddEntry(amountBox.Text, descBox.Text, datePicker.SelectedDate)) {
                amountBox.BackColor = SystemColors.Window;
                descBox.Text = "";
                amountBox.Text = "";
                datePicker.Reset();
                descBox.Focus();
                ledger.ScrollToBottom();
            } else {
                amountBox.BackColor = Color.Red;
            }
        }

        private static void HandleEnterKeySubmit(KeyEventArgs e, Button submitButton) {
            if (e.KeyCode == Keys.Enter) {
                e.SuppressKeyPress = true;
                e.Handled = true;
                submitButton.PerformClick();
            }
        }

        private void TransactionGp_KeyDown(object sender, KeyEventArgs e) {
            HandleEnterKeySubmit(e, btnAddTransaction);
        }

        private void AddLocation_Click(object sender, EventArgs e) {
            string newName = txtLocationName.Text;
            if (newName == "" || session.Character.inventory.ContainsKey(newName)) {
                txtLocationName.BackColor = Color.Red;
                return;
            }

            txtLocationName.BackColor = SystemColors.Window;
            txtLocationName.Text = "";
            session.AddLocation(newName);
            AddLocationGroup(this.Height / 2, this.Width / 2, newName, session.Character.inventory[newName]);
        }

        private void ListItems<T>(List<T> items, ListBox locationBox) {
            foreach (object item in items) {
                locationBox.Items.Add(new ItemDrag { item = item });
            }
        }

        private void ListItems(Dictionary<string, int> itemQuantities, ListBox locationBox) {
            foreach (var item in itemQuantities) {
                if (item.Value == 0) {
                    continue;
                }
                locationBox.Items.Add(new ItemDrag {
                    item = item.Key,
                    qty = item.Value,
                    slotKind = session.SlotForItem(item.Key)
                });
            }
        }

        private void ListLocation(InventoryLocation location, ListBox locationBox, GroupBox locationGroup) {
            locationBox.Items.Clear();
            ListItems(location.weapons, locationBox);
            ListItems(location.armor, locationBox);
            ListItems(location.shields, locationBox);
            ListItems(location.items, locationBox);
            locationGroup.ContextMenuStrip.Items[0].Visible = location.IsEmpty();
        }

        private void RefreshEquipment() {
            EquippedChoices equipped = session.Character.equipped;
            txtPrimaryWeapon.Text = equipped.PrimaryHandWeapon?.FullName() ?? "";
            txtOffHandWeapon.Text = equipped.OffHandWeapon?.FullName() ?? "";
            txtArmor.Text = equipped.DonnedArmor?.FullName() ?? "";
            txtShield.Text = equipped.OffHandShield?.FullName() ?? "";

            foreach (Label slotBox in slotBoxes) {
                if (equipped.SlottedItems.ContainsKey((Equipped.Slot)slotBox.Tag)) {
                    slotBox.Text = equipped.SlottedItems[(Equipped.Slot)slotBox.Tag];
                } else {
                    slotBox.Text = "";
                }
            }
            lstSlotless.Items.Clear();
            foreach (string itemName in session.Character.equipped.SlotlessItems) {
                lstSlotless.Items.Add(new ItemDrag { item = itemName });
            }
            // XXX: why in the world does this need to be one higher????
            if (lstSlotless.Items.Count > 2) {
                lstSlotless.Height = lstSlotless.ItemHeight * (lstSlotless.Items.Count + 1);
            }
            RefreshEffects();
            RefreshWeight();
        }
        
        private void TabSwitch(object sender, TabControlEventArgs e) {
            session.Recalculate();
            RefreshEffects();
        }

        private void MainForm_Load(object sender, EventArgs e) {
            DisposeAndClearSubsystemTabs();

            bool hasInitialFile = !string.IsNullOrEmpty(initialCharacterPath) && File.Exists(initialCharacterPath);
            bool isNewCharacterStartup = (session == null) && !hasInitialFile;

            if (session == null) {
                session = new CharacterSession(new Character(), new GameRulesCatalog());
                buildTabControl.BindSession(session);
                ledgerGold.ViewModel.BindSession(session, LedgerKind.Gold);
                UpdateSubsystemTabs();
                session.DeferRecalculation = (tabMain.SelectedTab == pagBuild);
            }

            if (characterTabControl == null) {
                MountCharacterTabControl();
            }
            if (inventoryTabControl == null) {
                MountInventoryTabControl();
            }
            timelinePanel.Initialize(session, RefreshEffects, RefreshLedgerGameTimes, RefreshActiveSubsystemTabs);

            (Label Box, Equipped.Slot Slot)[] slotMappings = {
                (txtHead, Equipped.Slot.HEAD),
                (txtFace, Equipped.Slot.FACE),
                (txtNeck, Equipped.Slot.NECK),
                (txtTorso, Equipped.Slot.TORSO),
                (txtBody, Equipped.Slot.BODY),
                (txtWaist, Equipped.Slot.WAIST),
                (txtShoulders, Equipped.Slot.SHOULDERS),
                (txtArms, Equipped.Slot.ARMS),
                (txtHands, Equipped.Slot.HANDS),
                (txtRing1, Equipped.Slot.RING1),
                (txtRing2, Equipped.Slot.RING2),
                (txtFeet, Equipped.Slot.FEET),
            };
            slotBoxes = new List<Label>(slotMappings.Length);
            foreach (var (box, slot) in slotMappings) {
                box.Tag = slot;
                slotBoxes.Add(box);
            }

            RefreshEffects();

            session.Catalog.Weapons.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstAddWeapon.Items.Add(x));
            session.Catalog.WeaponProperties.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstWeaponProperties.Items.Add(x));
            session.Catalog.Armors.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstAddArmor.Items.Add(x));
            session.Catalog.Shields.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstAddShield.Items.Add(x));
            session.Catalog.ArmorProperties.Keys.OrderBy(x => x).ToList().ForEach(x => {
                addItemDialog.lstArmorProperties.Items.Add(x);
                addItemDialog.lstShieldProperties.Items.Add(x);
            });
            session.Catalog.Items.Keys.OrderBy(x => x).ToList().ForEach(x => addItemDialog.lstAddItem.Items.Add(x));

            if (hasInitialFile) {
                string pathToLoad = initialCharacterPath!;
                BeginInvoke(new Action(() => LoadCharacter(pathToLoad)));
            } else if (isNewCharacterStartup) {
                tabMain.SelectedTab = pagBuild;
                session.DeferRecalculation = true;
            }
        }

        private void DisposeAndClearSubsystemTabs() {
            foreach (var kvp in activeSubsystemTabs.ToList()) {
                tabMain.TabPages.Remove(kvp.Value);
                kvp.Value.Dispose();
                activeSubsystemTabs.Remove(kvp.Key);
            }
        }

        private void UpdateSubsystemTabs() {
            if (session == null) return;

            const int SUBSYSTEMS_INDEX = 1;
            var providers = uiRegistry.GetAll();

            foreach (var ui in providers) {
                bool active = ui.IsActive(session);
                bool hasTab = activeSubsystemTabs.TryGetValue(ui.SubsystemId, out var existingTab);

                if (active && !hasTab) {
                    var tab = ui.CreateDedicatedTab(this);
                    if (tab != null) {
                        tab.Font = AppFonts.Default;
                        int insertIndex = Math.Min(SUBSYSTEMS_INDEX, tabMain.TabPages.Count);
                        tabMain.TabPages.Insert(insertIndex, tab);
                        activeSubsystemTabs[ui.SubsystemId] = tab;
                    }
                } else if (!active && hasTab && existingTab != null) {
                    tabMain.TabPages.Remove(existingTab);
                    existingTab.Dispose();
                    activeSubsystemTabs.Remove(ui.SubsystemId);
                } else if (active && hasTab && existingTab is ISubsystemTab refreshableTab) {
                    refreshableTab.RefreshTab();
                }
            }
        }

        private void ActivateCharacterSession(Character character, TabPage targetTab) {
            DisposeAndClearSubsystemTabs();
            session = new CharacterSession(character, session?.Catalog ?? new GameRulesCatalog());
            MountCharacterTabControl();
            MountInventoryTabControl();
            buildTabControl.BindSession(session);
            ledgerGold.ViewModel.BindSession(session, LedgerKind.Gold);
            UpdateSubsystemTabs();
            InitializeInventory();
            timelinePanel.Initialize(session, RefreshEffects, RefreshLedgerGameTimes, RefreshActiveSubsystemTabs);
            RefreshEffects();
            tabMain.SelectedTab = targetTab;
            session.DeferRecalculation = (tabMain.SelectedTab == pagBuild);
        }

        private bool ConfirmSaveCurrentCharacter(string caption) {
            if (!loaded) {
                return true;
            }
            DialogResult r = promptSaveCharacter(caption);
            switch (r) {
                case DialogResult.Yes:
                    return SaveCharacter();
                case DialogResult.No:
                    return true;
                default:
                    return false;
            }
        }

        private void NewCharacter() {
            ActivateCharacterSession(new Character(), pagBuild);
        }

        private void NewCharacter_Click(object sender, EventArgs e) {
            if (!ConfirmSaveCurrentCharacter("New Character")) {
                return;
            }
            NewCharacter();
        }

        public bool LoadCharacter(string filePath) {
            lastCharacterDirectory = Path.GetDirectoryName(Path.GetFullPath(filePath));
            using (StreamReader reader = new StreamReader(filePath)) {
                Character loadedCharacter = new Character(JObject.Parse(reader.ReadToEnd()));
                ActivateCharacterSession(loadedCharacter, pagCharacter);
            }
            return true;
        }

        private bool LoadCharacter() {
            using (OpenFileDialog dialog = new OpenFileDialog()) {
                dialog.Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*";
                dialog.InitialDirectory = !string.IsNullOrEmpty(lastCharacterDirectory) && Directory.Exists(lastCharacterDirectory)
                    ? lastCharacterDirectory
                    : AppDomain.CurrentDomain.BaseDirectory;
                if (dialog.ShowDialog() != DialogResult.OK) {
                    return false;
                }
                return LoadCharacter(dialog.FileName);
            }
        }

        private void LoadCharacter_Click(object sender, EventArgs e) {
            if (!ConfirmSaveCurrentCharacter("Load Character")) {
                return;
            }
            LoadCharacter();
        }

        private bool SaveCharacter() {
            SaveFileDialog saveCharacter = new SaveFileDialog {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                FilterIndex = 1,
                InitialDirectory = !string.IsNullOrEmpty(lastCharacterDirectory) && Directory.Exists(lastCharacterDirectory)
                    ? lastCharacterDirectory
                    : AppDomain.CurrentDomain.BaseDirectory
            };
            if (saveCharacter.ShowDialog() == DialogResult.OK) {
                lastCharacterDirectory = Path.GetDirectoryName(saveCharacter.FileName);
                session?.FlushRecalculation();
                File.WriteAllText(saveCharacter.FileName, session.Character.ToJson().ToString());
                return true;
            }
            return false;
        }

        private void SaveCharacter_Click(object sender, EventArgs e) {
            SaveCharacter();
        }

        private void ConfigureAttackRoutines_Click(object sender, EventArgs e) {
            using (var dialog = new ConfigureAttackRoutinesDialog(session.Character.RoutinePreferences)) {
                if (dialog.ShowDialog(this) == DialogResult.OK) {
                    RefreshEffects();
                }
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e) {
            if (!ConfirmSaveCurrentCharacter("Exiting")) {
                e.Cancel = true;
            }
        }

        class ItemDrag {
            public ItemSlotKind slotKind = ItemSlotKind.SLOTLESS;
            public Equipped.Slot? equippedSlot;
            public object item;
            public int qty = 1;

            public override string ToString() {
                return qty == 1 ? item.ToString() : $"{item} x {qty}";
            }
        }
    }
}
