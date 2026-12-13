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
        private FlowLayoutPanel _detailsContent;
        private readonly List<Action<int>> _detailsResizeActions = new List<Action<int>>();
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
        public bool SupportsMultiSelect => false;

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
                Padding = new Padding(14, 12, 14, 14),
                BackColor = SystemColors.Window,
                AutoScroll = true
            };

            _detailsContent = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = SystemColors.Window,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            _detailsPanel.Controls.Add(_detailsContent);
            _detailsPanel.SizeChanged += (s, e) => UpdateDetailsWrapWidths();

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
                RenderDetails(ViewModel.SelectedDetails);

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

        private void RenderDetails(ElementDetailsModel details) {
            _detailsContent.SuspendLayout();
            try {
                DisposeDetailsControls();

                int availWidth = GetDetailsAvailableWidth();

                if (!details.HasElement) {
                    AddWrappedLabel(
                        details.EmptyMessage,
                        AppFonts.Scala(9.75f, FontStyle.Italic),
                        SystemColors.GrayText,
                        new Padding(0, 4, 0, 0),
                        availWidth);
                    return;
                }

                // Title heading (Variant A3 rulebook style)
                AddWrappedLabel(
                    details.Title,
                    AppFonts.Scala(13.5f, FontStyle.Bold),
                    Color.FromArgb(92, 25, 22),
                    new Padding(0, 0, 0, 3),
                    availWidth);

                // 2px crimson rulebook underline
                var underline = new Panel {
                    Width = availWidth,
                    Height = 2,
                    BackColor = Color.FromArgb(140, 45, 39),
                    Margin = new Padding(0, 0, 0, 5)
                };
                _detailsContent.Controls.Add(underline);
                _detailsResizeActions.Add(w => underline.Width = w);

                if (!string.IsNullOrEmpty(details.Subtitle)) {
                    AddWrappedLabel(
                        details.Subtitle,
                        AppFonts.Scala(9.5f, FontStyle.Italic),
                        Color.FromArgb(85, 85, 85),
                        new Padding(0, 0, 0, 8),
                        availWidth);
                }

                foreach (var meta in details.MetadataLines) {
                    var row = new FlowLayoutPanel {
                        FlowDirection = FlowDirection.LeftToRight,
                        WrapContents = true,
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        MaximumSize = new Size(availWidth, 0),
                        Margin = new Padding(0, 0, 0, 6),
                        Padding = new Padding(0)
                    };
                    row.Controls.Add(new Label {
                        Text = meta.Label + ":",
                        Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                        ForeColor = SystemColors.ControlText,
                        AutoSize = true,
                        Margin = new Padding(0, 0, 4, 0)
                    });
                    var valueLabel = new Label {
                        Text = meta.Value,
                        Font = AppFonts.Scala(9.5f, FontStyle.Regular),
                        ForeColor = SystemColors.ControlText,
                        AutoSize = true,
                        MaximumSize = new Size(Math.Max(120, availWidth - 90), 0),
                        Margin = new Padding(0)
                    };
                    row.Controls.Add(valueLabel);
                    _detailsContent.Controls.Add(row);
                    _detailsResizeActions.Add(w => {
                        row.MaximumSize = new Size(w, 0);
                        valueLabel.MaximumSize = new Size(Math.Max(120, w - 90), 0);
                    });
                }

                foreach (var warning in details.Warnings) {
                    _detailsContent.Controls.Add(BuildWarningBanner(warning, availWidth));
                }

                bool hasDescription = !string.IsNullOrWhiteSpace(details.Description);
                string descriptionText = hasDescription
                    ? details.Description.Replace("\r\n", "\n").Replace("\n", Environment.NewLine)
                    : "(No description available yet.)";
                FontStyle descriptionStyle = hasDescription ? FontStyle.Regular : FontStyle.Italic;
                Color descriptionColor = hasDescription ? SystemColors.ControlText : SystemColors.GrayText;
                AddWrappedLabel(
                    descriptionText,
                    AppFonts.Scala(9.75f, descriptionStyle),
                    descriptionColor,
                    new Padding(0, 2, 0, 10),
                    availWidth);

                if (!string.IsNullOrEmpty(details.SourceText)) {
                    AddWrappedLabel(
                        details.SourceText.ToUpperInvariant(),
                        AppFonts.Scala(8.25f, FontStyle.Regular),
                        Color.FromArgb(118, 118, 118),
                        new Padding(0, 4, 0, 0),
                        availWidth);
                }
            } finally {
                _detailsContent.ResumeLayout(true);
            }
        }

        private void AddWrappedLabel(string text, Font font, Color color, Padding margin, int availWidth) {
            var label = new Label {
                Text = text,
                Font = font,
                ForeColor = color,
                AutoSize = true,
                MaximumSize = new Size(availWidth, 0),
                Margin = margin
            };
            _detailsContent.Controls.Add(label);
            _detailsResizeActions.Add(w => label.MaximumSize = new Size(w, 0));
        }

        private Control BuildWarningBanner(ValidationWarning warning, int availWidth) {
            bool isItemDep = warning.Kind == WarningKind.ItemDependent;
            Color bg = isItemDep ? Color.FromArgb(238, 246, 255) : Color.FromArgb(253, 246, 227);
            Color accent = isItemDep ? Color.FromArgb(74, 144, 226) : Color.FromArgb(217, 164, 38);
            Color fg = isItemDep ? Color.FromArgb(27, 95, 168) : Color.FromArgb(138, 98, 0);
            string icon = isItemDep ? "🛈" : "⚠";
            string text = isItemDep ? $"Item-Dependent: {warning.Message}" : warning.Message;

            var banner = new Panel {
                MinimumSize = new Size(availWidth, 0),
                Width = availWidth,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = bg,
                Padding = new Padding(10, 6, 8, 6),
                Margin = new Padding(0, 0, 0, 8)
            };

            var accentBar = new Panel {
                Dock = DockStyle.Left,
                Width = 3,
                BackColor = accent
            };

            var row = new FlowLayoutPanel {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = bg,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            row.Controls.Add(new Label {
                Text = icon,
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                ForeColor = fg,
                AutoSize = true,
                Margin = new Padding(0, 0, 6, 0)
            });

            var textLabel = new Label {
                Text = text,
                Font = AppFonts.Scala(9f, FontStyle.Regular),
                ForeColor = fg,
                AutoSize = true,
                MaximumSize = new Size(Math.Max(100, availWidth - 44), 0),
                Margin = new Padding(0)
            };
            row.Controls.Add(textLabel);

            banner.Controls.Add(row);
            banner.Controls.Add(accentBar);
            _detailsResizeActions.Add(w => {
                banner.MinimumSize = new Size(w, 0);
                banner.Width = w;
                textLabel.MaximumSize = new Size(Math.Max(100, w - 44), 0);
            });
            return banner;
        }

        private int GetDetailsAvailableWidth() {
            int width = _detailsPanel.ClientSize.Width - _detailsPanel.Padding.Horizontal;
            return Math.Max(160, width);
        }

        private void UpdateDetailsWrapWidths() {
            int availWidth = GetDetailsAvailableWidth();
            _detailsContent.SuspendLayout();
            foreach (var resize in _detailsResizeActions) {
                resize(availWidth);
            }
            _detailsContent.ResumeLayout(true);
        }

        private void DisposeDetailsControls() {
            _detailsResizeActions.Clear();
            while (_detailsContent.Controls.Count > 0) {
                var ctrl = _detailsContent.Controls[0];
                _detailsContent.Controls.RemoveAt(0);
                ctrl.Dispose();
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
