using System;
using System.Drawing;
using System.Windows.Forms;

namespace PlayMore35.UI {
    public class XpHeaderStrip : UserControl {
        private readonly Label _lblXpCaption;
        private readonly Label _lblTotalXp;
        private readonly Label _lblLatestSession;
        private readonly Button _btnLedgerToggle;

        private CharacterTabCoordinator? _coordinator;
        private bool _isExpanded;

        public event EventHandler? LedgerToggleClicked;

        public Control ToggleControl => _btnLedgerToggle;
        public string TotalXpText => _lblTotalXp.Text;
        public string LatestSessionText => _lblLatestSession.Text;
        public string ToggleButtonText => _btnLedgerToggle.Text;

        public bool IsExpanded {
            get => _isExpanded;
            set {
                if (_isExpanded != value) {
                    _isExpanded = value;
                    UpdateTogglePresentation();
                }
            }
        }

        public XpHeaderStrip() {
            SuspendLayout();

            Font = AppFonts.Default;
            Height = 40;
            Width = 400;
            BackColor = CharacterTabPalette.BgTint;
            Padding = new Padding(10, 6, 10, 6);
            Cursor = Cursors.Hand;

            var layout = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // XP
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Total
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f)); // Latest note
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Toggle btn

            _lblXpCaption = new Label {
                Text = "XP",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(8f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.InkMuted,
                Margin = new Padding(0, 1, 6, 0)
            };

            _lblTotalXp = new Label {
                Name = "lblXpStripTotal",
                Text = "0",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Steel,
                Margin = new Padding(0, 0, 8, 0)
            };

            _lblLatestSession = new Label {
                Name = "lblXpStripLatest",
                Text = "",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                ForeColor = CharacterTabPalette.InkMuted,
                Margin = new Padding(0, 1, 6, 0)
            };

            _btnLedgerToggle = new Button {
                Name = "btnLedgerToggle",
                Text = "▾ Ledger (0)",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlatStyle = FlatStyle.Flat,
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Crimson,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                Padding = new Padding(2, 0, 2, 0),
                Margin = new Padding(0)
            };
            _btnLedgerToggle.FlatAppearance.BorderSize = 0;
            _btnLedgerToggle.FlatAppearance.MouseOverBackColor = CharacterTabPalette.BgDeep;
            _btnLedgerToggle.Click += (s, e) => LedgerToggleClicked?.Invoke(this, EventArgs.Empty);

            layout.Controls.Add(_lblXpCaption, 0, 0);
            layout.Controls.Add(_lblTotalXp, 1, 0);
            layout.Controls.Add(_lblLatestSession, 2, 0);
            layout.Controls.Add(_btnLedgerToggle, 3, 0);

            Controls.Add(layout);

            // Forward clicks on labels/layout to toggle as well (prototype clicks whole header row).
            layout.Click += OnStripClicked;
            _lblXpCaption.Click += OnStripClicked;
            _lblTotalXp.Click += OnStripClicked;
            _lblLatestSession.Click += OnStripClicked;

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
                RefreshDisplay();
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
            using var pen = new Pen(CharacterTabPalette.RuleStrong, 1f);
            e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            e.Graphics.DrawLine(pen, Width - 1, 0, Width - 1, Height);
        }

        private void OnStripClicked(object? sender, EventArgs e) {
            LedgerToggleClicked?.Invoke(this, EventArgs.Empty);
        }

        private void OnRefreshRequested(RefreshScope scope) {
            if (scope == RefreshScope.XpOnly || scope == RefreshScope.CharacterState) {
                RefreshDisplay();
            }
        }

        private void RefreshDisplay() {
            if (_coordinator?.Session == null) {
                return;
            }
            _lblTotalXp.Text = $"{_coordinator.TotalExperience:#,##0}";
            _lblLatestSession.Text = _coordinator.LatestXpSessionSummary;
            UpdateTogglePresentation();
        }

        private void UpdateTogglePresentation() {
            int count = _coordinator?.XpSessions.Count ?? 0;
            _btnLedgerToggle.Text = _isExpanded ? "▴ Ledger" : $"▾ Ledger ({count})";
            _lblLatestSession.Visible = !_isExpanded && !string.IsNullOrEmpty(_lblLatestSession.Text);
        }
    }
}
