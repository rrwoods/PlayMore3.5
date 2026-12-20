using System;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;

namespace PlayMore35.UI {
    public class XpOverlayControl : UserControl, IMessageFilter {
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_NCLBUTTONDOWN = 0x00A1;

        private const int HORIZONTAL_PADDING = 12;
        private const int CHROME_HEIGHT = 76;

        private readonly TabularLedgerPanel _ledgerPanel;
        private readonly DateOverridePicker _dtpRealDate;
        private readonly TextBox _txtDescription;
        private readonly TextBox _txtXp;
        private readonly Button _btnAddXp;
        private readonly Label _lblTotalCaption;
        private readonly Label _lblTotalValue;

        private CharacterTabCoordinator? _coordinator;
        private Control? _toggleExclusionControl;
        private bool _messageFilterInstalled;
        private bool _isRefreshing;

        public int RowCount => _ledgerPanel.ViewModel.RowCount;
        public TabularLedgerPanel LedgerPanel => _ledgerPanel;
        public DateOverridePicker DatePicker => _dtpRealDate;
        public string TotalExperienceText => _lblTotalValue.Text;

        public event EventHandler? OverlayVisibilityChanged;

        public XpOverlayControl() {
            SuspendLayout();

            Name = "xpOverlayControl";
            Font = AppFonts.Default;
            Width = TabularLedgerPanel.BASELINE_WIDTH + HORIZONTAL_PADDING * 2;
            Height = TabularLedgerPanel.MIN_THREE_ROW_HEIGHT + CHROME_HEIGHT;
            BackColor = CharacterTabPalette.BgCanvas;
            BorderStyle = BorderStyle.None;
            Visible = false;
            Anchor = AnchorStyles.Top | AnchorStyles.Left;

            _ledgerPanel = new TabularLedgerPanel {
                Name = "ledgerXp",
                Location = new Point(HORIZONTAL_PADDING, 10),
                Size = new Size(TabularLedgerPanel.BASELINE_WIDTH, TabularLedgerPanel.MIN_THREE_ROW_HEIGHT),
                AmountColumnHeader = "XP"
            };
            _ledgerPanel.ViewModel.EntriesChanged += OnLedgerEntriesChanged;

            _dtpRealDate = new DateOverridePicker {
                Name = "dtpRealDate",
                Font = AppFonts.Scala(8.75f, FontStyle.Regular)
            };

            _txtDescription = new TextBox {
                Name = "txtDescription",
                TextAlign = HorizontalAlignment.Right,
                BackColor = CharacterTabPalette.BgInput,
                ForeColor = CharacterTabPalette.Ink,
                Height = 22
            };
            _txtDescription.KeyDown += OnInputKeyDown;

            _txtXp = new TextBox {
                Name = "txtXp",
                TextAlign = HorizontalAlignment.Center,
                BackColor = CharacterTabPalette.BgInput,
                ForeColor = CharacterTabPalette.Ink,
                Height = 22
            };
            _txtXp.KeyDown += OnInputKeyDown;

            _btnAddXp = new Button {
                Name = "btnAddXp",
                Text = "+",
                Size = new Size(25, 22),
                FlatStyle = FlatStyle.Flat,
                BackColor = CharacterTabPalette.BgTint,
                ForeColor = CharacterTabPalette.Ink,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnAddXp.FlatAppearance.BorderColor = CharacterTabPalette.RuleStrong;
            _btnAddXp.Click += (s, e) => TryAddEntry();

            _lblTotalCaption = new Label {
                Name = "lblTotalXpHeader",
                Text = "Total experience",
                AutoSize = true,
                Font = AppFonts.Scala(8.75f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.InkMuted
            };

            _lblTotalValue = new Label {
                Name = "lblTotalXpValue",
                Text = "0",
                Size = new Size(TabularLedgerPanel.COL_AMOUNT_WIDTH, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                ForeColor = CharacterTabPalette.Steel
            };

            Controls.Add(_ledgerPanel);
            Controls.Add(_dtpRealDate);
            Controls.Add(_txtDescription);
            Controls.Add(_txtXp);
            Controls.Add(_btnAddXp);
            Controls.Add(_lblTotalCaption);
            Controls.Add(_lblTotalValue);

            LayoutChildControls();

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
                RefreshEntries();
            }
        }

        public void SetToggleExclusionControl(Control? control) {
            _toggleExclusionControl = control;
        }

        public void ShowOverlay() {
            RefreshEntries();
            Visible = true;
            BringToFront();
        }

        public void Dismiss() {
            Visible = false;
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            using var borderPen = new Pen(CharacterTabPalette.RuleStrong, 1f);
            e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

            using var topAccent = new SolidBrush(CharacterTabPalette.Crimson);
            e.Graphics.FillRectangle(topAccent, 0, 0, Width, 2);
        }

        protected override void OnVisibleChanged(EventArgs e) {
            base.OnVisibleChanged(e);
            if (Visible && !DesignMode) {
                InstallMessageFilter();
            } else {
                RemoveMessageFilter();
            }
            OverlayVisibilityChanged?.Invoke(this, EventArgs.Empty);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
            if (Visible && keyData == Keys.Escape) {
                Dismiss();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                RemoveMessageFilter();
                _ledgerPanel.ViewModel.EntriesChanged -= OnLedgerEntriesChanged;
                if (_coordinator != null) {
                    _coordinator.RefreshRequested -= OnRefreshRequested;
                }
            }
            base.Dispose(disposing);
        }

        bool IMessageFilter.PreFilterMessage(ref Message m) {
            if (!Visible || IsDisposed) {
                return false;
            }

            if (m.Msg == WM_KEYDOWN) {
                var key = (Keys)(int)m.WParam;
                if (key == Keys.Escape) {
                    Dismiss();
                    return true;
                }
                return false;
            }

            if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_RBUTTONDOWN || m.Msg == WM_MBUTTONDOWN || m.Msg == WM_NCLBUTTONDOWN) {
                if (IsHandleOrDescendant(this, m.HWnd)) {
                    return false;
                }
                if (_toggleExclusionControl != null && IsHandleOrDescendant(_toggleExclusionControl, m.HWnd)) {
                    return false;
                }
                if (IsToolStripDropDownOrCalendar(m.HWnd)) {
                    return false;
                }
                Dismiss();
                return false;
            }

            return false;
        }

        private void InstallMessageFilter() {
            if (!_messageFilterInstalled) {
                Application.AddMessageFilter(this);
                _messageFilterInstalled = true;
            }
        }

        private void RemoveMessageFilter() {
            if (_messageFilterInstalled) {
                Application.RemoveMessageFilter(this);
                _messageFilterInstalled = false;
            }
        }

        private static bool IsHandleOrDescendant(Control root, IntPtr hwnd) {
            if (hwnd == IntPtr.Zero || !root.IsHandleCreated) {
                return false;
            }
            Control? current = Control.FromHandle(hwnd);
            while (current != null) {
                if (ReferenceEquals(current, root)) {
                    return true;
                }
                current = current.Parent;
            }
            return false;
        }

        private static bool IsToolStripDropDownOrCalendar(IntPtr hwnd) {
            if (hwnd == IntPtr.Zero) {
                return false;
            }
            Control? current = Control.FromHandle(hwnd);
            while (current != null) {
                if (current is ToolStripDropDown || current is MonthCalendar) {
                    return true;
                }
                current = current.Parent;
            }
            return false;
        }

        private void OnRefreshRequested(RefreshScope scope) {
            if (scope == RefreshScope.XpOnly || scope == RefreshScope.CharacterState) {
                RefreshEntries();
            }
        }

        private void OnLedgerEntriesChanged(object? sender, EventArgs e) {
            if (_isRefreshing || _coordinator?.Session == null) {
                return;
            }
            _lblTotalValue.Text = _ledgerPanel.ViewModel.FormattedTotal;
            UpdateDynamicSize();
            _coordinator.NotifySessionChanged(RefreshScope.XpOnly);
        }

        private void RefreshEntries() {
            if (_coordinator?.Session == null) {
                return;
            }

            _isRefreshing = true;
            try {
                _ledgerPanel.ViewModel.BindSession(_coordinator.Session, LedgerKind.Xp);
                _lblTotalValue.Text = _ledgerPanel.ViewModel.FormattedTotal;
                UpdateDynamicSize();
            } finally {
                _isRefreshing = false;
            }
        }

        private void UpdateDynamicSize() {
            int entryCount = _ledgerPanel.ViewModel.RowCount;
            int desiredLedgerRows = Math.Max(3, entryCount + 3);
            int desiredLedgerHeight = TabularLedgerPanel.HEADER_HEIGHT + desiredLedgerRows * TabularLedgerPanel.ROW_HEIGHT;
            int desiredTotalHeight = desiredLedgerHeight + CHROME_HEIGHT;

            int screenHeight = Screen.FromControl(this).WorkingArea.Height;
            int maxOverlayHeight = Math.Max(TabularLedgerPanel.MIN_THREE_ROW_HEIGHT + CHROME_HEIGHT, screenHeight - 200);
            int finalHeight = Math.Min(desiredTotalHeight, maxOverlayHeight);

            Height = finalHeight;
            _ledgerPanel.Height = Math.Max(TabularLedgerPanel.MIN_THREE_ROW_HEIGHT, finalHeight - CHROME_HEIGHT);
            LayoutChildControls();
        }

        private void LayoutChildControls() {
            int inputTop = _ledgerPanel.Bottom + 6;
            _btnAddXp.Location = new Point(_ledgerPanel.Right - _btnAddXp.Width, inputTop);
            _ledgerPanel.AlignInputControls(_dtpRealDate, _txtDescription, _txtXp, _btnAddXp);

            _dtpRealDate.Top = inputTop + 2;
            _txtDescription.Top = inputTop;
            _txtXp.Top = inputTop;

            int totalTop = inputTop + 28;
            _lblTotalValue.Location = new Point(_txtXp.Left, totalTop);
            _lblTotalCaption.Location = new Point(
                Math.Max(HORIZONTAL_PADDING, _lblTotalValue.Left - _lblTotalCaption.PreferredWidth - 10),
                totalTop + 1);
        }

        private void OnInputKeyDown(object? sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Enter) {
                e.SuppressKeyPress = true;
                e.Handled = true;
                TryAddEntry();
            }
        }

        private void TryAddEntry() {
            if (_coordinator?.Session == null) {
                return;
            }
            if (_coordinator.TryAddXpSession(_txtXp.Text, _txtDescription.Text, _dtpRealDate.SelectedDate)) {
                _txtXp.BackColor = CharacterTabPalette.BgInput;
                _txtDescription.Text = "";
                _txtXp.Text = "";
                _dtpRealDate.Reset();
                _txtDescription.Focus();
            } else {
                _txtXp.BackColor = Color.MistyRose;
            }
        }
    }
}
