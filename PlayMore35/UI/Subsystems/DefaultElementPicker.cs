using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems {
    public class DefaultElementPicker : UserControl, ISubsystemElementPicker {
        public DefaultElementPickerViewModel ViewModel { get; }

        private TextBox _searchBox;
        private CheckBox _hideInvalidCheckBox;
        private ListBox _listBox;
        private Panel _detailsPanel;
        private TextBox _txtDetails;
        private bool _isSyncing;

        public event Action<SubsystemElement?>? ElementDelivered {
            add => ViewModel.ElementDelivered += value;
            remove => ViewModel.ElementDelivered -= value;
        }

        public event Action<IReadOnlyList<SubsystemElement>>? ElementsDelivered {
            add => ViewModel.ElementsDelivered += value;
            remove => ViewModel.ElementsDelivered -= value;
        }

        public Control Control => this;
        public Size PreferredPickerSize => new Size(820, 380);

        public DefaultElementPicker(ICharacterSession session, ElementPickerContext context, IEnumerable<SubsystemElement>? elements = null)
            : this(new DefaultElementPickerViewModel(session, context, elements)) {
        }

        public DefaultElementPicker(DefaultElementPickerViewModel viewModel) {
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            InitializeComponent();

            ViewModel.StateChanged += (s, e) => SyncFromViewModel();
            SyncFromViewModel();
        }

        private void InitializeComponent() {
            SuspendLayout();

            Font = AppFonts.Default;
            var topPanel = new Panel {
                Dock = DockStyle.Top,
                Height = 36
            };

            _searchBox = new TextBox {
                Location = new Point(4, 6),
                Width = 316,
                Font = AppFonts.Scala(9f)
            };
            _searchBox.TextChanged += (s, e) => {
                if (_isSyncing) return;
                ViewModel.SearchText = _searchBox.Text;
            };

            _hideInvalidCheckBox = new CheckBox {
                Text = "Hide invalid choices",
                Location = new Point(328, 8),
                AutoSize = true
            };
            _hideInvalidCheckBox.CheckedChanged += (s, e) => {
                if (_isSyncing) return;
                ViewModel.HideInvalidChoices = _hideInvalidCheckBox.Checked;
            };

            topPanel.Controls.Add(_searchBox);
            topPanel.Controls.Add(_hideInvalidCheckBox);

            _listBox = new ListBox {
                Dock = DockStyle.Left,
                Width = 320,
                IntegralHeight = false,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 20
            };
            _listBox.DrawItem += ListBox_DrawItem;
            _listBox.SelectedIndexChanged += (s, e) => {
                if (_isSyncing) return;
                ViewModel.SelectedIndex = _listBox.SelectedIndex;
            };

            _detailsPanel = new Panel {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(6),
                BackColor = SystemColors.Window
            };

            _txtDetails = new TextBox {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                BackColor = SystemColors.Window,
                TabStop = false,
                WordWrap = true,
                Text = "Select an element to view details."
            };
            _detailsPanel.Controls.Add(_txtDetails);

            Controls.Add(_detailsPanel);
            Controls.Add(_listBox);
            Controls.Add(topPanel);

            ResumeLayout(false);
        }

        public (string BadgeText, Color BadgeColor)? GetItemBadge(int index) {
            if (index < 0 || index >= ViewModel.FilteredItems.Count) return null;
            var item = ViewModel.FilteredItems[index];
            if (item.BadgeText == null) return null;
            return (item.BadgeText, item.WorstWarningKind == WarningKind.Unmet
                ? Color.DarkGoldenrod
                : Color.DodgerBlue);
        }

        private void SyncFromViewModel() {
            if (_isSyncing) return;
            _isSyncing = true;
            try {
                if (_searchBox.Text != ViewModel.SearchText) {
                    _searchBox.Text = ViewModel.SearchText;
                }
                if (_hideInvalidCheckBox.Checked != ViewModel.HideInvalidChoices) {
                    _hideInvalidCheckBox.Checked = ViewModel.HideInvalidChoices;
                }
                _txtDetails.Text = ViewModel.DetailsText
                    .Replace("\r\n", "\n")
                    .Replace("\n", Environment.NewLine);

                _listBox.BeginUpdate();
                _listBox.Items.Clear();
                foreach (var item in ViewModel.FilteredItems) {
                    _listBox.Items.Add(item);
                }
                _listBox.SelectedIndex = ViewModel.SelectedIndex;
                _listBox.EndUpdate();
            } finally {
                _isSyncing = false;
            }
        }

        private void ListBox_DrawItem(object sender, DrawItemEventArgs e) {
            if (e.Index < 0 || e.Index >= _listBox.Items.Count) return;

            e.DrawBackground();

            var item = (DefaultElementPickerItem)_listBox.Items[e.Index];
            var g = e.Graphics;
            var bounds = e.Bounds;

            string text = item.DisplayName;
            Font font = item.Element == null ? new Font(e.Font, FontStyle.Italic) : e.Font;
            Brush brush = (e.State & DrawItemState.Selected) != 0 ? SystemBrushes.HighlightText : SystemBrushes.ControlText;

            int textX = bounds.Left + 4;
            int textY = bounds.Top + (bounds.Height - (int)g.MeasureString(text, font).Height) / 2;

            try {
                g.DrawString(text, font, brush, textX, textY);
            } finally {
                if (item.Element == null) {
                    font.Dispose();
                }
            }

            var badge = GetItemBadge(e.Index);
            if (badge != null) {
                var badgeFont = AppFonts.Scala(9f, FontStyle.Bold);
                using (var badgeBrush = new SolidBrush(badge.Value.BadgeColor)) {
                    var badgeSize = g.MeasureString(badge.Value.BadgeText, badgeFont);
                    float badgeX = bounds.Right - badgeSize.Width - 4;
                    float badgeY = bounds.Top + (bounds.Height - badgeSize.Height) / 2;
                    g.DrawString(badge.Value.BadgeText, badgeFont, badgeBrush, badgeX, badgeY);
                }
            }

            e.DrawFocusRectangle();
        }
    }
}
