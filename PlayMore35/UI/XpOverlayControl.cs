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

        private const int COL_GAMETIME_WIDTH = 112;
        private const int COL_REALDATE_WIDTH = 88;
        private const int COL_DESC_WIDTH = 220;
        private const int COL_XP_WIDTH = 66;
        private const int COL_DELETE_WIDTH = 24;
        private const int ROW_HEIGHT = 24;

        private readonly Label _lblTitle;
        private readonly Label _lblSummary;
        private readonly Button _btnClose;
        private readonly Panel _rowsPanel;
        private readonly Label _lblCurrentGameTime;
        private readonly DateTimePicker _dtpRealDate;
        private readonly TextBox _txtDescription;
        private readonly TextBox _txtXp;
        private readonly Button _btnAddXp;

        private CharacterTabCoordinator? _coordinator;
        private Control? _toggleExclusionControl;
        private bool _isDatePickerDroppedDown;
        private bool _messageFilterInstalled;

        public int RowCount => _rowsPanel.Controls.Count;

        public XpOverlayControl() {
            SuspendLayout();

            Name = "xpOverlayControl";
            Font = AppFonts.Default;
            Size = new Size(560, 290);
            BackColor = Color.FromArgb(250, 248, 243);
            BorderStyle = BorderStyle.FixedSingle;
            Padding = new Padding(8);
            Visible = false;
            Anchor = AnchorStyles.Top | AnchorStyles.Left;

            var rootLayout = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Header
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Column headers
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // Rows
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Add bar

            // Header bar
            var headerBar = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 6)
            };
            headerBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            headerBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            headerBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _lblTitle = new Label {
                Text = "XP Session Log",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(42, 36, 28),
                Margin = new Padding(0, 2, 10, 0)
            };

            _lblSummary = new Label {
                Name = "lblXpSummary",
                Text = "",
                AutoSize = true,
                Anchor = AnchorStyles.Right,
                Font = AppFonts.Scala(8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(92, 82, 70),
                Margin = new Padding(0, 3, 8, 0)
            };

            _btnClose = new Button {
                Name = "btnClose",
                Text = "×",
                Size = new Size(24, 22),
                FlatStyle = FlatStyle.Flat,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(72, 64, 54),
                BackColor = Color.FromArgb(240, 235, 224),
                Cursor = Cursors.Hand,
                Margin = new Padding(0)
            };
            _btnClose.FlatAppearance.BorderColor = Color.FromArgb(196, 186, 168);
            _btnClose.Click += (s, e) => Dismiss();

            headerBar.Controls.Add(_lblTitle, 0, 0);
            headerBar.Controls.Add(_lblSummary, 1, 0);
            headerBar.Controls.Add(_btnClose, 2, 0);

            // Column headers
            var columnHeaderPanel = new Panel {
                Dock = DockStyle.Fill,
                Height = 20,
                Margin = new Padding(0, 0, 0, 2),
                BackColor = Color.FromArgb(238, 233, 221)
            };
            Font colHeaderFont = AppFonts.Scala(8f, FontStyle.Bold);
            int x = 4;
            columnHeaderPanel.Controls.Add(CreateColumnLabel("In-Game Time", x, COL_GAMETIME_WIDTH, colHeaderFont, ContentAlignment.MiddleLeft));
            x += COL_GAMETIME_WIDTH + 4;
            columnHeaderPanel.Controls.Add(CreateColumnLabel("Real-World Date", x, COL_REALDATE_WIDTH, colHeaderFont, ContentAlignment.MiddleLeft));
            x += COL_REALDATE_WIDTH + 4;
            columnHeaderPanel.Controls.Add(CreateColumnLabel("Description", x, COL_DESC_WIDTH, colHeaderFont, ContentAlignment.MiddleLeft));
            x += COL_DESC_WIDTH + 4;
            columnHeaderPanel.Controls.Add(CreateColumnLabel("XP", x, COL_XP_WIDTH, colHeaderFont, ContentAlignment.MiddleRight));

            // Scrollable rows panel
            _rowsPanel = new Panel {
                Name = "pnlXpRows",
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, 0, 6)
            };

            // Add entry bar
            var addBar = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 5,
                RowCount = 1,
                Margin = new Padding(0)
            };
            addBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, COL_GAMETIME_WIDTH));
            addBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, COL_REALDATE_WIDTH + 10));
            addBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            addBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, COL_XP_WIDTH));
            addBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _lblCurrentGameTime = new Label {
                Name = "lblCurrentGameTime",
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = AppFonts.Scala(8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(95, 86, 74),
                Margin = new Padding(2, 2, 4, 2)
            };

            _dtpRealDate = new DateTimePicker {
                Name = "dtpRealDate",
                Format = DateTimePickerFormat.Short,
                Dock = DockStyle.Fill,
                Value = DateTime.Today,
                Margin = new Padding(0, 2, 4, 2)
            };
            _dtpRealDate.DropDown += (s, e) => _isDatePickerDroppedDown = true;
            _dtpRealDate.CloseUp += (s, e) => _isDatePickerDroppedDown = false;

            _txtDescription = new TextBox {
                Name = "txtDescription",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 4, 2)
            };
            _txtDescription.KeyDown += OnInputKeyDown;

            _txtXp = new TextBox {
                Name = "txtXp",
                Dock = DockStyle.Fill,
                TextAlign = HorizontalAlignment.Right,
                Margin = new Padding(0, 2, 4, 2)
            };
            _txtXp.KeyDown += OnInputKeyDown;

            _btnAddXp = new Button {
                Name = "btnAddXp",
                Text = "Add",
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(234, 228, 214),
                ForeColor = Color.FromArgb(42, 36, 28),
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 1, 0, 1)
            };
            _btnAddXp.FlatAppearance.BorderColor = Color.FromArgb(184, 173, 152);
            _btnAddXp.Click += (s, e) => TryAddEntry();

            addBar.Controls.Add(_lblCurrentGameTime, 0, 0);
            addBar.Controls.Add(_dtpRealDate, 1, 0);
            addBar.Controls.Add(_txtDescription, 2, 0);
            addBar.Controls.Add(_txtXp, 3, 0);
            addBar.Controls.Add(_btnAddXp, 4, 0);

            rootLayout.Controls.Add(headerBar, 0, 0);
            rootLayout.Controls.Add(columnHeaderPanel, 0, 1);
            rootLayout.Controls.Add(_rowsPanel, 0, 2);
            rootLayout.Controls.Add(addBar, 0, 3);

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

        protected override void OnVisibleChanged(EventArgs e) {
            base.OnVisibleChanged(e);
            if (Visible && !DesignMode) {
                InstallMessageFilter();
            } else {
                _isDatePickerDroppedDown = false;
                RemoveMessageFilter();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
            if (Visible && keyData == Keys.Escape && !_isDatePickerDroppedDown) {
                Dismiss();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                RemoveMessageFilter();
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
                if (key == Keys.Escape && !_isDatePickerDroppedDown) {
                    Dismiss();
                    return true;
                }
                return false;
            }

            if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_RBUTTONDOWN || m.Msg == WM_MBUTTONDOWN || m.Msg == WM_NCLBUTTONDOWN) {
                if (_isDatePickerDroppedDown) {
                    return false;
                }
                if (IsHandleOrDescendant(this, m.HWnd)) {
                    return false;
                }
                if (_toggleExclusionControl != null && IsHandleOrDescendant(_toggleExclusionControl, m.HWnd)) {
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

        private void OnRefreshRequested(RefreshScope scope) {
            if (scope == RefreshScope.XpOnly || scope == RefreshScope.CharacterState) {
                RefreshEntries();
            }
        }

        private void RefreshEntries() {
            if (_coordinator?.Session == null) {
                return;
            }

            _lblSummary.Text = _coordinator.XpPillText;
            _lblCurrentGameTime.Text = LedgerFormatters.FormatGameTime(_coordinator.CurrentGameTime);

            var entries = _coordinator.XpSessions;
            _rowsPanel.SuspendLayout();
            try {
                _rowsPanel.AutoScrollPosition = Point.Empty;
                _rowsPanel.AutoScroll = false;
                _rowsPanel.Controls.Clear();

                int y = 2;
                foreach (XpSessionEntry entry in entries) {
                    var row = CreateEntryRow(entry, y);
                    _rowsPanel.Controls.Add(row);
                    y += ROW_HEIGHT;
                }

                _rowsPanel.AutoScroll = true;
            } finally {
                _rowsPanel.ResumeLayout(true);
            }
        }

        private Control CreateEntryRow(XpSessionEntry entry, int y) {
            var row = new Panel {
                Location = new Point(0, y),
                Size = new Size(Math.Max(500, _rowsPanel.ClientSize.Width - 4), ROW_HEIGHT),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Font rowFont = AppFonts.Scala(8.5f, FontStyle.Regular);
            int x = 4;

            string gameTimeText = LedgerFormatters.FormatGameTime(_coordinator!.GetGameTimeAtRound(entry.GameRound));
            row.Controls.Add(CreateColumnLabel(gameTimeText, x, COL_GAMETIME_WIDTH, rowFont, ContentAlignment.MiddleLeft));
            x += COL_GAMETIME_WIDTH + 4;

            string realDateText = LedgerFormatters.FormatRealDate(entry.RealDate);
            row.Controls.Add(CreateColumnLabel(realDateText, x, COL_REALDATE_WIDTH, rowFont, ContentAlignment.MiddleLeft));
            x += COL_REALDATE_WIDTH + 4;

            row.Controls.Add(CreateColumnLabel(entry.Description, x, COL_DESC_WIDTH, rowFont, ContentAlignment.MiddleLeft));
            x += COL_DESC_WIDTH + 4;

            row.Controls.Add(CreateColumnLabel(LedgerFormatters.FormatXpAmount(entry.Xp), x, COL_XP_WIDTH, rowFont, ContentAlignment.MiddleRight));
            x += COL_XP_WIDTH + 4;

            var btnDelete = new Button {
                Name = "btnDeleteXpRow",
                Text = "×",
                Location = new Point(x, 2),
                Size = new Size(COL_DELETE_WIDTH, ROW_HEIGHT - 4),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(140, 50, 50),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                Tag = entry
            };
            btnDelete.FlatAppearance.BorderSize = 0;
            btnDelete.Click += (s, e) => _coordinator?.RemoveXpSession(entry);
            row.Controls.Add(btnDelete);

            return row;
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
            if (_coordinator.TryAddXpSession(_txtXp.Text, _txtDescription.Text, _dtpRealDate.Value)) {
                _txtXp.BackColor = SystemColors.Window;
                _txtDescription.Text = "";
                _txtXp.Text = "";
                _dtpRealDate.Value = DateTime.Today;
                _txtDescription.Focus();
            } else {
                _txtXp.BackColor = Color.MistyRose;
            }
        }

        private static Label CreateColumnLabel(
            string text,
            int x,
            int width,
            Font font,
            ContentAlignment alignment
        ) {
            return new Label {
                Text = text,
                Location = new Point(x, 2),
                Size = new Size(width, ROW_HEIGHT - 4),
                Font = font,
                TextAlign = alignment,
                AutoEllipsis = true
            };
        }
    }
}
