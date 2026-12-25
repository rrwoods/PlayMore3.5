using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Items;

namespace PlayMore35.UI {
    /// <summary>
    /// Three-column warm-parchment Inventory tab control:
    /// Column 0: EQUIPPED GEAR (Combat Loadout, Worn Magic Slots, Slotless)
    /// Column 1: CARRIED &amp; STORED (Locations, Add Item, Carried items)
    /// Column 2: LOAD (EncumbrancePanel + per-location breakdown) &amp; MONEY (Total Money + TabularLedgerPanel)
    /// </summary>
    public class InventoryTabControl : UserControl {
        private static readonly (EquipmentSlot Slot, string Label)[] CombatSlots = {
            (EquipmentSlot.PrimaryHand, "Primary Hand"),
            (EquipmentSlot.OffHand, "Off-Hand"),
            (EquipmentSlot.Armor, "Armor"),
            (EquipmentSlot.Shield, "Shield")
        };

        private static readonly (EquipmentSlot Slot, string Label)[] WornSlots = {
            (EquipmentSlot.Head, "Head"),
            (EquipmentSlot.Face, "Face"),
            (EquipmentSlot.Neck, "Neck"),
            (EquipmentSlot.Torso, "Torso"),
            (EquipmentSlot.Body, "Body"),
            (EquipmentSlot.Waist, "Waist"),
            (EquipmentSlot.Shoulders, "Shoulders"),
            (EquipmentSlot.Arms, "Arms"),
            (EquipmentSlot.Hands, "Hands"),
            (EquipmentSlot.Ring1, "Ring 1"),
            (EquipmentSlot.Ring2, "Ring 2"),
            (EquipmentSlot.Feet, "Feet")
        };

        private readonly ICharacterSession _session;
        private readonly Action? _refreshEffects;
        private readonly Func<AddItemDialog, DialogResult> _showAddItemDialog;
        private readonly Func<string, string, string, string?> _promptText;

        private readonly Panel _colEquippedBody;
        private readonly Panel _colCarriedBody;
        private readonly Panel _colLoadBody;
        private readonly Panel _colMoneyBody;

        private readonly FlowLayoutPanel _locationPills;
        private readonly CheckBox _chkCountsWeight;
        private readonly Label _lblLocationWeight;
        private readonly TextBox _txtSearch;
        private readonly Button _btnLocMenu;
        private readonly Panel _itemsHost;
        private bool _updatingLocationMeta;
        private string _searchQuery = "";

        private readonly EncumbrancePanel _encumbrancePanel;
        private readonly Panel _loadSummaryPanel;

        private readonly Label _lblTotalMoney;
        private readonly TabularLedgerPanel _ledgerGold;
        private readonly DateOverridePicker _dtpMoneyDate;
        private readonly TextBox _txtMoneyDesc;
        private readonly TextBox _txtMoneyAmt;

        private string _activeLocation = "on person";
        private int _lastEqWidth;
        private int _lastItemsWidth;

        public InventoryTabControl(
            ICharacterSession session,
            Action? refreshEffects = null,
            Func<AddItemDialog, DialogResult>? showAddItemDialog = null,
            Func<string, string, string, string?>? promptText = null) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _refreshEffects = refreshEffects;
            _showAddItemDialog = showAddItemDialog ?? (dlg => dlg.ShowDialog(FindForm()));
            _promptText = promptText ?? ShowPromptDialog;

            SuspendLayout();
            Dock = DockStyle.Fill;
            BackColor = BuildTabPalette.BgTint;
            Font = AppFonts.Default;
            Padding = new Padding(8);

            var columns = new TableLayoutPanel {
                Name = "tblInventoryColumns",
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = BuildTabPalette.BgTint,
                Margin = Padding.Empty
            };
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27f));
            columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var eqCard = CreateColumnCard("EQUIPPED GEAR", BuildTabPalette.Crimson, hasRightGap: true, out _colEquippedBody);
            var carriedCard = CreateColumnCard("CARRIED & STORED", BuildTabPalette.Brass, hasRightGap: true, out _colCarriedBody);

            var rightStack = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                BackColor = BuildTabPalette.BgTint
            };
            rightStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rightStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 252f));
            rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var loadCard = CreateColumnCard("LOAD", BuildTabPalette.Forest, hasRightGap: false, out _colLoadBody);
            loadCard.Margin = new Padding(0, 0, 0, 8);
            var moneyCard = CreateColumnCard("MONEY", BuildTabPalette.Brass, hasRightGap: false, out _colMoneyBody);

            rightStack.Controls.Add(loadCard, 0, 0);
            rightStack.Controls.Add(moneyCard, 0, 1);

            columns.Controls.Add(eqCard, 0, 0);
            columns.Controls.Add(carriedCard, 1, 0);
            columns.Controls.Add(rightStack, 2, 0);
            Controls.Add(columns);

            _colEquippedBody.SizeChanged += (_, _) => {
                int w = _colEquippedBody.ClientSize.Width;
                if (IsHandleCreated && w > 0 && w != _lastEqWidth) {
                    _lastEqWidth = w;
                    RenderEquippedColumn();
                }
            };

            _locationPills = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                WrapContents = true,
                BackColor = BuildTabPalette.BgCanvas,
                Padding = new Padding(0, 0, 0, 4)
            };

            var locMetaBar = new Panel {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = BuildTabPalette.BgTint,
                Padding = new Padding(6, 2, 6, 2)
            };
            _chkCountsWeight = new CheckBox {
                Name = "chkCountsWeight",
                Text = "Counts toward load",
                AutoSize = true,
                Location = new Point(6, 4),
                ForeColor = BuildTabPalette.Ink
            };
            _chkCountsWeight.CheckedChanged += (_, _) => {
                if (_updatingLocationMeta) {
                    return;
                }
                _session.CountWeight(_activeLocation, _chkCountsWeight.Checked);
                NotifyMutated();
            };
            _lblLocationWeight = new Label {
                Name = "lblLocationWeight",
                AutoSize = true,
                Dock = DockStyle.Right,
                TextAlign = ContentAlignment.MiddleRight,
                Font = AppFonts.Scala(8.75f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Brass
            };
            locMetaBar.Controls.Add(_chkCountsWeight);
            locMetaBar.Controls.Add(_lblLocationWeight);

            var actionBar = new Panel {
                Dock = DockStyle.Top,
                Height = 34,
                BackColor = BuildTabPalette.BgCanvas,
                Padding = new Padding(0, 4, 0, 4)
            };
            var btnAddCatalog = new Button {
                Text = "+ Add Item...",
                Location = new Point(0, 4),
                Size = new Size(112, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = BuildTabPalette.Forest,
                ForeColor = Color.White,
                Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAddCatalog.FlatAppearance.BorderSize = 0;
            btnAddCatalog.Click += (_, _) => OnAddItemClicked();
            actionBar.Controls.Add(btnAddCatalog);

            _txtSearch = new TextBox {
                Name = "txtInventorySearch",
                Location = new Point(118, 5),
                Width = actionBar.Width - 216,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = BuildTabPalette.BgInput
            };
            _txtSearch.TextChanged += (_, _) => {
                _searchQuery = _txtSearch.Text.Trim();
                RenderCarriedItems();
            };
            actionBar.Controls.Add(_txtSearch);

            _btnLocMenu = new Button {
                Name = "btnLocationsMenu",
                Text = "Locations ▾",
                Location = new Point(actionBar.Width - 92, 4),
                Size = new Size(92, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = BuildTabPalette.Steel,
                ForeColor = Color.White,
                Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnLocMenu.FlatAppearance.BorderSize = 0;
            _btnLocMenu.Click += (_, _) => {
                UpdateLocationsMenu();
                _btnLocMenu.ContextMenuStrip?.Show(_btnLocMenu, new Point(0, _btnLocMenu.Height));
            };
            actionBar.Controls.Add(_btnLocMenu);

            _itemsHost = new Panel {
                Name = "itemsHost",
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = BuildTabPalette.BgCanvas
            };
            _itemsHost.SizeChanged += (_, _) => {
                int w = _itemsHost.ClientSize.Width;
                if (IsHandleCreated && w > 0 && w != _lastItemsWidth) {
                    _lastItemsWidth = w;
                    RenderCarriedItems();
                }
            };

            _colCarriedBody.Controls.Add(_itemsHost);
            _colCarriedBody.Controls.Add(actionBar);
            _colCarriedBody.Controls.Add(locMetaBar);
            _colCarriedBody.Controls.Add(_locationPills);

            _encumbrancePanel = new EncumbrancePanel {
                Name = "inventoryEncumbrancePanel",
                Dock = DockStyle.Top
            };
            _loadSummaryPanel = new Panel {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = BuildTabPalette.BgCanvas,
                Padding = new Padding(6, 4, 6, 4)
            };
            _colLoadBody.Controls.Add(_loadSummaryPanel);
            _colLoadBody.Controls.Add(_encumbrancePanel);

            var totalBar = new Panel {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = BuildTabPalette.AmberBg,
                Padding = new Padding(6, 3, 6, 3)
            };
            _lblTotalMoney = new Label {
                Text = "Total Money: 0.0 gp",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = AppFonts.Scala(9.75f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Brass
            };
            totalBar.Controls.Add(_lblTotalMoney);

            _ledgerGold = new TabularLedgerPanel {
                Name = "inventoryLedgerGold",
                Dock = DockStyle.Fill
            };
            _ledgerGold.ViewModel.EntriesChanged += (_, _) => UpdateTotalMoneyLabel();

            _dtpMoneyDate = new DateOverridePicker {
                Name = "dtpMoneyDate",
                Dock = DockStyle.Left
            };
            _txtMoneyDesc = new TextBox {
                Name = "txtMoneyDesc",
                Dock = DockStyle.Fill,
                BackColor = BuildTabPalette.BgInput
            };
            _txtMoneyAmt = new TextBox {
                Name = "txtMoneyAmt",
                Dock = DockStyle.Fill,
                BackColor = BuildTabPalette.BgInput
            };
            var btnMoneyAdd = new Button {
                Name = "btnMoneyAdd",
                Text = "Add",
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = BuildTabPalette.Brass,
                ForeColor = Color.White,
                Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnMoneyAdd.FlatAppearance.BorderSize = 0;
            btnMoneyAdd.Click += (_, _) => OnAddGoldClicked();

            var inputBar = new TableLayoutPanel {
                Dock = DockStyle.Bottom,
                Height = 56,
                ColumnCount = 3,
                RowCount = 2,
                BackColor = BuildTabPalette.BgTint,
                Padding = new Padding(2)
            };
            inputBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            inputBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62f));
            inputBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48f));
            inputBar.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            inputBar.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));

            inputBar.Controls.Add(_dtpMoneyDate, 0, 0);
            inputBar.SetColumnSpan(_dtpMoneyDate, 3);
            inputBar.Controls.Add(_txtMoneyDesc, 0, 1);
            inputBar.Controls.Add(_txtMoneyAmt, 1, 1);
            inputBar.Controls.Add(btnMoneyAdd, 2, 1);

            _colMoneyBody.Controls.Add(_ledgerGold);
            _colMoneyBody.Controls.Add(inputBar);
            _colMoneyBody.Controls.Add(totalBar);

            ResumeLayout(performLayout: true);
            RefreshFromSession();
        }

        public void RefreshFromSession() {
            EnsureValidActiveLocation();
            RenderEquippedColumn();
            RenderLocationPills();
            RenderCarriedItems();
            RenderLoadColumn();
            RefreshMoneyOnly();
        }

        public void RefreshMoneyOnly() {
            _ledgerGold.ViewModel.BindSession(_session, LedgerKind.Gold);
            UpdateTotalMoneyLabel();
        }

        private void UpdateTotalMoneyLabel() {
            _lblTotalMoney.Text = $"Total Money: {_session.Character.TotalGold():N1} gp";
        }

        private void OnAddGoldClicked() {
            if (_ledgerGold.ViewModel.TryAddEntry(_txtMoneyAmt.Text, _txtMoneyDesc.Text, _dtpMoneyDate.SelectedDate)) {
                _txtMoneyAmt.BackColor = BuildTabPalette.BgInput;
                _txtMoneyDesc.Text = "";
                _txtMoneyAmt.Text = "";
                _dtpMoneyDate.Reset();
                _ledgerGold.ScrollToBottom();
                UpdateTotalMoneyLabel();
            } else {
                _txtMoneyAmt.BackColor = Color.MistyRose;
            }
        }

        private void RenderLoadColumn() {
            _encumbrancePanel.UpdateLoad(_session.GetCarryingCapacityStatus());

            _loadSummaryPanel.SuspendLayout();
            _loadSummaryPanel.AutoScrollPosition = Point.Empty;
            _loadSummaryPanel.AutoScroll = false;
            _loadSummaryPanel.Controls.Clear();

            int ly = 4;
            _loadSummaryPanel.Controls.Add(new Label {
                Text = $"Equipped Gear: {_session.EquippedWeight:0.#} lbs",
                Location = new Point(4, ly),
                AutoSize = true,
                Font = AppFonts.Scala(8f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Crimson
            });
            ly += 19;

            foreach (var kvp in _session.Character.inventory) {
                string locName = kvp.Key;
                InventoryLocation loc = kvp.Value;
                decimal wt = _session.WeightAtLocation(locName);
                _loadSummaryPanel.Controls.Add(new Label {
                    Text = $"{locName}: {wt:0.#} lbs" + (loc.weighs ? "" : " (excluded)"),
                    Location = new Point(4, ly),
                    AutoSize = true,
                    Font = AppFonts.Scala(8f),
                    ForeColor = loc.weighs ? BuildTabPalette.Ink : BuildTabPalette.InkFaint
                });
                ly += 19;
            }

            _loadSummaryPanel.AutoScroll = true;
            _loadSummaryPanel.ResumeLayout(true);
        }

        private void EnsureValidActiveLocation() {
            var inv = _session.Character.inventory;
            if (!inv.ContainsKey(_activeLocation)) {
                _activeLocation = inv.ContainsKey("on person")
                    ? "on person"
                    : (inv.Keys.FirstOrDefault() ?? "on person");
            }
        }

        private void NotifyMutated() {
            RefreshFromSession();
            _refreshEffects?.Invoke();
        }

        private void OnAddItemClicked() {
            using var dlg = CreatePopulatedAddItemDialog();
            if (_showAddItemDialog(dlg) != DialogResult.OK) {
                return;
            }

            int sizeCategory = _session.Catalog.TryGetRace(_session.Character.race, out var race)
                ? race.SizeCategory
                : 0;

            TabPage? selectedTab = dlg.tabAddItem.SelectedTab
                ?? (dlg.tabAddItem.SelectedIndex >= 0 ? dlg.tabAddItem.TabPages[dlg.tabAddItem.SelectedIndex] : null);

            if (selectedTab == dlg.pagWeapons && dlg.lstAddWeapon.SelectedItem is string weaponName) {
                _session.AddItem(_activeLocation, new WeaponChoice {
                    Name = weaponName,
                    SizeCategory = sizeCategory,
                    MeleeProperties = dlg.lstWeaponProperties.SelectedItems.Cast<string>().ToList()
                });
                NotifyMutated();
            } else if (selectedTab == dlg.pagArmor && dlg.lstAddArmor.SelectedItem is string armorName) {
                _session.AddItem(_activeLocation, new ArmorChoice {
                    Name = armorName,
                    SizeCategory = sizeCategory,
                    ArmorProperties = dlg.lstArmorProperties.SelectedItems.Cast<string>().ToList()
                });
                NotifyMutated();
            } else if (selectedTab == dlg.pagShields && dlg.lstAddShield.SelectedItem is string shieldName) {
                _session.AddItem(_activeLocation, new ArmorChoice {
                    Name = shieldName,
                    SizeCategory = sizeCategory,
                    ArmorProperties = dlg.lstShieldProperties.SelectedItems.Cast<string>().ToList(),
                    IsShield = true
                });
                NotifyMutated();
            } else if (selectedTab == dlg.pagItems && dlg.lstAddItem.SelectedItem is string itemName) {
                _session.AddItem(_activeLocation, itemName);
                NotifyMutated();
            }
        }

        private AddItemDialog CreatePopulatedAddItemDialog() {
            var dlg = new AddItemDialog();
            dlg.tabAddItem.CreateControl();
            dlg.tabAddItem.SelectedIndex = 0;
            foreach (string w in _session.Catalog.Weapons.Keys.OrderBy(x => x)) {
                dlg.lstAddWeapon.Items.Add(w);
            }
            foreach (string wp in _session.Catalog.WeaponProperties.Keys.OrderBy(x => x)) {
                dlg.lstWeaponProperties.Items.Add(wp);
            }
            foreach (string a in _session.Catalog.Armors.Keys.OrderBy(x => x)) {
                dlg.lstAddArmor.Items.Add(a);
            }
            foreach (string s in _session.Catalog.Shields.Keys.OrderBy(x => x)) {
                dlg.lstAddShield.Items.Add(s);
            }
            foreach (string ap in _session.Catalog.ArmorProperties.Keys.OrderBy(x => x)) {
                dlg.lstArmorProperties.Items.Add(ap);
                dlg.lstShieldProperties.Items.Add(ap);
            }
            foreach (string item in _session.Catalog.Items.Keys.OrderBy(x => x)) {
                dlg.lstAddItem.Items.Add(item);
            }
            return dlg;
        }

        private void RenderLocationPills() {
            _locationPills.SuspendLayout();
            _locationPills.Controls.Clear();

            foreach (var kvp in _session.Character.inventory) {
                string locName = kvp.Key;
                InventoryLocation loc = kvp.Value;
                int count = loc.weapons.Count + loc.armor.Count + loc.shields.Count + loc.items.Values.Count(v => v > 0);
                bool active = locName == _activeLocation;

                var pill = new Button {
                    Text = $"{locName} ({count})",
                    AutoSize = true,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = active ? BuildTabPalette.Brass : BuildTabPalette.BgTint,
                    ForeColor = active ? Color.White : BuildTabPalette.Ink,
                    Font = AppFonts.Scala(8.5f, active ? FontStyle.Bold : FontStyle.Regular),
                    Margin = new Padding(0, 0, 4, 4),
                    Padding = new Padding(6, 2, 6, 2),
                    Cursor = Cursors.Hand
                };
                pill.FlatAppearance.BorderColor = active ? BuildTabPalette.Brass : BuildTabPalette.RuleStrong;
                pill.Click += (_, _) => {
                    _activeLocation = locName;
                    RefreshFromSession();
                };
                _locationPills.Controls.Add(pill);
            }

            _locationPills.ResumeLayout(true);

            _updatingLocationMeta = true;
            try {
                bool weighs = _session.Character.inventory.TryGetValue(_activeLocation, out var activeLoc)
                    ? activeLoc.weighs
                    : true;
                _chkCountsWeight.Checked = weighs;
                _lblLocationWeight.Text = $"{_session.WeightAtLocation(_activeLocation):0.#} lbs";
            } finally {
                _updatingLocationMeta = false;
            }
            UpdateLocationsMenu();
        }

        private void UpdateLocationsMenu() {
            var menu = new ContextMenuStrip();
            menu.Items.Add("+ New Location...", null, (_, _) => {
                string? name = _promptText("New Location", "Location name:", "");
                string trimmed = name?.Trim() ?? "";
                if (!string.IsNullOrEmpty(trimmed) && !_session.Character.inventory.ContainsKey(trimmed)) {
                    _session.AddLocation(trimmed);
                    _activeLocation = trimmed;
                    NotifyMutated();
                }
            });
            menu.Items.Add($"Rename \"{_activeLocation}\"...", null, (_, _) => {
                string? renamed = _promptText("Rename Location", "New name:", _activeLocation);
                string trimmed = renamed?.Trim() ?? "";
                if (!string.IsNullOrEmpty(trimmed)
                    && !string.Equals(trimmed, _activeLocation, StringComparison.Ordinal)
                    && !_session.Character.inventory.ContainsKey(trimmed)) {
                    _session.RenameInventoryLocation(_activeLocation, trimmed);
                    _activeLocation = trimmed;
                    NotifyMutated();
                }
            });
            var del = menu.Items.Add($"Delete \"{_activeLocation}\"", null, (_, _) => {
                _session.RemoveLocation(_activeLocation);
                EnsureValidActiveLocation();
                NotifyMutated();
            });
            del.Enabled = IsActiveLocationEmpty() && _session.Character.inventory.Count > 1;
            _btnLocMenu.ContextMenuStrip = menu;
        }

        private bool IsActiveLocationEmpty() {
            if (!_session.Character.inventory.TryGetValue(_activeLocation, out var loc)) {
                return true;
            }
            return loc.IsEmpty();
        }

        private string? ShowPromptDialog(string title, string label, string initialValue) {
            using var form = new Form {
                Text = title,
                Size = new Size(340, 140),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = BuildTabPalette.BgTint,
                Font = AppFonts.Default
            };
            var lbl = new Label { Text = label, Location = new Point(12, 12), AutoSize = true };
            var txt = new TextBox { Text = initialValue, Location = new Point(12, 34), Width = 300 };
            var ok = new Button { Text = "OK", Location = new Point(156, 66), Size = new Size(75, 26), DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Cancel", Location = new Point(237, 66), Size = new Size(75, 26), DialogResult = DialogResult.Cancel };
            form.Controls.AddRange(new Control[] { lbl, txt, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            return form.ShowDialog(FindForm()) == DialogResult.OK ? txt.Text : null;
        }

        private void RenderCarriedItems() {
            _itemsHost.SuspendLayout();
            _itemsHost.AutoScrollPosition = Point.Empty;
            _itemsHost.AutoScroll = false;
            _itemsHost.Controls.Clear();

            if (!_session.Character.inventory.TryGetValue(_activeLocation, out InventoryLocation? loc)) {
                _itemsHost.AutoScroll = true;
                _itemsHost.ResumeLayout(true);
                return;
            }

            int y = 4;
            foreach (WeaponChoice weapon in loc.weapons.ToList()) {
                string fullName = weapon.FullName();
                if (!MatchesSearch(fullName)) continue;
                decimal wt = DynamicState.WeaponFromChoice(weapon, _session.Catalog)?.Weight ?? 0m;
                IReadOnlyList<EquipmentSlot> slots = InventoryLoadout.IsEffectivelyTwoHanded(_session.Character.race, _session.Catalog, weapon)
                    ? new[] { EquipmentSlot.PrimaryHand }
                    : new[] { EquipmentSlot.PrimaryHand, EquipmentSlot.OffHand };
                y = AddCarriedItemRow(fullName, 1, wt, weapon, slots, y);
            }
            foreach (ArmorChoice armor in loc.armor.ToList()) {
                string fullName = armor.FullName();
                if (!MatchesSearch(fullName)) continue;
                decimal wt = DynamicState.ArmorFromChoice(armor, _session.Catalog)?.Weight ?? 0m;
                y = AddCarriedItemRow(fullName, 1, wt, armor, new[] { EquipmentSlot.Armor }, y);
            }
            foreach (ArmorChoice shield in loc.shields.ToList()) {
                string fullName = shield.FullName();
                if (!MatchesSearch(fullName)) continue;
                decimal wt = DynamicState.ShieldFromChoice(shield, _session.Catalog)?.Weight ?? 0m;
                y = AddCarriedItemRow(fullName, 1, wt, shield, new[] { EquipmentSlot.Shield }, y);
            }
            foreach (var kvp in loc.items.ToList()) {
                if (kvp.Value <= 0) {
                    continue;
                }
                string itemName = kvp.Key;
                if (!MatchesSearch(itemName)) continue;
                int qty = kvp.Value;
                decimal unitWt = _session.Catalog.TryGetItem(itemName, out var catItem) ? catItem.Weight : 0m;
                IReadOnlyList<EquipmentSlot> slots = EquipmentSlotExtensions.SlotsFor(_session.SlotForItem(itemName));
                y = AddCarriedItemRow(itemName, qty, unitWt * qty, itemName, slots, y);
            }

            _itemsHost.AutoScroll = true;
            _itemsHost.ResumeLayout(true);
        }

        private bool MatchesSearch(string displayName) {
            return string.IsNullOrEmpty(_searchQuery)
                || displayName.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private int AddCarriedItemRow(
            string displayName,
            int quantity,
            decimal totalWeight,
            object itemPayload,
            IReadOnlyList<EquipmentSlot> validSlots,
            int y) {
            var row = new Panel {
                Location = new Point(2, y),
                Width = Math.Max(80, _itemsHost.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8),
                Height = 36,
                BackColor = BuildTabPalette.BgCanvas,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            row.Paint += (_, e) => {
                using var pen = new Pen(BuildTabPalette.Rule);
                e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);
            };

            string text = (quantity > 1 ? $"{displayName} ×{quantity}" : displayName) + $"  •  {totalWeight:0.#} lb";
            var lbl = new Label {
                Text = text,
                Location = new Point(6, 8),
                AutoSize = true,
                Font = AppFonts.Scala(8.75f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink
            };

            var btnRemove = CreateMiniButton("×", BuildTabPalette.Crimson, () => {
                _session.RemoveItem(_activeLocation, itemPayload, quantity);
                NotifyMutated();
            });
            btnRemove.Location = new Point(row.Width - 30, 5);
            btnRemove.Width = 24;
            btnRemove.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            var moveMenu = new ContextMenuStrip();
            foreach (string targetLoc in _session.Character.inventory.Keys) {
                if (targetLoc == _activeLocation) {
                    continue;
                }
                string target = targetLoc;
                if (quantity > 1) {
                    moveMenu.Items.Add($"Move 1 → {target}", null, (_, _) => {
                        _session.MoveItem(_activeLocation, target, itemPayload, 1);
                        NotifyMutated();
                    });
                    moveMenu.Items.Add($"Move All ({quantity}) → {target}", null, (_, _) => {
                        _session.MoveItem(_activeLocation, target, itemPayload, quantity);
                        NotifyMutated();
                    });
                } else {
                    moveMenu.Items.Add($"Move → {target}", null, (_, _) => {
                        _session.MoveItem(_activeLocation, target, itemPayload, 1);
                        NotifyMutated();
                    });
                }
            }
            var btnMove = CreateMiniButton("Move ▾", BuildTabPalette.Steel, () => { });
            btnMove.ContextMenuStrip = moveMenu;
            btnMove.Enabled = moveMenu.Items.Count > 0;
            btnMove.Click += (_, _) => moveMenu.Show(btnMove, new Point(0, btnMove.Height));
            btnMove.Location = new Point(btnRemove.Left - 60, 5);
            btnMove.Width = 56;
            btnMove.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            Button btnEquip;
            if (validSlots.Count > 1) {
                var menu = new ContextMenuStrip();
                foreach (EquipmentSlot slot in validSlots) {
                    EquipmentSlot targetSlot = slot;
                    menu.Items.Add(FormatSlotLabel(targetSlot), null, (_, _) => {
                        _session.Equip(_activeLocation, targetSlot, itemPayload);
                        NotifyMutated();
                    });
                }
                btnEquip = CreateMiniButton("Equip ▾", BuildTabPalette.Crimson, () => { });
                btnEquip.ContextMenuStrip = menu;
                btnEquip.Click += (_, _) => menu.Show(btnEquip, new Point(0, btnEquip.Height));
            } else {
                btnEquip = CreateMiniButton("Equip", BuildTabPalette.Crimson, () => {
                    if (validSlots.Count == 1) {
                        _session.Equip(_activeLocation, validSlots[0], itemPayload);
                    } else {
                        _session.Equip(_activeLocation, itemPayload);
                    }
                    NotifyMutated();
                });
            }

            btnEquip.Location = new Point(btnMove.Left - 68, 5);
            btnEquip.Width = 64;
            btnEquip.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            row.Controls.Add(lbl);
            row.Controls.Add(btnEquip);
            row.Controls.Add(btnMove);
            row.Controls.Add(btnRemove);
            _itemsHost.Controls.Add(row);
            return y + 39;
        }

        private static string FormatSlotLabel(EquipmentSlot slot) {
            switch (slot) {
                case EquipmentSlot.PrimaryHand: return "Primary Hand";
                case EquipmentSlot.OffHand: return "Off-Hand";
                case EquipmentSlot.Ring1: return "Ring 1";
                case EquipmentSlot.Ring2: return "Ring 2";
                default: return slot.ToString();
            }
        }

        private void RenderEquippedColumn() {
            _colEquippedBody.SuspendLayout();
            _colEquippedBody.Controls.Clear();

            var topStrip = new Panel {
                Dock = DockStyle.Top,
                Height = 24,
                BackColor = BuildTabPalette.BgTint,
                Padding = new Padding(6, 2, 6, 2)
            };
            topStrip.Controls.Add(new Label {
                Text = $"Equipped Wt: {_session.EquippedWeight:0.#} lb  •  Unequip → {_activeLocation}",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = AppFonts.Scala(7.75f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted
            });

            var scroll = new Panel {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = BuildTabPalette.BgCanvas,
                Size = _colEquippedBody.ClientSize
            };
            _colEquippedBody.Controls.Add(scroll);
            _colEquippedBody.Controls.Add(topStrip);

            int y = 4;
            y = AddSectionHeader(scroll, "COMBAT LOADOUT", y);
            var btnSwap = CreateMiniButton("⇄ Swap Hands", BuildTabPalette.Steel, () => {
                _session.SwapWeapons();
                NotifyMutated();
            });
            btnSwap.Enabled = InventoryLoadout.CanSwapWeapons(_session.Character.race, _session.Character.equipped, _session.Catalog);
            btnSwap.Location = new Point(Math.Max(140, scroll.ClientSize.Width - 114), y - 20);
            btnSwap.Width = 92;
            btnSwap.Height = 20;
            btnSwap.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            scroll.Controls.Add(btnSwap);

            foreach (var (slot, label) in CombatSlots) {
                y = AddSlotRow(scroll, slot, label, GetEquippedDisplayName(slot), y, prominent: true);
            }

            y += 6;
            y = AddSectionHeader(scroll, "WORN MAGIC SLOTS", y);
            foreach (var (slot, label) in WornSlots) {
                y = AddSlotRow(scroll, slot, label, GetEquippedDisplayName(slot), y, prominent: false);
            }

            var slotless = _session.Character.equipped.SlotlessItems;
            y += 6;
            y = AddSectionHeader(scroll, $"SLOTLESS ({slotless.Count})", y);
            foreach (string itemName in slotless.ToList()) {
                var row = new Panel {
                    Location = new Point(2, y),
                    Width = Math.Max(80, scroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8),
                    Height = 28,
                    BackColor = BuildTabPalette.BgTint,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };
                row.Controls.Add(new Label {
                    Text = itemName,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(6, 0, 0, 0),
                    Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                    ForeColor = BuildTabPalette.Ink
                });
                var btnUnequip = CreateMiniButton("Unequip", BuildTabPalette.Crimson, () => {
                    _session.Unequip(itemName, _activeLocation);
                    NotifyMutated();
                });
                btnUnequip.Dock = DockStyle.Right;
                btnUnequip.Width = 70;
                row.Controls.Add(btnUnequip);
                scroll.Controls.Add(row);
                y += 30;
            }

            _colEquippedBody.ResumeLayout(true);
        }

        private string? GetEquippedDisplayName(EquipmentSlot slot) {
            EquippedChoices eq = _session.Character.equipped;
            switch (slot) {
                case EquipmentSlot.PrimaryHand: return eq.PrimaryHandWeapon?.FullName();
                case EquipmentSlot.OffHand: return eq.OffHandWeapon?.FullName();
                case EquipmentSlot.Armor: return eq.DonnedArmor?.FullName();
                case EquipmentSlot.Shield: return eq.OffHandShield?.FullName();
                default:
                    Equipped.Slot? eqSlot = slot.ToEquippedSlot();
                    if (eqSlot != null && eq.SlottedItems.TryGetValue(eqSlot.Value, out string name)) {
                        return name;
                    }
                    return null;
            }
        }

        private string? GetBlockedReason(EquipmentSlot slot) {
            EquippedChoices eq = _session.Character.equipped;
            if (slot == EquipmentSlot.Body && eq.DonnedArmor != null) {
                return $"Occupied by {eq.DonnedArmor.FullName()} (Armor)";
            }
            if (slot == EquipmentSlot.Armor && eq.SlottedItems.TryGetValue(Equipped.Slot.BODY, out string bodyItem)) {
                return $"Occupied by {bodyItem} (Body)";
            }
            if ((slot == EquipmentSlot.OffHand || slot == EquipmentSlot.Shield)
                && eq.PrimaryHandWeapon != null
                && InventoryLoadout.IsEffectivelyTwoHanded(_session.Character.race, _session.Catalog, eq.PrimaryHandWeapon)) {
                return $"No free hand ({eq.PrimaryHandWeapon.FullName()} is 2H)";
            }
            if (slot == EquipmentSlot.Shield && eq.OffHandWeapon != null) {
                return $"No free hand ({eq.OffHandWeapon.FullName()} in Off-Hand)";
            }
            if (slot == EquipmentSlot.OffHand
                && eq.OffHandShield != null
                && InventoryLoadout.IsNonBucklerShield(eq.OffHandShield, _session.Catalog)) {
                return $"No free hand ({eq.OffHandShield.FullName()} equipped)";
            }
            return null;
        }

        private int AddSlotRow(Panel parent, EquipmentSlot slot, string slotLabel, string? equippedName, int y, bool prominent) {
            int h = prominent ? 40 : 27;
            string? blockedBy = equippedName == null ? GetBlockedReason(slot) : null;
            bool isBlocked = equippedName == null && blockedBy != null;

            var row = new Panel {
                Location = new Point(2, y),
                Width = Math.Max(80, parent.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8),
                Height = h,
                BackColor = isBlocked ? BuildTabPalette.AmberBg : (equippedName != null ? BuildTabPalette.SelectedRowBg : BuildTabPalette.BgCanvas),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            row.Paint += (_, e) => {
                using var pen = new Pen(isBlocked ? BuildTabPalette.AmberBorder : BuildTabPalette.Rule);
                e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);
            };

            string bodyText = isBlocked
                ? $"🔒 {blockedBy}"
                : (equippedName ?? "— Empty —");

            row.Controls.Add(new Label {
                Text = bodyText,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = isBlocked ? AppFonts.Scala(7.75f, FontStyle.Italic) : (equippedName != null ? AppFonts.Scala(8.5f, FontStyle.Bold) : AppFonts.Scala(8f, FontStyle.Italic)),
                ForeColor = isBlocked ? BuildTabPalette.Brass : (equippedName != null ? BuildTabPalette.Ink : BuildTabPalette.InkFaint)
            });
            row.Controls.Add(new Label {
                Text = slotLabel.ToUpperInvariant(),
                Width = 90,
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 0, 0),
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted
            });
            if (equippedName != null) {
                var btnUnequip = CreateMiniButton("Unequip", BuildTabPalette.Crimson, () => {
                    _session.Unequip(slot, _activeLocation);
                    NotifyMutated();
                });
                btnUnequip.Dock = DockStyle.Right;
                btnUnequip.Width = 70;
                row.Controls.Add(btnUnequip);
            }
            parent.Controls.Add(row);
            return y + h + 3;
        }

        private static int AddSectionHeader(Panel parent, string text, int y) {
            parent.Controls.Add(new Label {
                Text = text,
                Location = new Point(2, y),
                AutoSize = true,
                Font = AppFonts.Scala(8f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted
            });
            return y + 18;
        }

        private static Button CreateMiniButton(string text, Color fore, Action onClick) {
            var btn = new Button {
                Text = text,
                Height = 25,
                FlatStyle = FlatStyle.Flat,
                BackColor = BuildTabPalette.BgTint,
                ForeColor = fore,
                Font = AppFonts.Scala(7.75f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = BuildTabPalette.RuleStrong;
            btn.Click += (_, _) => onClick();
            return btn;
        }

        private static Panel CreateColumnCard(string title, Color accent, bool hasRightGap, out Panel bodyHost) {
            var outer = new Panel {
                Dock = DockStyle.Fill,
                Margin = hasRightGap ? new Padding(0, 0, 8, 0) : Padding.Empty,
                BackColor = BuildTabPalette.BgCanvas
            };
            outer.Paint += (_, e) => {
                using var pen = new Pen(BuildTabPalette.Rule);
                e.Graphics.DrawRectangle(pen, 0, 0, outer.Width - 1, outer.Height - 1);
            };

            var header = new Panel { Dock = DockStyle.Top, Height = 28, BackColor = accent };
            header.Controls.Add(new Label {
                Text = title,
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0)
            });

            bodyHost = new Panel {
                Dock = DockStyle.Fill,
                Padding = new Padding(6),
                BackColor = BuildTabPalette.BgCanvas
            };
            outer.Controls.Add(bodyHost);
            outer.Controls.Add(header);
            return outer;
        }
    }
}
