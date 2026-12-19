using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.UI {
    public class CharacterHeaderControl : UserControl {
        private readonly TextBox txtName;
        private readonly ComboBox cboRace;
        private readonly TextBox txtAlignment;
        private readonly TextBox txtGender;
        private readonly Button btnXpPill;

        private readonly Dictionary<string, TextBox> _assignedBoxes = new Dictionary<string, TextBox>(StringComparer.Ordinal);
        private readonly Dictionary<string, Label> _racialLabels = new Dictionary<string, Label>(StringComparer.Ordinal);
        private readonly Dictionary<string, Label> _totalLabels = new Dictionary<string, Label>(StringComparer.Ordinal);

        private CharacterTabCoordinator? _coordinator;
        private bool _isRefreshing;

        public event EventHandler? XpPillClicked;

        public Control XpPillControl => btnXpPill;
        public string CharacterNameText => txtName.Text;
        public string RaceText => cboRace.Text;
        public string AlignmentText => txtAlignment.Text;
        public string GenderText => txtGender.Text;
        public string XpPillText => btnXpPill.Text;

        public CharacterHeaderControl() {
            SuspendLayout();

            Font = AppFonts.Default;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(8, 6, 8, 6);
            BackColor = Color.FromArgb(248, 246, 241);

            var rootLayout = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Row 0: Identity fields + XP Pill
            var identityPanel = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 9,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 4)
            };
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Name lbl
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160f)); // Name txt
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Race lbl
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145f)); // Race cbo
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Align lbl
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f)); // Align txt
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Gender lbl
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95f)); // Gender txt
            identityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f)); // XP Pill

            txtName = CreateTextBox("txtName");
            txtName.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetName(txtName.Text));
            txtName.KeyDown += CreateEnterCommitHandler(() => _coordinator!.SetName(txtName.Text));

            cboRace = new ComboBox {
                Name = "cboRace",
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDown,
                FormattingEnabled = true,
                Margin = new Padding(2, 2, 8, 2)
            };
            cboRace.SelectedIndexChanged += (s, e) => CommitIfInteractive(() => _coordinator!.SetRace(cboRace.Text));
            cboRace.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetRace(cboRace.Text));

            txtAlignment = CreateTextBox("txtAlignment");
            txtAlignment.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetAlignment(txtAlignment.Text));
            txtAlignment.KeyDown += CreateEnterCommitHandler(() => _coordinator!.SetAlignment(txtAlignment.Text));

            txtGender = CreateTextBox("txtGender");
            txtGender.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetGender(txtGender.Text));
            txtGender.KeyDown += CreateEnterCommitHandler(() => _coordinator!.SetGender(txtGender.Text));

            btnXpPill = new Button {
                Name = "btnXpPill",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(234, 228, 214),
                ForeColor = Color.FromArgb(52, 46, 38),
                Font = AppFonts.Scala(8.75f, FontStyle.Bold),
                Padding = new Padding(8, 2, 8, 2),
                Margin = new Padding(8, 1, 0, 1),
                Cursor = Cursors.Hand,
                Text = "0 XP"
            };
            btnXpPill.FlatAppearance.BorderColor = Color.FromArgb(184, 173, 152);
            btnXpPill.FlatAppearance.BorderSize = 1;
            btnXpPill.Click += (s, e) => XpPillClicked?.Invoke(this, EventArgs.Empty);

            identityPanel.Controls.Add(CreateFieldLabel("Name"), 0, 0);
            identityPanel.Controls.Add(txtName, 1, 0);
            identityPanel.Controls.Add(CreateFieldLabel("Race"), 2, 0);
            identityPanel.Controls.Add(cboRace, 3, 0);
            identityPanel.Controls.Add(CreateFieldLabel("Alignment"), 4, 0);
            identityPanel.Controls.Add(txtAlignment, 5, 0);
            identityPanel.Controls.Add(CreateFieldLabel("Gender"), 6, 0);
            identityPanel.Controls.Add(txtGender, 7, 0);
            identityPanel.Controls.Add(btnXpPill, 8, 0);

            // Row 1: Compact Base Ability Scores strip
            var abilitiesFlow = new FlowLayoutPanel {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            foreach (string ability in ABILITIES) {
                abilitiesFlow.Controls.Add(CreateAbilityCell(ability));
            }

            rootLayout.Controls.Add(identityPanel, 0, 0);
            rootLayout.Controls.Add(abilitiesFlow, 0, 1);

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
            _racialLabels.TryGetValue(ability, out var lbl) ? lbl.Text : "";

        public string GetTotalAbilityText(string ability) =>
            _totalLabels.TryGetValue(ability, out var lbl) ? lbl.Text : "";

        protected override void Dispose(bool disposing) {
            if (disposing && _coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            base.Dispose(disposing);
        }

        private void OnRefreshRequested(RefreshScope scope) {
            if (_coordinator?.Session == null) {
                return;
            }
            if (scope == RefreshScope.XpOnly) {
                RefreshXpPill();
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

                SyncRaceItems(_coordinator.AvailableRaces);
                cboRace.Text = _coordinator.Race;

                foreach (string ability in ABILITIES) {
                    int assigned = _coordinator.GetAssignedAbilityScore(ability);
                    _assignedBoxes[ability].Text = assigned > 0 ? assigned.ToString() : "";
                    _racialLabels[ability].Text = _coordinator.GetRacialAbilityModifierText(ability);
                    _totalLabels[ability].Text = _coordinator.GetTotalAbilityScore(ability).ToString();
                }

                btnXpPill.Text = _coordinator.XpPillText;
            } finally {
                _isRefreshing = false;
            }
        }

        private void RefreshXpPill() {
            if (_coordinator?.Session == null) {
                return;
            }
            btnXpPill.Text = _coordinator.XpPillText;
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

        private Control CreateAbilityCell(string ability) {
            var cell = new TableLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 0, 10, 0),
                Padding = new Padding(4, 2, 4, 2),
                BackColor = Color.FromArgb(241, 237, 228)
            };

            var lblName = new Label {
                Text = ability,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(74, 66, 56),
                Margin = new Padding(0, 0, 4, 0)
            };

            var txtAssigned = new TextBox {
                Name = $"txtAssigned{ability}",
                Tag = ability,
                Width = 34,
                TextAlign = HorizontalAlignment.Center,
                Margin = new Padding(0, 0, 4, 0)
            };
            txtAssigned.Leave += (s, e) => CommitIfInteractive(() => _coordinator!.SetAssignedAbilityScore(ability, txtAssigned.Text));
            txtAssigned.KeyDown += CreateEnterCommitHandler(() => _coordinator!.SetAssignedAbilityScore(ability, txtAssigned.Text));

            var lblRacial = new Label {
                Name = $"lblRacial{ability}",
                AutoSize = true,
                MinimumSize = new Size(20, 0),
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(105, 95, 82),
                Font = AppFonts.Scala(8.5f, FontStyle.Regular),
                Margin = new Padding(0, 0, 4, 0)
            };

            var lblTotal = new Label {
                Name = $"lblTotal{ability}",
                AutoSize = true,
                MinimumSize = new Size(22, 0),
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 31, 26),
                Margin = new Padding(0)
            };

            _assignedBoxes[ability] = txtAssigned;
            _racialLabels[ability] = lblRacial;
            _totalLabels[ability] = lblTotal;

            cell.Controls.Add(lblName, 0, 0);
            cell.Controls.Add(txtAssigned, 1, 0);
            cell.Controls.Add(lblRacial, 2, 0);
            cell.Controls.Add(lblTotal, 3, 0);
            return cell;
        }

        private static Label CreateFieldLabel(string text) {
            return new Label {
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(84, 76, 66),
                Margin = new Padding(0, 0, 4, 0)
            };
        }

        private static TextBox CreateTextBox(string name) {
            return new TextBox {
                Name = name,
                Dock = DockStyle.Fill,
                Margin = new Padding(2, 2, 8, 2)
            };
        }
    }
}
