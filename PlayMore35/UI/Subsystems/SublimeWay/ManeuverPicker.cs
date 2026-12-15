using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public class ManeuverPicker : UserControl, ISyncableMultiSelectPicker {
        private static readonly Color BrandBlue = Color.FromArgb(0, 90, 158);
        private static readonly Color ChipBorder = Color.FromArgb(203, 213, 225);
        private static readonly Color ChipText = Color.FromArgb(51, 65, 85);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color BodyBackground = Color.FromArgb(243, 245, 248);

        public ManeuverPickerViewModel ViewModel { get; }
        public ManeuverDetailsControl DetailsControl => _detailsControl;

        private readonly List<ManeuverCardControl> _cardControls = new List<ManeuverCardControl>();
        private readonly Dictionary<SubsystemElement, ManeuverCardControl> _cardsByElement =
            new Dictionary<SubsystemElement, ManeuverCardControl>();

        private Panel _chipsBar = null!;
        private FlowLayoutPanel _chipsStack = null!;
        private FlowLayoutPanel _rowTop = null!;
        private FlowLayoutPanel _rowDiscipline = null!;
        private FlowLayoutPanel _rowType = null!;
        private TextBox _txtSearch = null!;
        private CheckBox _chkHideInvalid = null!;
        private FlowLayoutPanel _levelPillsPanel = null!;
        private FlowLayoutPanel _disciplinePillsPanel = null!;
        private FlowLayoutPanel _typePillsPanel = null!;
        private ManeuverDetailsControl _detailsControl = null!;
        private FlowLayoutPanel _cardsFlow = null!;
        private Label _lblEmptyResults = null!;

        private bool _isSyncing;

        public event Action<SubsystemElement?>? ElementDelivered {
            add => ViewModel.ElementDelivered += value;
            remove => ViewModel.ElementDelivered -= value;
        }

        public event Action<SubsystemElement>? ElementDeselected {
            add => ViewModel.ElementDeselected += value;
            remove => ViewModel.ElementDeselected -= value;
        }

        public event Action<IReadOnlyList<SubsystemElement>>? ElementsDelivered {
            add => ViewModel.ElementsDelivered += value;
            remove => ViewModel.ElementsDelivered -= value;
        }

        public Control Control => this;
        public Size PreferredPickerSize => new Size(900, 500);
        public bool SupportsMultiSelect => false;

        public IReadOnlyList<ManeuverCardControl> VisibleCards =>
            ViewModel.GetFilteredElements()
                .Where(e => _cardsByElement.ContainsKey(e))
                .Select(e => _cardsByElement[e])
                .ToList()
                .AsReadOnly();

        public bool HideInvalidChoices {
            get => ViewModel.HideInvalidChoices;
            set => ViewModel.HideInvalidChoices = value;
        }

        public string SearchText {
            get => ViewModel.SearchText;
            set => ViewModel.SearchText = value;
        }

        public IReadOnlyList<string> VisibleLevelPillTexts =>
            _levelPillsPanel.Controls.OfType<Button>().Select(b => b.Text).ToList().AsReadOnly();

        public IReadOnlyList<string> VisibleDisciplinePillTexts =>
            _disciplinePillsPanel.Controls.OfType<Button>().Select(b => b.Text).ToList().AsReadOnly();

        public IReadOnlyList<Button> VisibleTypePillButtons =>
            _typePillsPanel.Controls.OfType<Button>().ToList().AsReadOnly();

        public bool IsTypeFilterRowVisible => _rowType.Visible;

        public void SelectLevelFilter(int? level) => ViewModel.SelectedLevelFilter = level;
        public void SelectDisciplineFilter(string? discipline) => ViewModel.SelectedDisciplineFilter = discipline;
        public void SelectTypeFilter(string? type) => ViewModel.SelectedTypeFilter = type;
        public void SelectManeuver(string name) => ViewModel.SelectElementByName(name);
        public void SyncSelectedElements(IReadOnlyList<SubsystemElement> elements) => ViewModel.SyncPickedElements(elements);

        public ManeuverPicker(ICharacterSession session, ElementPickerContext context)
            : this(new ManeuverPickerViewModel(session, context)) {
        }

        public ManeuverPicker(ManeuverPickerViewModel viewModel) {
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            InitializeComponent();
            BuildCards();
            ViewModel.StateChanged += (s, e) => SyncFromViewModel();
            SyncFromViewModel();
        }

        private void InitializeComponent() {
            SuspendLayout();
            Font = AppFonts.Default;
            Dock = DockStyle.Fill;
            BackColor = BodyBackground;

            _chipsBar = new Panel {
                Dock = DockStyle.Top,
                Height = 86,
                BackColor = Color.White,
                Padding = new Padding(10, 8, 10, 6)
            };
            _chipsBar.SizeChanged += (s, e) => UpdateChipsBarHeight();

            _chipsStack = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            // Row 1: Search + Hide invalid choices + Level pills
            _rowTop = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 0, 0, 4)
            };

            _txtSearch = new TextBox {
                Width = 190,
                Margin = new Padding(0, 1, 10, 1),
                Font = AppFonts.Scala(8.5f)
            };
            _txtSearch.TextChanged += (s, e) => {
                if (_isSyncing) return;
                ViewModel.SearchText = _txtSearch.Text;
            };

            _chkHideInvalid = new CheckBox {
                Text = "Hide invalid choices",
                AutoSize = true,
                Margin = new Padding(0, 3, 14, 1),
                Font = AppFonts.Scala(8.5f),
                Checked = ViewModel.HideInvalidChoices
            };
            _chkHideInvalid.CheckedChanged += (s, e) => {
                if (_isSyncing) return;
                ViewModel.HideInvalidChoices = _chkHideInvalid.Checked;
            };

            _levelPillsPanel = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = Padding.Empty
            };

            _rowTop.Controls.Add(_txtSearch);
            _rowTop.Controls.Add(_chkHideInvalid);
            _rowTop.Controls.Add(CreateRowLabel("Level:", minWidth: 0));
            _rowTop.Controls.Add(_levelPillsPanel);

            // Row 2: Discipline pills
            _rowDiscipline = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 0, 0, 4)
            };
            _disciplinePillsPanel = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = Padding.Empty
            };
            _rowDiscipline.Controls.Add(CreateRowLabel("Discipline:"));
            _rowDiscipline.Controls.Add(_disciplinePillsPanel);

            // Row 3: Type pills
            _rowType = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = Padding.Empty,
                Visible = ViewModel.ShowTypeFilters
            };
            _typePillsPanel = new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = Padding.Empty
            };
            _rowType.Controls.Add(CreateRowLabel("Type:"));
            _rowType.Controls.Add(_typePillsPanel);

            _chipsStack.Controls.Add(_rowTop);
            _chipsStack.Controls.Add(_rowDiscipline);
            _chipsStack.Controls.Add(_rowType);
            _chipsBar.Controls.Add(_chipsStack);

            var chipsDivider = new Panel {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = Color.FromArgb(220, 225, 232)
            };

            // Two-pane body
            var bodyPanel = new Panel {
                Dock = DockStyle.Fill,
                BackColor = BodyBackground,
                Padding = new Padding(10)
            };

            var detailsWrapper = new Panel {
                Dock = DockStyle.Left,
                Width = 280,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _detailsControl = new ManeuverDetailsControl(ViewModel.DetailsDisplay) {
                Dock = DockStyle.Fill
            };
            detailsWrapper.Controls.Add(_detailsControl);

            var paneSpacer = new Panel {
                Dock = DockStyle.Left,
                Width = 10,
                BackColor = Color.Transparent
            };

            _cardsFlow = new FlowLayoutPanel {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                BackColor = BodyBackground,
                Padding = new Padding(2)
            };

            _lblEmptyResults = new Label {
                AutoSize = true,
                Padding = new Padding(12),
                ForeColor = TextMuted,
                Font = AppFonts.Scala(8.5f),
                Text = "No maneuvers match current filters.",
                Visible = false
            };

            bodyPanel.Controls.Add(_cardsFlow);
            bodyPanel.Controls.Add(paneSpacer);
            bodyPanel.Controls.Add(detailsWrapper);

            Controls.Add(bodyPanel);
            Controls.Add(chipsDivider);
            Controls.Add(_chipsBar);

            ResumeLayout(false);
        }

        private static Label CreateRowLabel(string text, int minWidth = 62) => new Label {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(minWidth, 22),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = AppFonts.Scala(8f, FontStyle.Bold),
            ForeColor = TextMuted,
            Margin = new Padding(0, 2, 4, 0)
        };

        private Button CreateChipButton(string text, bool isActive, Action onClick, Color? activeColor = null) {
            Color highlight = activeColor ?? BrandBlue;
            var btn = new Button {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 22),
                Height = 22,
                FlatStyle = FlatStyle.Flat,
                Font = AppFonts.Scala(7.5f, isActive ? FontStyle.Bold : FontStyle.Regular),
                BackColor = isActive ? highlight : Color.White,
                ForeColor = isActive ? Color.White : ChipText,
                Margin = new Padding(0, 1, 4, 1),
                Padding = new Padding(5, 0, 5, 0),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = isActive ? highlight : ChipBorder;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void BuildCards() {
            _cardControls.Clear();
            _cardsByElement.Clear();

            _cardsFlow.SuspendLayout();
            _cardsFlow.AutoScroll = false;
            _cardsFlow.AutoScrollPosition = Point.Empty;
            _cardsFlow.Controls.Clear();

            foreach (var elem in ViewModel.Pool) {
                var card = new ManeuverCardControl(elem) {
                    IsSwapMode = ViewModel.IsSwapMode,
                    ShowPrerequisites = true,
                    Warnings = ViewModel.GetWarnings(elem)
                };
                card.CardClicked += (s, e) => ViewModel.FocusElement(elem);
                card.CardDoubleClicked += (s, e) => ViewModel.DeliverElement(elem);
                card.ActionClicked += (s, e) => ViewModel.DeliverElement(elem);

                _cardControls.Add(card);
                _cardsByElement[elem] = card;
                _cardsFlow.Controls.Add(card);
            }

            _cardsFlow.Controls.Add(_lblEmptyResults);
            _cardsFlow.ResumeLayout(true);
            _cardsFlow.AutoScroll = true;
        }

        private void SyncFromViewModel() {
            _isSyncing = true;
            try {
                if (_txtSearch.Text != ViewModel.SearchText) {
                    _txtSearch.Text = ViewModel.SearchText;
                }
                if (_chkHideInvalid.Checked != ViewModel.HideInvalidChoices) {
                    _chkHideInvalid.Checked = ViewModel.HideInvalidChoices;
                }

                RebuildLevelPills();
                RebuildDisciplinePills();
                RebuildTypePills();

                var filtered = new HashSet<SubsystemElement>(ViewModel.GetFilteredElements());
                int visibleCount = 0;

                _cardsFlow.SuspendLayout();
                foreach (var card in _cardControls) {
                    bool isVisible = filtered.Contains(card.Element);
                    card.Visible = isVisible;
                    card.IsSelected = Equals(ViewModel.FocusedElement, card.Element);
                    card.IsPicked = ViewModel.IsPicked(card.Element);
                    card.Warnings = ViewModel.GetWarnings(card.Element);
                    if (isVisible) visibleCount++;
                }
                _lblEmptyResults.Visible = visibleCount == 0;
                _cardsFlow.ResumeLayout(true);

                var focused = ViewModel.FocusedElement;
                _detailsControl.SetManeuver(
                    focused,
                    focused != null ? ViewModel.GetWarnings(focused) : null);
                UpdateChipsBarHeight();
            } finally {
                _isSyncing = false;
            }
        }

        private void UpdateChipsBarHeight() {
            if (_chipsBar == null || _chipsStack == null) return;
            int availWidth = Math.Max(300, _chipsBar.ClientSize.Width - _chipsBar.Padding.Horizontal);
            foreach (Control row in _chipsStack.Controls) {
                row.MaximumSize = new Size(availWidth, 0);
            }
            int stackHeight = _chipsStack.GetPreferredSize(new Size(availWidth, 0)).Height;
            int targetHeight = stackHeight + _chipsBar.Padding.Vertical;
            if (_chipsBar.Height != targetHeight) {
                _chipsBar.Height = targetHeight;
            }
        }

        private void RebuildLevelPills() {
            _levelPillsPanel.SuspendLayout();
            DisposeChildButtons(_levelPillsPanel);

            _levelPillsPanel.Controls.Add(CreateChipButton(
                "All",
                !ViewModel.SelectedLevelFilter.HasValue,
                () => ViewModel.SelectedLevelFilter = null));

            foreach (int lvl in ViewModel.GetVisibleLevels()) {
                int captured = lvl;
                _levelPillsPanel.Controls.Add(CreateChipButton(
                    $"{lvl}",
                    ViewModel.SelectedLevelFilter == lvl,
                    () => ViewModel.SelectedLevelFilter = captured));
            }
            _levelPillsPanel.ResumeLayout(true);
        }

        private void RebuildDisciplinePills() {
            _disciplinePillsPanel.SuspendLayout();
            DisposeChildButtons(_disciplinePillsPanel);

            _disciplinePillsPanel.Controls.Add(CreateChipButton(
                "All",
                string.IsNullOrEmpty(ViewModel.SelectedDisciplineFilter),
                () => ViewModel.SelectedDisciplineFilter = null));

            foreach (var disc in ViewModel.GetVisibleDisciplines()) {
                string captured = disc;
                _disciplinePillsPanel.Controls.Add(CreateChipButton(
                    disc,
                    string.Equals(ViewModel.SelectedDisciplineFilter, disc, StringComparison.OrdinalIgnoreCase),
                    () => ViewModel.SelectedDisciplineFilter = captured));
            }
            _disciplinePillsPanel.ResumeLayout(true);
        }

        private void RebuildTypePills() {
            _rowType.Visible = ViewModel.ShowTypeFilters;
            if (!ViewModel.ShowTypeFilters) return;

            _typePillsPanel.SuspendLayout();
            DisposeChildButtons(_typePillsPanel);

            _typePillsPanel.Controls.Add(CreateChipButton(
                "All",
                string.IsNullOrEmpty(ViewModel.SelectedTypeFilter),
                () => ViewModel.SelectedTypeFilter = null,
                ManeuverDisplayHelper.GetTypeFilterButtonColor("All")));

            foreach (var type in ViewModel.GetVisibleTypes()) {
                string captured = type;
                _typePillsPanel.Controls.Add(CreateChipButton(
                    type,
                    string.Equals(ViewModel.SelectedTypeFilter, type, StringComparison.OrdinalIgnoreCase),
                    () => ViewModel.SelectedTypeFilter = captured,
                    ManeuverDisplayHelper.GetTypeFilterButtonColor(type)));
            }
            _typePillsPanel.ResumeLayout(true);
        }

        private static void DisposeChildButtons(FlowLayoutPanel panel) {
            var existing = panel.Controls.Cast<Control>().ToList();
            panel.Controls.Clear();
            foreach (var ctrl in existing) {
                ctrl.Dispose();
            }
        }
    }
}
