using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;

namespace PlayMore35.UI {
    /// <summary>
    /// Three-column warm-parchment Inventory tab control:
    /// Column 0: EQUIPPED GEAR (Combat Loadout, Magic Item Slots, Slotless)
    /// Column 1: POSSESSIONS (Locations, Add Item, Carried items)
    /// Column 2: LOAD (EncumbrancePanel + per-location breakdown) &amp; MONEY (Total Money + TabularLedgerPanel)
    /// </summary>
    public class InventoryTabControl : UserControl {
        private static readonly Color ZeroWeightInk = Color.FromArgb(182, 174, 160);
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

        private static readonly IReadOnlyDictionary<EquipmentSlot, string> SlotLabels =
            CombatSlots.Concat(WornSlots).ToDictionary(entry => entry.Slot, entry => entry.Label);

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
        private readonly Panel _moneyInputBar;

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
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333f));
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333f));
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3334f));
            columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var eqCard = CreateColumnCard("EQUIPPED GEAR", BuildTabPalette.Crimson, hasRightGap: true, out _colEquippedBody);
            var carriedCard = CreateColumnCard("POSSESSIONS", BuildTabPalette.Brass, hasRightGap: true, out _colCarriedBody);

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
                Text = "Location counts toward load",
                AutoSize = false,
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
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

            var actionBar = new TableLayoutPanel {
                Dock = DockStyle.Top,
                Height = 34,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = BuildTabPalette.BgCanvas,
                Padding = new Padding(0, 4, 0, 4),
                Margin = Padding.Empty
            };
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104f));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94f));
            actionBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var btnAddCatalog = new Button {
                Text = "+ Add Item...",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 4, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = BuildTabPalette.Forest,
                ForeColor = Color.White,
                Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAddCatalog.FlatAppearance.BorderSize = 0;
            btnAddCatalog.Click += (_, _) => OnAddItemClicked();
            actionBar.Controls.Add(btnAddCatalog, 0, 0);

            _txtSearch = new TextBox {
                Name = "txtInventorySearch",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 4, 0),
                BackColor = BuildTabPalette.BgInput
            };
            _txtSearch.TextChanged += (_, _) => {
                _searchQuery = _txtSearch.Text.Trim();
                RenderCarriedItems();
            };
            actionBar.Controls.Add(_txtSearch, 1, 0);

            _btnLocMenu = new Button {
                Name = "btnLocationsMenu",
                Text = "Locations ▾",
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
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
            actionBar.Controls.Add(_btnLocMenu, 2, 0);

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
                Location = new Point(0, 4),
                AutoSize = true
            };
            _txtMoneyDesc = new TextBox {
                Name = "txtMoneyDesc",
                BackColor = BuildTabPalette.BgInput
            };
            _txtMoneyDesc.KeyDown += OnMoneyInputKeyDown;
            _txtMoneyAmt = new TextBox {
                Name = "txtMoneyAmt",
                BackColor = BuildTabPalette.BgInput
            };
            _txtMoneyAmt.KeyDown += OnMoneyInputKeyDown;
            var btnMoneyAdd = new Button {
                Name = "btnMoneyAdd",
                Text = "Add",
                Size = new Size(56, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = BuildTabPalette.Brass,
                ForeColor = Color.White,
                Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnMoneyAdd.FlatAppearance.BorderSize = 0;
            btnMoneyAdd.Click += (_, _) => OnAddGoldClicked();

            _moneyInputBar = new Panel {
                Name = "moneyInputBar",
                Height = 56,
                BackColor = BuildTabPalette.AmberBg
            };
            btnMoneyAdd.Location = new Point(Math.Max(0, _moneyInputBar.ClientSize.Width - btnMoneyAdd.Width), 2);
            _moneyInputBar.Controls.Add(_dtpMoneyDate);
            _moneyInputBar.Controls.Add(btnMoneyAdd);
            _moneyInputBar.Controls.Add(_txtMoneyDesc);
            _moneyInputBar.Controls.Add(_txtMoneyAmt);

            _ledgerGold.SetInputRow(_moneyInputBar);
            _ledgerGold.SizeChanged += (_, _) => AlignMoneyInputBar();
            _ledgerGold.ViewModel.EntriesChanged += (_, _) => AlignMoneyInputBar();
            _moneyInputBar.SizeChanged += (_, _) => AlignMoneyInputBar();

            _colMoneyBody.Controls.Add(_ledgerGold);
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
            AlignMoneyInputBar();
        }

        private void AlignMoneyInputBar() {
            if (_ledgerGold == null || _txtMoneyDesc == null || _txtMoneyAmt == null || _moneyInputBar == null) {
                return;
            }
            int w = _ledgerGold.ClientSize.Width;
            if (w <= 0) {
                w = _moneyInputBar.ClientSize.Width;
            }
            if (w <= 0) {
                return;
            }
            var layout = TabularLedgerPanel.GetColumnLayout(w, _ledgerGold.IsOverflow);
            if (_txtMoneyDesc.Left != layout.DescriptionLeft || _txtMoneyDesc.Width != layout.DescriptionWidth) {
                _txtMoneyDesc.SetBounds(layout.DescriptionLeft, 28, layout.DescriptionWidth, 23);
            }
            if (_txtMoneyAmt.Left != layout.AmountLeft || _txtMoneyAmt.Width != layout.AmountWidth) {
                _txtMoneyAmt.SetBounds(layout.AmountLeft, 28, layout.AmountWidth, 23);
            }
        }

        private void UpdateTotalMoneyLabel() {
            _lblTotalMoney.Text = $"Total Money: {_session.Character.TotalGold():N1} gp";
        }

        private void OnMoneyInputKeyDown(object? sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Enter) {
                e.SuppressKeyPress = true;
                e.Handled = true;
                OnAddGoldClicked();
            }
        }

        private void OnAddGoldClicked() {
            if (_ledgerGold.ViewModel.TryAddEntry(_txtMoneyAmt.Text, _txtMoneyDesc.Text, _dtpMoneyDate.SelectedDate)) {
                _txtMoneyAmt.BackColor = BuildTabPalette.BgInput;
                _txtMoneyDesc.Text = "";
                _txtMoneyAmt.Text = "";
                _dtpMoneyDate.Reset();
                _ledgerGold.ScrollToTop();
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
                _chkCountsWeight.Text = $"{_activeLocation} counts toward load";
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
                y = AddCarriedItemRow(fullName, 1, wt, FormatWeaponSubtitle(weapon), weapon, slots, y);
            }
            foreach (ArmorChoice armor in loc.armor.ToList()) {
                string fullName = armor.FullName();
                if (!MatchesSearch(fullName)) continue;
                decimal wt = DynamicState.ArmorFromChoice(armor, _session.Catalog)?.Weight ?? 0m;
                y = AddCarriedItemRow(fullName, 1, wt, FormatArmorSubtitle(armor), armor, new[] { EquipmentSlot.Armor }, y);
            }
            foreach (ArmorChoice shield in loc.shields.ToList()) {
                string fullName = shield.FullName();
                if (!MatchesSearch(fullName)) continue;
                decimal wt = DynamicState.ShieldFromChoice(shield, _session.Catalog)?.Weight ?? 0m;
                y = AddCarriedItemRow(fullName, 1, wt, FormatShieldSubtitle(shield), shield, new[] { EquipmentSlot.Shield }, y);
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
                y = AddCarriedItemRow(itemName, qty, unitWt * qty, FormatItemSubtitle(itemName), itemName, slots, y);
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
            string subtitle,
            object itemPayload,
            IReadOnlyList<EquipmentSlot> validSlots,
            int y) {
            var row = new Panel {
                Location = new Point(2, y),
                Width = Math.Max(80, _itemsHost.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8),
                Height = 42,
                BackColor = BuildTabPalette.BgCanvas,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            row.Paint += (_, e) => {
                using var pen = new Pen(BuildTabPalette.Rule);
                e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);
            };

            string nameText = quantity > 1 ? $"{displayName} ×{quantity}" : displayName;
            var lblName = new Label {
                Text = nameText,
                Location = new Point(6, 4),
                AutoSize = true,
                Font = AppFonts.Scala(8.75f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink
            };
            var lblWeight = new Label {
                Text = $" • {totalWeight:0.#} lb",
                Location = new Point(6 + lblName.PreferredWidth, 5),
                AutoSize = true,
                Font = AppFonts.Scala(8f, FontStyle.Regular),
                ForeColor = totalWeight == 0m ? ZeroWeightInk : BuildTabPalette.InkMuted
            };

            var btnRemove = CreateMiniButton("×", BuildTabPalette.Crimson, () => {
                _session.RemoveItem(_activeLocation, itemPayload, quantity);
                NotifyMutated();
            });
            btnRemove.Location = new Point(row.Width - 30, 8);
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
            btnMove.Location = new Point(btnRemove.Left - 60, 8);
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

            btnEquip.Location = new Point(btnMove.Left - 68, 8);
            btnEquip.Width = 64;
            btnEquip.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            var lblSub = new Label {
                Text = subtitle,
                Location = new Point(6, 22),
                Size = new Size(Math.Max(60, btnEquip.Left - 10), 16),
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = AppFonts.Scala(7.75f, FontStyle.Italic),
                ForeColor = BuildTabPalette.InkMuted
            };

            row.Controls.Add(lblName);
            row.Controls.Add(lblWeight);
            row.Controls.Add(lblSub);
            row.Controls.Add(btnEquip);
            row.Controls.Add(btnMove);
            row.Controls.Add(btnRemove);
            _itemsHost.Controls.Add(row);
            return y + 45;
        }

        private static string FormatSlotLabel(EquipmentSlot slot) =>
            SlotLabels.TryGetValue(slot, out string label) ? label : slot.ToString();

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
            int combatHeaderY = y;
            y = AddSectionHeader(scroll, "COMBAT LOADOUT", y);
            var btnSwap = CreateMiniButton("⇄ Swap Hands", BuildTabPalette.Steel, () => {
                _session.SwapWeapons();
                NotifyMutated();
            });
            btnSwap.Enabled = InventoryLoadout.CanSwapWeapons(_session.Character.race, _session.Character.equipped, _session.Catalog);
            btnSwap.Width = 112;
            btnSwap.Height = 22;
            btnSwap.Location = new Point(Math.Max(130, scroll.ClientSize.Width - btnSwap.Width - SystemInformation.VerticalScrollBarWidth - 6), combatHeaderY);
            btnSwap.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            scroll.Controls.Add(btnSwap);
            y = Math.Max(y, btnSwap.Bottom + 4);

            foreach (var (slot, label) in CombatSlots) {
                var info = GetEquippedSlotInfo(slot);
                y = AddSlotRow(scroll, slot, label, info.Name, info.Weight, info.Subtitle, y, prominent: true);
            }

            y += 6;
            y = AddSectionHeader(scroll, "MAGIC ITEM SLOTS", y);
            foreach (var (slot, label) in WornSlots) {
                var info = GetEquippedSlotInfo(slot);
                y = AddSlotRow(scroll, slot, label, info.Name, info.Weight, info.Subtitle, y, prominent: false);
            }

            var slotless = _session.Character.equipped.SlotlessItems;
            y += 6;
            y = AddSectionHeader(scroll, $"SLOTLESS ({slotless.Count})", y);
            foreach (string itemName in slotless.ToList()) {
                decimal wt = _session.Catalog.TryGetItem(itemName, out var catItem) ? catItem.Weight : 0m;
                string subtitle = FormatItemSubtitle(itemName);
                var row = new Panel {
                    Location = new Point(2, y),
                    Width = Math.Max(80, scroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8),
                    Height = 40,
                    BackColor = BuildTabPalette.BgTint,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };
                var lblName = new Label {
                    Text = itemName,
                    Location = new Point(6, 4),
                    AutoSize = true,
                    Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                    ForeColor = BuildTabPalette.Ink
                };
                var lblWeight = new Label {
                    Text = $" • {wt:0.#} lb",
                    Location = new Point(6 + lblName.PreferredWidth, 5),
                    AutoSize = true,
                    Font = AppFonts.Scala(7.75f, FontStyle.Regular),
                    ForeColor = wt == 0m ? ZeroWeightInk : BuildTabPalette.InkMuted
                };
                var lblSub = new Label {
                    Text = subtitle,
                    Location = new Point(6, 21),
                    Size = new Size(Math.Max(60, row.Width - 80), 15),
                    AutoEllipsis = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    Font = AppFonts.Scala(7.75f, FontStyle.Italic),
                    ForeColor = BuildTabPalette.InkMuted
                };
                var btnUnequip = CreateMiniButton("Unequip", BuildTabPalette.Crimson, () => {
                    _session.Unequip(itemName, _activeLocation);
                    NotifyMutated();
                });
                btnUnequip.Dock = DockStyle.Right;
                btnUnequip.Width = 70;
                row.Controls.Add(lblName);
                row.Controls.Add(lblWeight);
                row.Controls.Add(lblSub);
                row.Controls.Add(btnUnequip);
                scroll.Controls.Add(row);
                y += 43;
            }

            _colEquippedBody.ResumeLayout(true);
        }

        private (string? Name, decimal Weight, string Subtitle) GetEquippedSlotInfo(EquipmentSlot slot) {
            EquippedChoices eq = _session.Character.equipped;
            switch (slot) {
                case EquipmentSlot.PrimaryHand:
                    return eq.PrimaryHandWeapon == null
                        ? (null, 0m, "")
                        : (eq.PrimaryHandWeapon.FullName(), DynamicState.WeaponFromChoice(eq.PrimaryHandWeapon, _session.Catalog)?.Weight ?? 0m, FormatWeaponSubtitle(eq.PrimaryHandWeapon));
                case EquipmentSlot.OffHand:
                    return eq.OffHandWeapon == null
                        ? (null, 0m, "")
                        : (eq.OffHandWeapon.FullName(), DynamicState.WeaponFromChoice(eq.OffHandWeapon, _session.Catalog)?.Weight ?? 0m, FormatWeaponSubtitle(eq.OffHandWeapon));
                case EquipmentSlot.Armor:
                    return eq.DonnedArmor == null
                        ? (null, 0m, "")
                        : (eq.DonnedArmor.FullName(), DynamicState.ArmorFromChoice(eq.DonnedArmor, _session.Catalog)?.Weight ?? 0m, FormatArmorSubtitle(eq.DonnedArmor));
                case EquipmentSlot.Shield:
                    return eq.OffHandShield == null
                        ? (null, 0m, "")
                        : (eq.OffHandShield.FullName(), DynamicState.ShieldFromChoice(eq.OffHandShield, _session.Catalog)?.Weight ?? 0m, FormatShieldSubtitle(eq.OffHandShield));
                default:
                    Equipped.Slot? eqSlot = slot.ToEquippedSlot();
                    if (eqSlot != null && eq.SlottedItems.TryGetValue(eqSlot.Value, out string name)) {
                        decimal wt = _session.Catalog.TryGetItem(name, out var item) ? item.Weight : 0m;
                        return (name, wt, FormatItemSubtitle(name));
                    }
                    return (null, 0m, "");
            }
        }

        private string FormatWeaponSubtitle(WeaponChoice choice) {
            Weapon? weapon = DynamicState.WeaponFromChoice(choice, _session.Catalog);
            if (weapon == null) {
                return "";
            }
            if (weapon.Melee != null) {
                string primary = FormatAttackMode(weapon.Melee.Value.atk, weapon.SizeCategory);
                if (weapon.SecondHead != null) {
                    return $"{primary} / {FormatAttackMode(weapon.SecondHead.Value.atk, weapon.SizeCategory)}";
                }
                return primary;
            }
            if (weapon.Projectile != null) {
                return FormatAttackMode(weapon.Projectile.Value.atk, weapon.SizeCategory);
            }
            if (weapon.Thrown != null) {
                return FormatAttackMode(weapon.Thrown, weapon.SizeCategory);
            }
            return "";
        }

        private static string FormatAttackMode(AttackMode mode, int sizeCategory) {
            var (qty, size) = Attack.ScaleDamageDie(sizeCategory, mode.DamageDieMedium);
            string dice = $"{qty}d{size}";
            string crit = mode.ThreatRange < 20
                ? $"{mode.ThreatRange}-20/x{mode.CriticalMultiplier}"
                : $"x{mode.CriticalMultiplier}";
            return string.IsNullOrEmpty(mode.DamageType)
                ? $"{dice}, {crit}"
                : $"{dice} {mode.DamageType}, {crit}";
        }

        private static (int Ac, int MaxDex, int Acp) SumArmorPropertyModifiers(IEnumerable<ArmorProperty> properties) {
            var list = properties as IList<ArmorProperty> ?? properties.ToList();
            if (list.Count == 0) {
                return (0, 0, 0);
            }
            var pool = new EffectPool(new Character());
            var emptyEquipped = new Equipped();
            int ac = StackingRules.StackModifiers(list.Select(p => p.AcModifier).Where(m => m != null), pool, emptyEquipped).mod;
            int maxDex = StackingRules.StackModifiers(list.Select(p => p.MaxDexModifier).Where(m => m != null), pool, emptyEquipped).mod;
            int acp = StackingRules.StackModifiers(list.Select(p => p.AcpModifier).Where(m => m != null), pool, emptyEquipped).mod;
            return (ac, maxDex, acp);
        }

        private string FormatArmorSubtitle(ArmorChoice choice) {
            Armor? armor = DynamicState.ArmorFromChoice(choice, _session.Catalog);
            if (armor == null) {
                return "";
            }
            var (acMod, maxDexMod, acpMod) = SumArmorPropertyModifiers(armor.Properties);
            int ac = armor.ArmorBonus + acMod;
            int maxDex = armor.MaxDexBonus + maxDexMod;
            int acp = Math.Min(0, armor.ArmorCheckPenalty + acpMod);
            return $"+{ac} AC, Max Dex +{maxDex}, ACP {acp}";
        }

        private string FormatShieldSubtitle(ArmorChoice choice) {
            Shield? shield = DynamicState.ShieldFromChoice(choice, _session.Catalog);
            if (shield == null) {
                return "";
            }
            var (acMod, maxDexMod, acpMod) = SumArmorPropertyModifiers(shield.Properties);
            int ac = shield.ShieldBonus + acMod;
            int acp = Math.Min(0, shield.ArmorCheckPenalty + acpMod);
            if (shield.MaxDexBonus.HasValue) {
                int maxDex = shield.MaxDexBonus.Value + maxDexMod;
                return $"+{ac} AC, Max Dex +{maxDex}, ACP {acp}";
            }
            return $"+{ac} AC, ACP {acp}";
        }

        private string FormatItemSubtitle(string itemName) =>
            _session.Catalog.TryGetItem(itemName, out var item) ? item.Description : "";

        private string? GetBlockedReason(EquipmentSlot slot) => _session.GetSlotBlockedReason(slot);

        private int AddSlotRow(
            Panel parent,
            EquipmentSlot slot,
            string slotLabel,
            string? equippedName,
            decimal weight,
            string subtitle,
            int y,
            bool prominent) {
            int h = (prominent || equippedName != null) ? 40 : 27;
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

            if (equippedName != null) {
                var lblName = new Label {
                    Text = equippedName,
                    Location = new Point(92, 4),
                    AutoSize = true,
                    Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                    ForeColor = BuildTabPalette.Ink
                };
                var lblWeight = new Label {
                    Text = $" • {weight:0.#} lb",
                    Location = new Point(92 + lblName.PreferredWidth, 5),
                    AutoSize = true,
                    Font = AppFonts.Scala(7.75f, FontStyle.Regular),
                    ForeColor = weight == 0m ? ZeroWeightInk : BuildTabPalette.InkMuted
                };
                var lblSub = new Label {
                    Text = subtitle,
                    Location = new Point(92, 21),
                    Size = new Size(Math.Max(60, row.Width - 92 - 74), 15),
                    AutoEllipsis = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    Font = AppFonts.Scala(7.75f, FontStyle.Italic),
                    ForeColor = BuildTabPalette.InkMuted
                };
                row.Controls.Add(lblName);
                row.Controls.Add(lblWeight);
                row.Controls.Add(lblSub);
            } else {
                string bodyText = isBlocked ? $"🔒 {blockedBy}" : "— Empty —";
                row.Controls.Add(new Label {
                    Text = bodyText,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = AppFonts.Scala(isBlocked ? 7.75f : 8f, FontStyle.Italic),
                    ForeColor = isBlocked ? BuildTabPalette.Brass : BuildTabPalette.InkFaint
                });
            }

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
                Font = AppFonts.Scala(11f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted
            });
            return y + 24;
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
                UseMnemonic = false,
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
