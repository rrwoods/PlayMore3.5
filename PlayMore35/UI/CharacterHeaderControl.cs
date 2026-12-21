using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PlayMore35.UI {
    public class CharacterHeaderControl : UserControl {
        private readonly TextBox txtName;
        private readonly ComboBox cboRace;
        private readonly TextBox txtAlignment;
        private readonly TextBox txtGender;
        private readonly Label lblTotalHp;

        private BuildTabCoordinator? _coordinator;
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
            BackColor = BuildTabPalette.BgTint;

            var identityPanel = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 6,
                RowCount = 2,
                Margin = new Padding(0),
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
                BackColor = BuildTabPalette.BgInput,
                ForeColor = BuildTabPalette.Ink,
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
                ForeColor = BuildTabPalette.Steel,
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

            Controls.Add(identityPanel);
            ResumeLayout(false);
            PerformLayout();
        }

        public void BindCoordinator(BuildTabCoordinator coordinator) {
            if (_coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            _coordinator.RefreshRequested += OnRefreshRequested;

            if (_coordinator.Session != null) {
                RefreshAll();
            }
        }

        protected override void Dispose(bool disposing) {
            if (disposing && _coordinator != null) {
                _coordinator.RefreshRequested -= OnRefreshRequested;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            using var pen = new Pen(BuildTabPalette.RuleStrong, 1f);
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

        private static Label CreateFieldLabel(string text) {
            return new Label {
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted,
                Margin = new Padding(0, 0, 4, 0)
            };
        }

        private static TextBox CreateTextBox(string name, FontStyle style) {
            return new TextBox {
                Name = name,
                Dock = DockStyle.Fill,
                BackColor = BuildTabPalette.BgInput,
                ForeColor = BuildTabPalette.Ink,
                Font = AppFonts.Scala(9.5f, style),
                Margin = new Padding(0, 2, 6, 0)
            };
        }
    }
}
