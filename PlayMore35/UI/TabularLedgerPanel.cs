using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;

namespace PlayMore35.UI {
    public class TabularLedgerPanel : UserControl {
        private readonly Panel headerPanel;
        private readonly Panel bodyPanel;
        private readonly Label lblHeaderGameTime;
        private readonly Label lblHeaderRealDate;
        private readonly Label lblHeaderDesc;
        private readonly Label lblHeaderAmount;
        private readonly List<LedgerRowControl> rows = new List<LedgerRowControl>();
        private LedgerRowControl selectedRow;

        public TabularLedgerViewModel ViewModel { get; }

        public const int COL_GAMETIME_LEFT = 0;
        public const int COL_GAMETIME_WIDTH = 115;
        public const int COL_REALDATE_LEFT = COL_GAMETIME_LEFT + COL_GAMETIME_WIDTH + 5;
        public const int COL_REALDATE_WIDTH = 110;
        public const int COL_DESC_LEFT = COL_REALDATE_LEFT + COL_REALDATE_WIDTH + 5;
        public const int COL_DESC_WIDTH = 300;
        public const int COL_AMOUNT_WIDTH = 78;
        public const int BASELINE_AMOUNT_LEFT = COL_DESC_LEFT + COL_DESC_WIDTH + 6;
        public const int BASELINE_WIDTH = BASELINE_AMOUNT_LEFT + COL_AMOUNT_WIDTH + 31;
        public const int HEADER_HEIGHT = 22;
        public const int ROW_HEIGHT = 20;
        public const int MIN_THREE_ROW_HEIGHT = HEADER_HEIGHT + 3 * ROW_HEIGHT;

        public bool IsOverflow => (HEADER_HEIGHT + rows.Count * ROW_HEIGHT) > ClientSize.Height;

        public string AmountColumnHeader {
            get => ViewModel.AmountHeader;
            set => ViewModel.AmountHeader = value;
        }

        public int HeaderTop => headerPanel.Top;

        public int BodyTop => bodyPanel.Top;

        public int VerticalScrollValue => bodyPanel.VerticalScroll.Value;

        public LedgerRowControl? GetRow(int index) => index >= 0 && index < rows.Count ? rows[index] : null;

        public void AlignInputControls(Control datePicker, Control descInput, Control amountInput, Control addButton) {
            Width = BASELINE_WIDTH;
            Left = addButton.Right - BASELINE_WIDTH;

            datePicker.Left = Left + COL_REALDATE_LEFT;

            descInput.Left = Left + COL_DESC_LEFT;
            descInput.Width = COL_DESC_WIDTH;

            amountInput.Left = Left + BASELINE_AMOUNT_LEFT;
            amountInput.Width = COL_AMOUNT_WIDTH;
        }

        public void UpdateVerticalBounds(int minTop, int bottom) {
            int height = Math.Max(MIN_THREE_ROW_HEIGHT, bottom - minTop);
            int top = bottom - height;
            SetBounds(Left, top, Width, height);
        }

        public TabularLedgerPanel() : this(new TabularLedgerViewModel()) { }

        public TabularLedgerPanel(TabularLedgerViewModel viewModel) {
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            DoubleBuffered = true;
            ResizeRedraw = true;
            Font = AppFonts.Default;
            BackColor = Color.Transparent;
            BorderStyle = BorderStyle.None;

            headerPanel = new Panel {
                Height = HEADER_HEIGHT,
                BackColor = Color.Transparent,
                BorderStyle = BorderStyle.None
            };

            Font headerFont = AppFonts.Scala(AppFonts.DefaultSize, FontStyle.Bold);

            lblHeaderGameTime = new Label {
                Text = ViewModel.GameTimeHeader,
                Location = new Point(COL_GAMETIME_LEFT, 2),
                Size = new Size(COL_GAMETIME_WIDTH, 18),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = headerFont
            };

            lblHeaderRealDate = new Label {
                Text = ViewModel.RealDateHeader,
                Location = new Point(COL_REALDATE_LEFT, 2),
                Size = new Size(COL_REALDATE_WIDTH, 18),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = headerFont
            };

            lblHeaderDesc = new Label {
                Text = ViewModel.DescriptionHeader,
                Location = new Point(COL_DESC_LEFT, 2),
                Size = new Size(COL_DESC_WIDTH, 18),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = headerFont
            };

            lblHeaderAmount = new Label {
                Text = ViewModel.AmountHeader,
                Location = new Point(BASELINE_AMOUNT_LEFT, 2),
                Size = new Size(COL_AMOUNT_WIDTH, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = headerFont
            };

            headerPanel.Controls.Add(lblHeaderGameTime);
            headerPanel.Controls.Add(lblHeaderRealDate);
            headerPanel.Controls.Add(lblHeaderDesc);
            headerPanel.Controls.Add(lblHeaderAmount);

            bodyPanel = new Panel {
                AutoScroll = false,
                BackColor = Color.Transparent,
                BorderStyle = BorderStyle.None
            };

            Controls.Add(bodyPanel);
            Controls.Add(headerPanel);

            ViewModel.ColumnHeadersChanged += (s, e) => {
                lblHeaderGameTime.Text = ViewModel.GameTimeHeader;
                lblHeaderRealDate.Text = ViewModel.RealDateHeader;
                lblHeaderDesc.Text = ViewModel.DescriptionHeader;
                lblHeaderAmount.Text = ViewModel.AmountHeader;
            };

            ViewModel.EntriesChanged += (s, e) => SyncRowsFromViewModel();
            ViewModel.SelectionChanged += (s, e) => SyncSelectionFromViewModel();

            UpdateLayout();
        }

        private void SyncRowsFromViewModel() {
            if (bodyPanel.AutoScroll) {
                bodyPanel.AutoScrollPosition = new Point(0, 0);
                bodyPanel.AutoScroll = false;
            }

            bodyPanel.SuspendLayout();
            bodyPanel.Controls.Clear();
            rows.Clear();
            selectedRow = null;

            int currentY = 0;
            for (int i = 0; i < ViewModel.Rows.Count; i++) {
                var rowVm = ViewModel.Rows[i];
                int rowIndex = i;
                var row = new LedgerRowControl(rowVm) {
                    Location = new Point(0, currentY),
                    Height = ROW_HEIGHT
                };

                if (rowVm.DeleteAction != null) {
                    var contextMenu = new ContextMenuStrip();
                    var deleteItem = new ToolStripMenuItem($"Delete {rowVm.DescriptionText}");
                    deleteItem.Click += (s, ev) => rowVm.Delete();
                    contextMenu.Items.Add(deleteItem);
                    row.ContextMenuStrip = contextMenu;
                }

                row.RowSelected += (s, ev) => ViewModel.SelectedIndex = rowIndex;

                if (rowVm.IsSelected) {
                    selectedRow = row;
                    row.IsSelected = true;
                }

                rows.Add(row);
                bodyPanel.Controls.Add(row);
                currentY += ROW_HEIGHT;
            }

            bodyPanel.ResumeLayout(true);
            UpdateLayout();
            ScrollToBottom();
        }

        private void SyncSelectionFromViewModel() {
            int selectedIndex = ViewModel.SelectedIndex;
            var targetRow = (selectedIndex >= 0 && selectedIndex < rows.Count) ? rows[selectedIndex] : null;
            if (selectedRow != targetRow) {
                if (selectedRow != null) {
                    selectedRow.IsSelected = false;
                }
                selectedRow = targetRow;
                if (selectedRow != null) {
                    selectedRow.IsSelected = true;
                }
            }
        }

        protected override void OnResize(EventArgs e) {
            base.OnResize(e);
            UpdateLayout();
            if (IsOverflow) {
                ScrollToBottom();
            }
        }

        public void UpdateLayout() {
            int contentHeight = HEADER_HEIGHT + rows.Count * ROW_HEIGHT;
            int totalHeight = Math.Max(0, ClientSize.Height);
            int totalWidth = Math.Max(0, ClientSize.Width);
            bool isOverflow = contentHeight > totalHeight;

            if (!isOverflow && bodyPanel.AutoScroll) {
                bodyPanel.AutoScrollPosition = new Point(0, 0);
                bodyPanel.AutoScroll = false;
            }

            headerPanel.SuspendLayout();
            bodyPanel.SuspendLayout();
            SuspendLayout();

            if (isOverflow) {
                headerPanel.Location = new Point(0, 0);
                headerPanel.Size = new Size(totalWidth, HEADER_HEIGHT);

                bodyPanel.Location = new Point(0, HEADER_HEIGHT);
                bodyPanel.Size = new Size(totalWidth, Math.Max(0, totalHeight - HEADER_HEIGHT));
                bodyPanel.AutoScroll = true;
            } else {
                int headerTop = Math.Max(0, totalHeight - contentHeight);
                headerPanel.Location = new Point(0, headerTop);
                headerPanel.Size = new Size(totalWidth, HEADER_HEIGHT);

                int bodyTop = headerTop + HEADER_HEIGHT;
                bodyPanel.Location = new Point(0, bodyTop);
                bodyPanel.Size = new Size(totalWidth, Math.Max(0, rows.Count * ROW_HEIGHT));
                bodyPanel.AutoScroll = false;
            }

            AdjustColumns(isOverflow);

            headerPanel.ResumeLayout(true);
            bodyPanel.ResumeLayout(true);

            int scrollY = isOverflow ? bodyPanel.DisplayRectangle.Y : 0;
            for (int i = 0; i < rows.Count; i++) {
                rows[i].Location = new Point(0, i * ROW_HEIGHT + scrollY);
            }

            ResumeLayout(true);

            headerPanel.Invalidate(true);
            bodyPanel.Invalidate(true);
            Invalidate(true);
        }

        public readonly struct LedgerColumnLayout {
            public int GameTimeLeft { get; }
            public int GameTimeWidth { get; }
            public int RealDateLeft { get; }
            public int RealDateWidth { get; }
            public int DescriptionLeft { get; }
            public int DescriptionWidth { get; }
            public int AmountLeft { get; }
            public int AmountWidth { get; }

            public LedgerColumnLayout(
                int gameTimeLeft, int gameTimeWidth,
                int realDateLeft, int realDateWidth,
                int descriptionLeft, int descriptionWidth,
                int amountLeft, int amountWidth) {
                GameTimeLeft = gameTimeLeft;
                GameTimeWidth = gameTimeWidth;
                RealDateLeft = realDateLeft;
                RealDateWidth = realDateWidth;
                DescriptionLeft = descriptionLeft;
                DescriptionWidth = descriptionWidth;
                AmountLeft = amountLeft;
                AmountWidth = amountWidth;
            }
        }

        public LedgerColumnLayout GetColumnLayout() => GetColumnLayout(ClientSize.Width, IsOverflow);

        public static LedgerColumnLayout GetColumnLayout(int totalWidth, bool isOverflow) {
            if (totalWidth > 0 && totalWidth < BASELINE_WIDTH) {
                int scrollBarReserved = isOverflow ? SystemInformation.VerticalScrollBarWidth + 6 : 6;
                int usable = Math.Max(120, totalWidth - scrollBarReserved);
                const int gameW = 78;
                const int dateW = 78;
                const int amtW = 62;
                const int gap = 4;
                int realDateLeft = gameW + gap;
                int descLeft = realDateLeft + dateW + gap;
                int descWidth = Math.Max(36, usable - descLeft - amtW - gap);
                int amountLeft = descLeft + descWidth + gap;
                return new LedgerColumnLayout(0, gameW, realDateLeft, dateW, descLeft, descWidth, amountLeft, amtW);
            }

            int extraWidth = Math.Max(0, totalWidth - BASELINE_WIDTH);
            int wideAmountLeft = BASELINE_AMOUNT_LEFT + extraWidth;
            if (isOverflow) {
                int scrollBarReserved = SystemInformation.VerticalScrollBarWidth + 10;
                int maxAmountLeft = totalWidth - scrollBarReserved - COL_AMOUNT_WIDTH;
                if (wideAmountLeft > maxAmountLeft) {
                    wideAmountLeft = Math.Max(COL_DESC_LEFT + COL_DESC_WIDTH + 6, maxAmountLeft);
                }
            }

            int wideDescWidth = Math.Max(COL_DESC_WIDTH, wideAmountLeft - COL_DESC_LEFT - 6);
            return new LedgerColumnLayout(
                COL_GAMETIME_LEFT, COL_GAMETIME_WIDTH,
                COL_REALDATE_LEFT, COL_REALDATE_WIDTH,
                COL_DESC_LEFT, wideDescWidth,
                wideAmountLeft, COL_AMOUNT_WIDTH);
        }

        private void AdjustColumns(bool isOverflow) {
            int totalWidth = ClientSize.Width;
            int rowWidth = isOverflow
                ? Math.Max(0, totalWidth - SystemInformation.VerticalScrollBarWidth)
                : totalWidth;

            var layout = GetColumnLayout(totalWidth, isOverflow);

            lblHeaderGameTime.Left = layout.GameTimeLeft;
            lblHeaderGameTime.Width = layout.GameTimeWidth;
            lblHeaderRealDate.Left = layout.RealDateLeft;
            lblHeaderRealDate.Width = layout.RealDateWidth;
            lblHeaderDesc.Left = layout.DescriptionLeft;
            lblHeaderDesc.Width = layout.DescriptionWidth;
            lblHeaderAmount.Left = layout.AmountLeft;
            lblHeaderAmount.Width = layout.AmountWidth;

            foreach (var row in rows) {
                row.Width = rowWidth;
                row.AdjustLayout(
                    layout.GameTimeLeft, layout.GameTimeWidth,
                    layout.RealDateLeft, layout.RealDateWidth,
                    layout.DescriptionLeft, layout.DescriptionWidth,
                    layout.AmountLeft, layout.AmountWidth);
            }
        }

        public void SetEntries<T>(
            IEnumerable<T> items,
            Func<T, DateTime> getGameTime,
            Func<T, DateTime> getRealDate,
            Func<T, string> getDescription,
            Func<T, string> getAmountText,
            Action<T>? onDelete,
            Func<T, decimal>? getNumericAmount = null
        ) {
            ViewModel.SetEntries(items, getGameTime, getRealDate, getDescription, getAmountText, onDelete, getNumericAmount);
        }

        protected override void OnVisibleChanged(EventArgs e) {
            base.OnVisibleChanged(e);
            if (Visible) {
                UpdateLayout();
                ScrollToBottom();
            }
        }

        public void ScrollToBottom() {
            if (!IsOverflow || !bodyPanel.AutoScroll || bodyPanel.Controls.Count == 0) {
                return;
            }
            var lastControl = bodyPanel.Controls[bodyPanel.Controls.Count - 1];
            bodyPanel.ScrollControlIntoView(lastControl);
            try {
                bodyPanel.AutoScrollPosition = new Point(0, Math.Max(0, bodyPanel.DisplayRectangle.Height));
            } catch { }
            int scrollY = bodyPanel.DisplayRectangle.Y;
            for (int i = 0; i < rows.Count; i++) {
                rows[i].Location = new Point(0, i * ROW_HEIGHT + scrollY);
            }
        }
    }

    public class LedgerRowControl : Panel {
        private readonly Label lblGameTime;
        private readonly Label lblRealDate;
        private readonly Label lblDescription;
        private readonly Label lblAmount;
        private bool isSelected = false;
        private bool isHovered = false;

        private static readonly Color HoverColor = Color.FromArgb(240, 244, 250);
        private static readonly Color SelectedColor = Color.FromArgb(228, 238, 248);
        private static readonly Color NormalColor = Color.Transparent;

        public event EventHandler RowSelected;

        public bool IsSelected {
            get => isSelected;
            set {
                isSelected = value;
                UpdateAppearance();
            }
        }

        public LedgerRowControl(TabularLedgerRowViewModel viewModel) {
            if (viewModel == null) throw new ArgumentNullException(nameof(viewModel));
            DoubleBuffered = true;
            BackColor = NormalColor;
            BorderStyle = BorderStyle.None;

            lblGameTime = new Label {
                Text = viewModel.GameTimeText,
                Location = new Point(TabularLedgerPanel.COL_GAMETIME_LEFT, 1),
                Size = new Size(TabularLedgerPanel.COL_GAMETIME_WIDTH, 18),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };

            lblRealDate = new Label {
                Text = viewModel.RealDateText,
                Location = new Point(TabularLedgerPanel.COL_REALDATE_LEFT, 1),
                Size = new Size(TabularLedgerPanel.COL_REALDATE_WIDTH, 18),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };

            lblDescription = new Label {
                Text = viewModel.DescriptionText,
                Location = new Point(TabularLedgerPanel.COL_DESC_LEFT, 1),
                Size = new Size(TabularLedgerPanel.COL_DESC_WIDTH, 18),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };

            lblAmount = new Label {
                Text = viewModel.AmountText,
                Location = new Point(TabularLedgerPanel.BASELINE_AMOUNT_LEFT, 1),
                Size = new Size(TabularLedgerPanel.COL_AMOUNT_WIDTH, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };

            Controls.Add(lblGameTime);
            Controls.Add(lblRealDate);
            Controls.Add(lblDescription);
            Controls.Add(lblAmount);

            WireEvents(this);
            WireEvents(lblGameTime);
            WireEvents(lblRealDate);
            WireEvents(lblDescription);
            WireEvents(lblAmount);
        }

        public void AdjustLayout(int descWidth, int amountLeft) {
            lblDescription.Width = descWidth;
            lblAmount.Left = amountLeft;
        }

        public void AdjustLayout(
            int gameTimeLeft,
            int gameTimeWidth,
            int realDateLeft,
            int realDateWidth,
            int descLeft,
            int descWidth,
            int amountLeft,
            int amountWidth) {
            lblGameTime.Left = gameTimeLeft;
            lblGameTime.Width = gameTimeWidth;
            lblRealDate.Left = realDateLeft;
            lblRealDate.Width = realDateWidth;
            lblDescription.Left = descLeft;
            lblDescription.Width = descWidth;
            lblAmount.Left = amountLeft;
            lblAmount.Width = amountWidth;
        }

        private void WireEvents(Control ctrl) {
            ctrl.MouseEnter += (s, e) => {
                isHovered = true;
                UpdateAppearance();
            };
            ctrl.MouseLeave += (s, e) => {
                Point p = PointToClient(Cursor.Position);
                if (!ClientRectangle.Contains(p)) {
                    isHovered = false;
                    UpdateAppearance();
                }
            };
            ctrl.MouseClick += (s, e) => {
                if (e.Button == MouseButtons.Left) {
                    RowSelected?.Invoke(this, EventArgs.Empty);
                }
            };
        }

        protected override void OnContextMenuStripChanged(EventArgs e) {
            base.OnContextMenuStripChanged(e);
            lblGameTime.ContextMenuStrip = ContextMenuStrip;
            lblRealDate.ContextMenuStrip = ContextMenuStrip;
            lblDescription.ContextMenuStrip = ContextMenuStrip;
            lblAmount.ContextMenuStrip = ContextMenuStrip;
        }

        private void UpdateAppearance() {
            if (isSelected) {
                BackColor = SelectedColor;
            } else if (isHovered) {
                BackColor = HoverColor;
            } else {
                BackColor = NormalColor;
            }
        }
    }
}
