using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    public class CharacterHeaderControl : UserControl {
        private static readonly Dictionary<string, string> FullAbilityNames = new Dictionary<string, string>(StringComparer.Ordinal) {
            { STR, "STRENGTH" },
            { DEX, "DEXTERITY" },
            { CON, "CONSTITUTION" },
            { INT, "INTELLIGENCE" },
            { WIS, "WISDOM" },
            { CHA, "CHARISMA" }
        };

        private readonly TextBox txtName;
        private readonly ComboBox cboRace;
        private readonly TextBox txtAlignment;
        private readonly TextBox txtGender;
        private readonly Label lblTotalHp;

        private readonly Dictionary<string, TextBox> _assignedBoxes = new Dictionary<string, TextBox>(StringComparer.Ordinal);
        private readonly Dictionary<string, Label> _totalLabels = new Dictionary<string, Label>(StringComparer.Ordinal);
        private readonly Dictionary<string, Label> _modLabels = new Dictionary<string, Label>(StringComparer.Ordinal);
        private readonly Dictionary<string, Label> _breakdownLabels = new Dictionary<string, Label>(StringComparer.Ordinal);

        private CharacterTabCoordinator? _coordinator;
        private bool _isRefreshing;

        public string CharacterNameText => txtName.Text;
        public string RaceText => cboRace.Text;
        public string AlignmentText => txtAlignment.Text;
        public string GenderText => txtGender.Text;
        public string TotalHpText => lblTotalHp.Text;

        public CharacterHeaderControl() {
            SuspendLayout();

            Font = AppFonts.Default;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(12, 8, 12, 8);
            BackColor = CharacterTabPalette.BgTint;

            // Two-column top band: Identity + Total HP on left, 6-col ability strip on right.
            var rootLayout = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var identityPanel = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 6,
                RowCount = 2,
                Margin = new Padding(0, 0, 14, 0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175f)); // Name
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135f)); // Race
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125f)); // Alignment
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90f));  // Gender
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));       // Total HP
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));  // Spacer
            identityPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            identityPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            txtName = CreateTextBox("txtName", FontStyle.Bold);
            txtName.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetName(txtName.Text));
            txtName.KeyDown += CreateEnterCommitHandler(() => _coordinator!.SetName(txtName.Text));

            cboRace = new ComboBox {
                Name = "cboRace",
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDown,
                FormattingEnabled = true,
                BackColor = CharacterTabPalette.BgInput,
                ForeColor = CharacterTabPalette.Ink,
                Margin = new Padding(0, 2, 6, 0)
            };
            cboRace.SelectedIndexChanged += (s, e) => CommitIfInteractive(() => _coordinator!.SetRace(cboRace.Text));
            cboRace.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetRace(cboRace.Text));

            txtAlignment = CreateTextBox("txtAlignment", FontStyle.Regular);
            txtAlignment.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetAlignment(txtAlignment.Text));
            txtAlignment.KeyDown += CreateEnterCommitHandler(() => _coordinator!.SetAlignment(txtAlignment.Text));

            txtGender = CreateTextBox("txtGender", FontStyle.Regular);
            txtGender.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetGender(txtGender.Text));
            txtGender.KeyDown += CreateEnterCommitHandler(() => _coordinator!.SetGender(txtGender.Text));

            lblTotalHp = new Label {
                Name = "lblTotalHp",
                Text = "Total HP: 0",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Steel,
                Margin = new Padding(6, 4, 0, 0)
            };

            identityPanel.Controls.Add(CreateFieldLabel("NAME"), 0, 0);
            identityPanel.Controls.Add(CreateFieldLabel("RACE"), 1, 0);
            identityPanel.Controls.Add(CreateFieldLabel("ALIGNMENT"), 2, 0);
            identityPanel.Controls.Add(CreateFieldLabel("GENDER"), 3, 0);
            identityPanel.Controls.Add(new Panel { Size = new Size(1, 1), Margin = Padding.Empty }, 4, 0);

            identityPanel.Controls.Add(txtName, 0, 1);
            identityPanel.Controls.Add(cboRace, 1, 1);
            identityPanel.Controls.Add(txtAlignment, 2, 1);
            identityPanel.Controls.Add(txtGender, 3, 1);
            identityPanel.Controls.Add(lblTotalHp, 4, 1);

            // Vertical center alignment for the identity block relative to the ability strip.
            var identityWrapper = new Panel {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.Transparent
            };
            identityWrapper.Controls.Add(identityPanel);

            // Right: 6-column inline ability strip
            var abilitiesStrip = new TableLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = ABILITIES.Length,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
            abilitiesStrip.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            for (int i = 0; i < ABILITIES.Length; i++) {
                abilitiesStrip.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                abilitiesStrip.Controls.Add(CreateAbilityColumn(ABILITIES[i], drawRightDivider: i < ABILITIES.Length - 1), i, 0);
            }

            rootLayout.Controls.Add(identityWrapper, 0, 0);
            rootLayout.Controls.Add(abilitiesStrip, 1, 0);

            Controls.Add(rootLayout);
            ResumeLayout(false);
            PerformLayout();
        }

        public void BindCoordinator(CharacterTabCoordinator coordinator) {
            if (_coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            _coordinator.RefreshRequested += OnRefreshRequested;

            if (_coordinator.Session != null) {
                RefreshAll();
            }
        }

        public string GetAssignedAbilityText(string ability) =>
            _assignedBoxes.TryGetValue(ability, out var box) ? box.Text : "";

        public string GetRacialAbilityText(string ability) =>
            _coordinator?.GetRacialAbilityModifierText(ability) ?? "";

        public string GetTotalAbilityText(string ability) =>
            _totalLabels.TryGetValue(ability, out var lbl) ? lbl.Text : "";

        public string GetAbilityModifierText(string ability) =>
            _modLabels.TryGetValue(ability, out var lbl) ? lbl.Text : "";

        public string GetAbilityBreakdownText(string ability) =>
            _breakdownLabels.TryGetValue(ability, out var lbl) ? lbl.Text : "";

        protected override void Dispose(bool disposing) {
            if (disposing && _coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            using var pen = new Pen(CharacterTabPalette.RuleStrong, 1f);
            e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }

        private void OnRefreshRequested(RefreshScope scope) {
            if (_coordinator?.Session == null || scope == RefreshScope.XpOnly) {
                return;
            }
            RefreshAll();
        }

        private void RefreshAll() {
            if (_coordinator?.Session == null) {
                return;
            }

            _isRefreshing = true;
            try {
                txtName.Text = _coordinator.Name;
                txtAlignment.Text = _coordinator.Alignment;
                txtGender.Text = _coordinator.Gender;
                lblTotalHp.Text = $"Total HP: {_coordinator.TotalHp}";

                SyncRaceItems(_coordinator.AvailableRaces);
                cboRace.Text = _coordinator.Race;

                foreach (string ability in ABILITIES) {
                    int assigned = _coordinator.GetAssignedAbilityScore(ability);
                    _assignedBoxes[ability].Text = assigned > 0 ? assigned.ToString() : "";
                    _totalLabels[ability].Text = _coordinator.GetTotalAbilityScore(ability).ToString();
                    _modLabels[ability].Text = _coordinator.GetAbilityModifierText(ability);

                    int racial = _coordinator.GetRacialAbilityModifier(ability);
                    int lvInc = _coordinator.GetAbilityLevelIncrementCount(ability);
                    var parts = new List<string>(2);
                    if (racial != 0) {
                        parts.Add(racial > 0 ? $"+{racial} Race" : $"{racial} Race");
                    }
                    if (lvInc > 0) {
                        parts.Add($"+{lvInc} Lvl");
                    }
                    string breakdown = string.Join(" · ", parts);
                    _breakdownLabels[ability].Text = breakdown;
                    _breakdownLabels[ability].Visible = breakdown.Length > 0;
                }
            } finally {
                _isRefreshing = false;
            }
        }

        private void SyncRaceItems(IReadOnlyList<string> races) {
            if (cboRace.Items.Count == races.Count) {
                bool same = true;
                for (int i = 0; i < races.Count; i++) {
                    if (!string.Equals(cboRace.Items[i] as string, races[i], StringComparison.Ordinal)) {
                        same = false;
                        break;
                    }
                }
                if (same) {
                    return;
                }
            }

            cboRace.BeginUpdate();
            try {
                cboRace.Items.Clear();
                foreach (string race in races) {
                    cboRace.Items.Add(race);
                }
            } finally {
                cboRace.EndUpdate();
            }
        }

        private void CommitIfInteractive(Action action) {
            if (_isRefreshing || _coordinator?.Session == null) {
                return;
            }
            action();
        }

        private KeyEventHandler CreateEnterCommitHandler(Action commitAction) {
            return (sender, e) => {
                if (e.KeyCode == Keys.Enter) {
                    e.SuppressKeyPress = true;
                    CommitIfInteractive(commitAction);
                }
            };
        }

        private Control CreateAbilityColumn(string ability, bool drawRightDivider) {
            var cell = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(192, 0),
                ColumnCount = 2,
                RowCount = 3,
                Margin = new Padding(0),
                Padding = new Padding(10, 2, 12, 2),
                BackColor = Color.Transparent
            };
            cell.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cell.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cell.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            if (drawRightDivider) {
                cell.Paint += (s, e) => {
                    using var pen = new Pen(CharacterTabPalette.Rule, 1f);
                    e.Graphics.DrawLine(pen, cell.Width - 1, 2, cell.Width - 1, cell.Height - 2);
                };
            }

            var lblName = new Label {
                Text = FullAbilityNames.TryGetValue(ability, out var fullName) ? fullName : ability,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Crimson,
                Margin = new Padding(0, 1, 8, 2)
            };

            var baseRow = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };

            var lblBaseCaption = new Label {
                Text = "Base",
                AutoSize = true,
                Font = AppFonts.Scala(7.5f, FontStyle.Regular),
                ForeColor = CharacterTabPalette.InkMuted,
                Margin = new Padding(0, 4, 4, 0)
            };

            var txtAssigned = new TextBox {
                Name = $"txtAssigned{ability}",
                Tag = ability,
                Width = 34,
                TextAlign = HorizontalAlignment.Center,
                BackColor = CharacterTabPalette.BgInput,
                ForeColor = CharacterTabPalette.Ink,
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 1, 0, 1)
            };
            txtAssigned.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetAssignedAbilityScore(ability, txtAssigned.Text));
            txtAssigned.KeyDown += CreateEnterCommitHandler(() => _coordinator!.SetAssignedAbilityScore(ability, txtAssigned.Text));

            baseRow.Controls.Add(lblBaseCaption);
            baseRow.Controls.Add(txtAssigned);

            var lblBreakdown = new Label {
                Name = $"lblBreakdown{ability}",
                Text = "",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(7.5f, FontStyle.Regular),
                ForeColor = CharacterTabPalette.InkMuted,
                Visible = false,
                Margin = new Padding(0, 2, 0, 0)
            };

            var rightCluster = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(6, 0, 0, 0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };

            var lblTotal = new Label {
                Name = $"lblTotal{ability}",
                Text = "10",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(12.5f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Ink,
                Margin = new Padding(0, 0, 5, 0)
            };

            var lblMod = new Label {
                Name = $"lblMod{ability}",
                Text = "+0",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Steel,
                BackColor = CharacterTabPalette.ActiveBg,
                Padding = new Padding(6, 2, 6, 2),
                Margin = new Padding(0, 1, 0, 0)
            };

            rightCluster.Controls.Add(lblTotal);
            rightCluster.Controls.Add(lblMod);

            _assignedBoxes[ability] = txtAssigned;
            _totalLabels[ability] = lblTotal;
            _modLabels[ability] = lblMod;
            _breakdownLabels[ability] = lblBreakdown;

            cell.Controls.Add(lblName, 0, 0);
            cell.Controls.Add(baseRow, 0, 1);
            cell.Controls.Add(lblBreakdown, 0, 2);
            cell.Controls.Add(rightCluster, 1, 0);
            cell.SetRowSpan(rightCluster, 3);
            return cell;
        }

        private static Label CreateFieldLabel(string text) {
            return new Label {
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.InkMuted,
                Margin = new Padding(0, 0, 4, 0)
            };
        }

        private static TextBox CreateTextBox(string name, FontStyle style) {
            return new TextBox {
                Name = name,
                Dock = DockStyle.Fill,
                BackColor = CharacterTabPalette.BgInput,
                ForeColor = CharacterTabPalette.Ink,
                Font = AppFonts.Scala(9.5f, style),
                Margin = new Padding(0, 2, 6, 0)
            };
        }
    }
}
