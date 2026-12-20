using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.UI {
    public class PickerDrawerControl : UserControl {
        private static readonly Color AccentCrimson = CharacterTabPalette.Crimson;
        private static readonly Color HeaderBack = CharacterTabPalette.BgTint;
        private static readonly Color BodyBack = CharacterTabPalette.BgTint;
        private static readonly Color PillBorder = CharacterTabPalette.RuleStrong;

        private readonly Panel _headerPanel;
        private readonly Label _lblTitle;
        private readonly TextBox _txtSearch;
        private readonly CheckBox _chkHideInvalid;
        private readonly Button _btnClose;
        private readonly FlowLayoutPanel _facetsPanel;
        private readonly Panel _freeTextPanel;
        private readonly TextBox _txtFreeText;
        private readonly Button _btnApplyFreeText;
        private readonly FlowLayoutPanel _cardsFlow;
        private readonly Label _lblEmpty;

        private readonly List<(PickerOption Option, Control Card)> _optionCards = new List<(PickerOption, Control)>();
        private readonly Dictionary<string, string?> _activeFacets = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<(string Key, string Value), Button> _facetButtons = new Dictionary<(string, string), Button>();
        private readonly Dictionary<string, Label> _facetLabels = new Dictionary<string, Label>(StringComparer.OrdinalIgnoreCase);

        private CharacterTabCoordinator? _coordinator;
        private Control? _subscribedParent;
        private int _lastLevelIndex = -1;
        private RightPaneMode _lastRightPaneMode = RightPaneMode.Details;
        private PickerSpec? _currentSpec;
        private bool _isUpdatingControls;

        public event EventHandler<PickerOption>? OptionSelected;
        public event EventHandler? Closed;

        public string TitleText => _lblTitle.Text;

        public string SearchText {
            get => _txtSearch.Text;
            set {
                if (!string.Equals(_txtSearch.Text, value ?? "", StringComparison.Ordinal)) {
                    _txtSearch.Text = value ?? "";
                }
            }
        }

        public bool HideInvalidChoices {
            get => _chkHideInvalid.Checked;
            set {
                if (_chkHideInvalid.Checked != value) {
                    _chkHideInvalid.Checked = value;
                }
            }
        }

        public int VisibleCardCount => _optionCards.Count(oc => oc.Card.Visible);
        public bool IsFreeTextVisible => _freeTextPanel.Visible;
        public string FreeTextInput {
            get => _txtFreeText.Text;
            set => _txtFreeText.Text = value ?? "";
        }

        public PickerDrawerControl() {
            SuspendLayout();
            Font = AppFonts.Default;
            Dock = DockStyle.Bottom;
            Height = 290;
            Visible = false;
            BackColor = BodyBack;

            _headerPanel = new Panel {
                Dock = DockStyle.Top,
                Height = 38,
                BackColor = HeaderBack,
                Padding = new Padding(10, 6, 10, 6)
            };

            _lblTitle = new Label {
                Name = "lblPickerTitle",
                Text = "Select Option",
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = AccentCrimson,
                AutoSize = true,
                Location = new Point(10, 9)
            };

            _txtSearch = new TextBox {
                Name = "txtPickerSearch",
                Width = 190,
                Location = new Point(220, 7)
            };
            _txtSearch.TextChanged += (s, e) => {
                if (!_isUpdatingControls) ApplyFilters();
            };

            _chkHideInvalid = new CheckBox {
                Name = "chkPickerHideInvalid",
                Text = "Hide invalid",
                AutoSize = true,
                Checked = true,
                Location = new Point(422, 9)
            };
            _chkHideInvalid.CheckedChanged += (s, e) => {
                if (!_isUpdatingControls) ApplyFilters();
            };

            _btnClose = new Button {
                Name = "btnPickerClose",
                Text = "×",
                Size = new Size(26, 24),
                FlatStyle = FlatStyle.Flat,
                ForeColor = CharacterTabPalette.InkMuted,
                BackColor = HeaderBack,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(Width - 36, 6),
                Cursor = Cursors.Hand
            };
            _btnClose.FlatAppearance.BorderSize = 0;
            _btnClose.Click += (s, e) => Close();

            _headerPanel.Controls.Add(_lblTitle);
            _headerPanel.Controls.Add(_txtSearch);
            _headerPanel.Controls.Add(_chkHideInvalid);
            _headerPanel.Controls.Add(_btnClose);

            _facetsPanel = new FlowLayoutPanel {
                Name = "flpPickerFacets",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                BackColor = CharacterTabPalette.BgCanvas,
                Padding = new Padding(8, 4, 8, 4),
                Visible = false
            };

            // Temporary free-text fallback bar for uncataloged choices per ADR-0031.
            _freeTextPanel = new Panel {
                Name = "pnlPickerFreeText",
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = CharacterTabPalette.BgCanvas,
                Padding = new Padding(10, 8, 10, 8),
                Visible = false
            };
            var lblFreeTextHint = new Label {
                Text = "Value (temporary free-text):",
                ForeColor = CharacterTabPalette.InkMuted,
                AutoSize = true,
                Location = new Point(10, 12)
            };
            _txtFreeText = new TextBox {
                Name = "txtPickerFreeText",
                Width = 260,
                Location = new Point(185, 9)
            };
            _txtFreeText.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter) {
                    e.SuppressKeyPress = true;
                    SubmitFreeText();
                }
            };
            _btnApplyFreeText = new Button {
                Name = "btnPickerFreeTextApply",
                Text = "Apply",
                Size = new Size(72, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = AccentCrimson,
                ForeColor = Color.White,
                Location = new Point(455, 8),
                Cursor = Cursors.Hand
            };
            _btnApplyFreeText.FlatAppearance.BorderSize = 0;
            _btnApplyFreeText.Click += (s, e) => SubmitFreeText();
            _freeTextPanel.Controls.Add(lblFreeTextHint);
            _freeTextPanel.Controls.Add(_txtFreeText);
            _freeTextPanel.Controls.Add(_btnApplyFreeText);

            _cardsFlow = new FlowLayoutPanel {
                Name = "flpPickerCards",
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = BodyBack,
                Padding = new Padding(8)
            };

            _lblEmpty = new Label {
                Text = "No matching options.",
                ForeColor = CharacterTabPalette.InkMuted,
                AutoSize = true,
                Margin = new Padding(8),
                Visible = false
            };

            // Add Fill first, then Top controls in reverse bottom-to-top order for WinForms docking.
            Controls.Add(_cardsFlow);
            Controls.Add(_freeTextPanel);
            Controls.Add(_facetsPanel);
            Controls.Add(_headerPanel);

            ResumeLayout(false);
            PerformLayout();
        }

        public void BindCoordinator(CharacterTabCoordinator coordinator) {
            if (_coordinator != null) {
                _coordinator.RefreshRequested -= OnCoordinatorRefreshRequested;
            }
            _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            _lastLevelIndex = _coordinator.SelectedLevelIndex;
            _lastRightPaneMode = _coordinator.RightPaneMode;
            _coordinator.RefreshRequested += OnCoordinatorRefreshRequested;
        }

        public void Open(PickerSpec spec) {
            _currentSpec = spec ?? throw new ArgumentNullException(nameof(spec));

            if (_coordinator != null) {
                _lastLevelIndex = _coordinator.SelectedLevelIndex;
                _lastRightPaneMode = _coordinator.RightPaneMode;
            }

            _isUpdatingControls = true;
            try {
                _lblTitle.Text = spec.Title;
                _txtSearch.Text = "";
                _txtSearch.Visible = !spec.AllowFreeText;
                _chkHideInvalid.Visible = !spec.AllowFreeText && spec.ShowHideInvalidToggle;
                _chkHideInvalid.Checked = true;
                _freeTextPanel.Visible = spec.AllowFreeText;
                _txtFreeText.Text = spec.InitialFreeText;
                _cardsFlow.Visible = !spec.AllowFreeText;
                _activeFacets.Clear();
                BuildFacetPills(spec.Facets);
                BuildCards(spec.Options);
            } finally {
                _isUpdatingControls = false;
            }

            UpdateDrawerHeight();
            Visible = true;
            BringToFront();
            ApplyFilters();
        }

        public void Close() {
            if (!Visible) {
                return;
            }
            Visible = false;
            ClearCards();
            _currentSpec = null;
            Closed?.Invoke(this, EventArgs.Empty);
        }

        public void SetFacetFilter(string key, string? value) {
            if (string.IsNullOrEmpty(key)) return;
            if (string.IsNullOrEmpty(value)) {
                _activeFacets.Remove(key);
            } else {
                _activeFacets[key] = value;
            }
            UpdateFacetPillStyles();
            ApplyFilters();
        }

        public void SubmitFreeText(string? text = null) {
            if (text != null) {
                _txtFreeText.Text = text;
            }
            string val = (_txtFreeText.Text ?? "").Trim();
            OptionSelected?.Invoke(this, new PickerOption(val, val, val, () => new SimpleOptionCard(val)));
        }

        public void SelectVisibleCard(int visibleIndex) {
            var visible = _optionCards.Where(oc => oc.Card.Visible).ToList();
            if (visibleIndex < 0 || visibleIndex >= visible.Count) {
                throw new ArgumentOutOfRangeException(nameof(visibleIndex));
            }
            OptionSelected?.Invoke(this, visible[visibleIndex].Option);
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            using var pen = new Pen(AccentCrimson, 2f);
            e.Graphics.DrawLine(pen, 0, 1, Width, 1);
        }

        protected override void OnParentChanged(EventArgs e) {
            base.OnParentChanged(e);
            if (_subscribedParent != null) {
                _subscribedParent.Resize -= OnParentResize;
            }
            _subscribedParent = Parent;
            if (_subscribedParent != null) {
                _subscribedParent.Resize += OnParentResize;
                if (Visible) {
                    UpdateDrawerHeight();
                }
            }
        }

        private void OnParentResize(object? sender, EventArgs e) {
            if (Visible) {
                UpdateDrawerHeight();
            }
        }

        private void UpdateDrawerHeight() {
            if (Parent == null) {
                return;
            }
            Control? root = Parent;
            while (root != null && !(root is CharacterTabControl)) {
                root = root.Parent;
            }
            int referenceHeight = (root ?? Parent).ClientSize.Height;
            int targetHeight = referenceHeight / 2;
            int maxAllowed = Math.Max(260, Parent.ClientSize.Height - 150);
            Height = Math.Max(260, Math.Min(targetHeight, maxAllowed));
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                if (_subscribedParent != null) {
                    _subscribedParent.Resize -= OnParentResize;
                    _subscribedParent = null;
                }
                if (_coordinator != null) {
                    _coordinator.RefreshRequested -= OnCoordinatorRefreshRequested;
                }
            }
            base.Dispose(disposing);
        }

        private void OnCoordinatorRefreshRequested(RefreshScope scope) {
            if (_coordinator == null) return;
            bool levelChanged = _coordinator.SelectedLevelIndex != _lastLevelIndex;
            bool modeChanged = _coordinator.RightPaneMode != _lastRightPaneMode;
            _lastLevelIndex = _coordinator.SelectedLevelIndex;
            _lastRightPaneMode = _coordinator.RightPaneMode;

            if (Visible && (levelChanged || modeChanged)) {
                Close();
            }
        }

        private void BuildFacetPills(IReadOnlyList<PickerFacetFilter> facets) {
            _facetsPanel.SuspendLayout();
            _facetsPanel.Controls.Clear();
            _facetButtons.Clear();
            _facetLabels.Clear();

            if (facets.Count == 0) {
                _facetsPanel.Visible = false;
                _facetsPanel.ResumeLayout(true);
                return;
            }

            foreach (var facet in facets) {
                var lbl = new Label {
                    Text = $"{facet.Label}:",
                    Font = AppFonts.Scala(8.25f, FontStyle.Bold),
                    ForeColor = CharacterTabPalette.InkMuted,
                    AutoSize = true,
                    Margin = new Padding(6, 6, 4, 2)
                };
                _facetLabels[facet.Key] = lbl;
                _facetsPanel.Controls.Add(lbl);

                foreach (var val in facet.Values) {
                    var capturedKey = facet.Key;
                    var capturedVal = val;
                    var btn = new Button {
                        Text = val,
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        MinimumSize = new Size(24, 0),
                        FlatStyle = FlatStyle.Flat,
                        Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                        Margin = new Padding(2, 2, 2, 2),
                        Padding = new Padding(6, 1, 6, 1),
                        Cursor = Cursors.Hand
                    };
                    btn.FlatAppearance.BorderColor = PillBorder;
                    btn.FlatAppearance.BorderSize = 1;
                    btn.Click += (s, e) => {
                        if (_activeFacets.TryGetValue(capturedKey, out var current) &&
                            string.Equals(current, capturedVal, StringComparison.OrdinalIgnoreCase)) {
                            SetFacetFilter(capturedKey, null);
                        } else {
                            SetFacetFilter(capturedKey, capturedVal);
                        }
                    };
                    _facetButtons[(capturedKey, capturedVal)] = btn;
                    _facetsPanel.Controls.Add(btn);
                }
            }

            _facetsPanel.Visible = true;
            UpdateFacetPillStyles();
            _facetsPanel.ResumeLayout(true);
        }

        private void UpdateFacetPillStyles() {
            foreach (var kvp in _facetButtons) {
                bool isActive = _activeFacets.TryGetValue(kvp.Key.Key, out var activeVal) &&
                    string.Equals(activeVal, kvp.Key.Value, StringComparison.OrdinalIgnoreCase);
                kvp.Value.BackColor = isActive ? AccentCrimson : CharacterTabPalette.BgInput;
                kvp.Value.ForeColor = isActive ? Color.White : CharacterTabPalette.Ink;
            }
        }

        private void BuildCards(IReadOnlyList<PickerOption> options) {
            ClearCards();
            _cardsFlow.SuspendLayout();
            _cardsFlow.AutoScrollPosition = Point.Empty;

            foreach (var option in options) {
                var card = option.CardFactory();
                card.Margin = new Padding(4);
                var capturedOption = option;
                card.Click += (s, e) => OptionSelected?.Invoke(this, capturedOption);
                _optionCards.Add((option, card));
                _cardsFlow.Controls.Add(card);
            }

            _cardsFlow.Controls.Add(_lblEmpty);
            _cardsFlow.ResumeLayout(true);
        }

        private void ClearCards() {
            _cardsFlow.SuspendLayout();
            _cardsFlow.AutoScrollPosition = Point.Empty;
            _cardsFlow.AutoScroll = false;
            _cardsFlow.Controls.Clear();
            foreach (var (_, card) in _optionCards) {
                card.Dispose();
            }
            _optionCards.Clear();
            _cardsFlow.AutoScroll = true;
            _cardsFlow.ResumeLayout(false);
        }

        private void ApplyFilters() {
            if (_currentSpec == null) return;

            string query = (_txtSearch.Text ?? "").Trim();
            bool hideInvalid = (_currentSpec.ShowHideInvalidToggle) && _chkHideInvalid.Checked;

            UpdateFacetVisibility(hideInvalid);

            _cardsFlow.SuspendLayout();
            int visibleCount = 0;

            foreach (var (option, card) in _optionCards) {
                bool matches = true;
                if (hideInvalid && option.HasUnmetWarnings) {
                    matches = false;
                }
                if (matches && !string.IsNullOrEmpty(query) &&
                    option.SearchText.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) {
                    matches = false;
                }
                if (matches && _activeFacets.Count > 0) {
                    foreach (var facet in _activeFacets) {
                        if (string.IsNullOrEmpty(facet.Value)) continue;
                        if (!option.Facets.TryGetValue(facet.Key, out var optionVal) ||
                            !string.Equals(optionVal, facet.Value, StringComparison.OrdinalIgnoreCase)) {
                            matches = false;
                            break;
                        }
                    }
                }

                card.Visible = matches;
                if (matches) visibleCount++;
            }

            _lblEmpty.Visible = visibleCount == 0;
            _cardsFlow.ResumeLayout(true);
        }

        private void UpdateFacetVisibility(bool hideInvalid) {
            if (_facetButtons.Count == 0) {
                return;
            }

            _facetsPanel.SuspendLayout();
            bool activeCleared = false;

            foreach (var kvp in _facetButtons) {
                bool visible = true;
                if (hideInvalid) {
                    visible = _optionCards.Any(oc =>
                        !oc.Option.HasUnmetWarnings &&
                        oc.Option.Facets.TryGetValue(kvp.Key.Key, out var optionVal) &&
                        string.Equals(optionVal, kvp.Key.Value, StringComparison.OrdinalIgnoreCase));
                }

                kvp.Value.Visible = visible;
                if (!visible &&
                    _activeFacets.TryGetValue(kvp.Key.Key, out var activeVal) &&
                    string.Equals(activeVal, kvp.Key.Value, StringComparison.OrdinalIgnoreCase)) {
                    _activeFacets.Remove(kvp.Key.Key);
                    activeCleared = true;
                }
            }

            foreach (var lblKvp in _facetLabels) {
                lblKvp.Value.Visible = _facetButtons.Any(b =>
                    string.Equals(b.Key.Key, lblKvp.Key, StringComparison.OrdinalIgnoreCase) &&
                    b.Value.Visible);
            }

            if (activeCleared) {
                UpdateFacetPillStyles();
            }

            _facetsPanel.ResumeLayout(true);
        }
    }
}
