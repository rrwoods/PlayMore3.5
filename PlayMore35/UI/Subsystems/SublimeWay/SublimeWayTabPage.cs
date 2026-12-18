using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public class SublimeWayTabPage : UserControl, ISubsystemTab {
        private readonly ISubsystemUIHost _host;
        private readonly SublimeWayModel _model;

        private static readonly Color CanvasBg = Color.FromArgb(241, 245, 249);
        private static readonly Color BrandBlue = Color.FromArgb(0, 90, 158);
        private static readonly Color BrandBlueSoft = Color.FromArgb(232, 243, 252);
        private static readonly Color ReadiedGreen = Color.FromArgb(22, 163, 74);
        private static readonly Color WithheldAmber = Color.FromArgb(217, 119, 6);
        private static readonly Color ExpendedRed = Color.FromArgb(220, 38, 38);
        private static readonly Color TextMain = Color.FromArgb(15, 23, 42);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color BorderSoft = Color.FromArgb(203, 213, 225);
        private static readonly Color WarnText = Color.FromArgb(180, 83, 9);
        private static readonly Color WarnBg = Color.FromArgb(254, 243, 199);

        private readonly Panel _leftColumn;
        private readonly Panel _stancesZone;
        private readonly Label _lblStancesHeader;
        private readonly Label _lblStancesWarning;
        private readonly Panel _stancesListPanel;
        private readonly Label _lblNoStances;
        private readonly Panel _detailsCardHost;
        private readonly ManeuverDetailsControl _detailsControl;
        private readonly Panel _rightColumn;
        private readonly FlowLayoutPanel _sourceTabsPanel;
        private readonly TableLayoutPanel _lanesHost;
        private readonly Panel _readiedHeaderRow;
        private readonly Label _lblReadiedHeader;
        private readonly Label _lblReadiedWarning;
        private readonly FlowLayoutPanel _readiedCardsPanel;
        private readonly Panel _knownHeaderRow;
        private readonly Label _lblKnownHeader;
        private readonly FlowLayoutPanel _knownCardsPanel;

        private readonly Panel _availableHeaderRow;
        private readonly Label _lblAvailableHeader;
        private readonly FlowLayoutPanel _availableCardsPanel;
        private readonly Panel _withheldHeaderRow;
        private readonly Label _lblWithheldHeader;
        private readonly Button _btnGrantNext;
        private readonly FlowLayoutPanel _withheldCardsPanel;
        private readonly Panel _expendedHeaderRow;
        private readonly Label _lblExpendedHeader;
        private readonly Button _btnRecoverAll;
        private readonly FlowLayoutPanel _expendedCardsPanel;
        private readonly Panel _timelineBar;
        private readonly TimelinePanel _timelinePanel;
        private ICharacterSession? _timelineSession;

        private readonly List<StanceRowEntry> _stanceRows = new List<StanceRowEntry>();
        private readonly List<string> _sourceTabLabels = new List<string>();
        private readonly List<ManeuverCardControl> _readiedCards = new List<ManeuverCardControl>();
        private readonly List<ManeuverCardControl> _knownCards = new List<ManeuverCardControl>();
        private readonly List<ManeuverCardControl> _availableCards = new List<ManeuverCardControl>();
        private readonly List<ManeuverCardControl> _withheldCards = new List<ManeuverCardControl>();
        private readonly List<ManeuverCardControl> _expendedCards = new List<ManeuverCardControl>();
        private readonly ManeuverLaneDescriptor[] _lanes;
        private SubsystemElement? _selectedElement;

        public ManeuverDetailsControl DetailsControl => _detailsControl;
        public TimelinePanel TimelinePanel => _timelinePanel;
        public string ActiveStancesHeaderText => _lblStancesHeader.Text;
        public bool IsStancesOverCapacity => _lblStancesWarning.Visible;
        public string StancesWarningText => _lblStancesWarning.Visible ? _lblStancesWarning.Text : "";
        public IReadOnlyList<string> SourceTabLabels => _sourceTabLabels;
        public string SelectedSource => _model.SelectedSource;
        public bool IsInCombat => _model.IsInCombat;
        public IReadOnlyList<ManeuverCardControl> ReadiedCards => _readiedCards;
        public IReadOnlyList<ManeuverCardControl> KnownCards => _knownCards;
        public IReadOnlyList<ManeuverCardControl> AvailableCards => _availableCards;
        public IReadOnlyList<ManeuverCardControl> WithheldCards => _withheldCards;
        public IReadOnlyList<ManeuverCardControl> ExpendedCards => _expendedCards;
        public string ReadiedHeaderText => _lblReadiedHeader.Text;
        public string AvailableHeaderText => _lblAvailableHeader.Text;
        public string WithheldHeaderText => _lblWithheldHeader.Text;
        public string ExpendedHeaderText => _lblExpendedHeader.Text;
        public bool IsReadiedOverCapacity => _lblReadiedWarning.Visible;
        public string ReadiedWarningText => _lblReadiedWarning.Visible ? _lblReadiedWarning.Text : "";
        public bool IsWithheldLaneVisible => _withheldHeaderRow.Visible;
        public bool IsGrantNextButtonVisible => _btnGrantNext.Visible;
        public bool IsRecoverAllButtonVisible => _btnRecoverAll.Visible;
        public bool IsRecoverAllButtonEnabled => _btnRecoverAll.Enabled;
        public int AvailableHeaderTop => _availableHeaderRow.Top;
        public int AvailableCardsTop => _availableCardsPanel.Top;
        public int WithheldHeaderTop => _withheldHeaderRow.Top;
        public int WithheldCardsTop => _withheldCardsPanel.Top;
        public int ExpendedHeaderTop => _expendedHeaderRow.Top;
        public int ExpendedCardsTop => _expendedCardsPanel.Top;

        public IReadOnlyList<string> ActiveStanceNames =>
            _stanceRows.Where(r => r.Entry.IsActive).Select(r => r.Entry.Element.Name).ToList();

        public SublimeWayTabPage(ISubsystemUIHost host) {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _model = new SublimeWayModel(host.Session);

            Font = AppFonts.Default;
            BackColor = CanvasBg;
            Size = new Size(1260, 620);

            _leftColumn = new Panel {
                Dock = DockStyle.Left,
                Width = 348,
                Padding = new Padding(14, 12, 10, 12),
                BackColor = Color.Transparent
            };

            _stancesZone = new Panel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 0, 0, 4)
            };

            var stancesHeaderRow = new Panel {
                Dock = DockStyle.Top,
                Height = 26,
                BackColor = Color.Transparent
            };

            _lblStancesHeader = new Label {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = TextMain,
                Text = "Active Stances (0/1)",
                Padding = new Padding(0, 3, 8, 0)
            };

            _lblStancesWarning = new Label {
                Dock = DockStyle.Right,
                AutoSize = true,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                BackColor = WarnBg,
                ForeColor = WarnText,
                Padding = new Padding(6, 3, 6, 3),
                Margin = new Padding(4, 2, 0, 2),
                Text = "Over Capacity",
                Visible = false
            };

            stancesHeaderRow.Controls.Add(_lblStancesHeader);
            stancesHeaderRow.Controls.Add(_lblStancesWarning);

            _stancesListPanel = new Panel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 0)
            };

            _lblNoStances = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(8.5f, FontStyle.Italic),
                ForeColor = TextMuted,
                Text = "No stances known.",
                Padding = new Padding(2, 4, 2, 4),
                Visible = false
            };

            _stancesZone.Controls.Add(_lblNoStances);
            _stancesZone.Controls.Add(_stancesListPanel);
            _stancesZone.Controls.Add(stancesHeaderRow);

            var leftSpacer = new Panel {
                Dock = DockStyle.Top,
                Height = 12,
                BackColor = Color.Transparent
            };

            _detailsCardHost = new Panel {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(2)
            };

            _detailsControl = new ManeuverDetailsControl(_model.DetailsDisplay) {
                Dock = DockStyle.Fill
            };
            _detailsCardHost.Controls.Add(_detailsControl);

            _leftColumn.Controls.Add(_detailsCardHost);
            _leftColumn.Controls.Add(leftSpacer);
            _leftColumn.Controls.Add(_stancesZone);

            _rightColumn = new Panel {
                Dock = DockStyle.Fill,
                Padding = new Padding(8, 12, 14, 12),
                BackColor = Color.Transparent
            };

            var sourceHeaderBar = new Panel {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.Transparent
            };

            _sourceTabsPanel = new FlowLayoutPanel {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 2, 0, 2)
            };

            sourceHeaderBar.Controls.Add(_sourceTabsPanel);

            _lanesHost = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 8, 0, 0),
                Margin = Padding.Empty
            };
            _lanesHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _readiedHeaderRow = CreateLaneHeaderRow("Readied (0/0)", visible: true, out _lblReadiedHeader);

            _lblReadiedWarning = new Label {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                BackColor = WarnBg,
                ForeColor = WarnText,
                Padding = new Padding(6, 3, 6, 3),
                Margin = new Padding(4, 0, 0, 0),
                Text = "Over Capacity",
                Visible = false
            };

            _readiedHeaderRow.Controls.Add(_lblReadiedWarning);
            _readiedHeaderRow.Controls.SetChildIndex(_lblReadiedWarning, 0);

            _readiedCardsPanel = CreateLaneCardsPanel(visible: true);

            _knownHeaderRow = CreateLaneHeaderRow("Known (0)", visible: true, out _lblKnownHeader);
            _knownCardsPanel = CreateLaneCardsPanel(visible: true);

            _availableHeaderRow = CreateLaneHeaderRow("Available (0)", visible: false, out _lblAvailableHeader);
            _availableCardsPanel = CreateLaneCardsPanel(visible: false);

            _withheldHeaderRow = CreateLaneHeaderRow("Withheld (0)", visible: false, out _lblWithheldHeader);

            _btnGrantNext = CreateLaneActionButton("Grant Next / Reshuffle", PerformGrantNextClick);
            _withheldHeaderRow.Controls.Add(_btnGrantNext);
            _withheldHeaderRow.Controls.SetChildIndex(_btnGrantNext, 0);

            _withheldCardsPanel = CreateLaneCardsPanel(visible: false);

            _expendedHeaderRow = CreateLaneHeaderRow("Expended (0)", visible: false, out _lblExpendedHeader);

            _btnRecoverAll = CreateLaneActionButton("Recover All (Swift + Attack)", PerformRecoverAllClick);
            _expendedHeaderRow.Controls.Add(_btnRecoverAll);
            _expendedHeaderRow.Controls.SetChildIndex(_btnRecoverAll, 0);

            _expendedCardsPanel = CreateLaneCardsPanel(visible: false);

            _lanes = new[] {
                new ManeuverLaneDescriptor(
                    _readiedHeaderRow,
                    _lblReadiedHeader,
                    _readiedCardsPanel,
                    _readiedCards,
                    emptyHeaderText: "Readied (0/0)",
                    isVisible: (inCombat, _) => !inCombat,
                    getHeaderText: () => $"Readied ({_model.ReadiedManeuvers.Count}/{_model.ReadiedCapacity})",
                    getEntries: () => _model.ReadiedManeuvers,
                    buildCard: entry => CreateManeuverCard(entry, "Unready", ReadiedGreen, "unready")),
                new ManeuverLaneDescriptor(
                    _knownHeaderRow,
                    _lblKnownHeader,
                    _knownCardsPanel,
                    _knownCards,
                    emptyHeaderText: "Known (0)",
                    isVisible: (inCombat, _) => !inCombat,
                    getHeaderText: () => $"Known ({_model.KnownManeuvers.Count})",
                    getEntries: () => _model.KnownManeuvers,
                    buildCard: entry => CreateManeuverCard(entry, "Ready", TextMuted, "ready")),
                new ManeuverLaneDescriptor(
                    _availableHeaderRow,
                    _lblAvailableHeader,
                    _availableCardsPanel,
                    _availableCards,
                    emptyHeaderText: "Available (0)",
                    isVisible: (inCombat, _) => inCombat,
                    getHeaderText: () => $"Available ({_model.AvailableManeuvers.Count})",
                    getEntries: () => _model.AvailableManeuvers,
                    buildCard: entry => CreateManeuverCard(entry, "Initiate", ReadiedGreen, "expend", BrandBlue, Color.White)),
                new ManeuverLaneDescriptor(
                    _withheldHeaderRow,
                    _lblWithheldHeader,
                    _withheldCardsPanel,
                    _withheldCards,
                    emptyHeaderText: "Withheld (0)",
                    isVisible: (inCombat, hasSource) => inCombat && hasSource && _model.HasWithheldLane,
                    getHeaderText: () => $"Withheld ({_model.WithheldManeuvers.Count})",
                    getEntries: () => _model.WithheldManeuvers,
                    buildCard: entry => CreateManeuverCard(entry, "Locked in deck", WithheldAmber, null, Color.White, TextMuted, buttonEnabled: false)),
                new ManeuverLaneDescriptor(
                    _expendedHeaderRow,
                    _lblExpendedHeader,
                    _expendedCardsPanel,
                    _expendedCards,
                    emptyHeaderText: "Expended (0)",
                    isVisible: (inCombat, _) => inCombat,
                    getHeaderText: () => $"Expended ({_model.ExpendedManeuvers.Count})",
                    getEntries: () => _model.ExpendedManeuvers,
                    buildCard: entry => _model.RecoverMode == SublimeWayRecoverMode.Select
                        ? CreateManeuverCard(entry, "Recover", ExpendedRed, "recover", WarnBg, WarnText)
                        : CreateManeuverCard(entry, "Expended", ExpendedRed, null, Color.White, TextMuted, buttonEnabled: false))
            };

            // Top-to-bottom visual order
            foreach (var lane in _lanes) {
                _lanesHost.Controls.Add(lane.HeaderRow);
                _lanesHost.Controls.Add(lane.CardsPanel);
            }

            _timelineBar = new Panel {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(14, 7, 14, 6),
                BackColor = Color.Transparent
            };
            _timelineBar.Paint += (s, e) => {
                using var pen = new Pen(BorderSoft);
                e.Graphics.DrawLine(pen, 0, 0, _timelineBar.Width, 0);
            };

            _timelinePanel = new TimelinePanel {
                Dock = DockStyle.Top,
                BackColor = Color.Transparent
            };
            _timelineBar.Controls.Add(_timelinePanel);

            _rightColumn.Controls.Add(_lanesHost);
            _rightColumn.Controls.Add(sourceHeaderBar);

            Controls.Add(_rightColumn);
            Controls.Add(_leftColumn);
            Controls.Add(_timelineBar);

            RefreshTab();
        }

        private static Panel CreateLaneHeaderRow(string text, bool visible, out Label headerLabel) {
            var row = new Panel {
                Dock = DockStyle.Top,
                Height = 20,
                Margin = Padding.Empty,
                BackColor = Color.Transparent,
                Visible = visible
            };
            headerLabel = new Label {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = TextMain,
                Text = text,
                Padding = new Padding(0, 0, 8, 0)
            };
            row.Controls.Add(headerLabel);
            return row;
        }

        private static FlowLayoutPanel CreateLaneCardsPanel(bool visible) {
            return new FlowLayoutPanel {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 230),
                Margin = Padding.Empty,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 0),
                Visible = visible
            };
        }

        private static Button CreateLaneActionButton(string text, Action onClick) {
            var button = new Button {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Height = 20,
                FlatStyle = FlatStyle.Flat,
                Font = AppFonts.Scala(8f, FontStyle.Bold),
                BackColor = WarnBg,
                ForeColor = WarnText,
                Text = text,
                Padding = new Padding(8, 0, 8, 0),
                Cursor = Cursors.Hand,
                Visible = false
            };
            button.FlatAppearance.BorderColor = WithheldAmber;
            button.Click += (s, e) => onClick();
            return button;
        }

        public void RefreshTab() {
            _model.Refresh();
            RefreshStances();
            RefreshSourceTabs();
            RefreshManeuverLanes();
            if (_selectedElement != null) {
                _detailsControl.SetManeuver(_selectedElement);
            }
            if (!ReferenceEquals(_timelineSession, _host.Session)) {
                _timelineSession = _host.Session;
                _timelinePanel.Initialize(
                    _host.Session,
                    _host.RequestEffectsRefresh,
                    onCampaignTimeChanged: null,
                    onTimelineChanged: _host.RequestTimelineRefresh);
            } else {
                _timelinePanel.RefreshTimeline();
            }
        }

        public void SelectSource(string source) {
            if (string.IsNullOrEmpty(source)) return;
            _model.SelectSource(source);
            RefreshSourceTabs();
            RefreshManeuverLanes();
        }

        public void ClickStance(string stanceName) {
            var entry = _stanceRows.FirstOrDefault(r =>
                string.Equals(r.Entry.Element.Name, stanceName, StringComparison.OrdinalIgnoreCase));
            if (entry != null) {
                OnStanceButtonClicked(entry);
            }
        }

        private void RefreshSourceTabs() {
            _sourceTabLabels.Clear();
            _sourceTabsPanel.SuspendLayout();
            try {
                _sourceTabsPanel.Controls.Clear();
                foreach (var src in _model.Sources) {
                    string label = FormatSourceTabLabel(src);
                    _sourceTabLabels.Add(label);

                    var btn = new Button {
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        Height = 28,
                        FlatStyle = FlatStyle.Flat,
                        Font = AppFonts.Scala(8.5f, src.IsSelected ? FontStyle.Bold : FontStyle.Regular),
                        BackColor = src.IsSelected ? BrandBlue : Color.White,
                        ForeColor = src.IsSelected ? Color.White : TextMain,
                        Margin = new Padding(0, 0, 6, 0),
                        Padding = new Padding(10, 3, 10, 3),
                        Text = label,
                        Cursor = Cursors.Hand
                    };
                    btn.FlatAppearance.BorderColor = src.IsSelected ? BrandBlue : BorderSoft;
                    string capturedSource = src.Name;
                    btn.Click += (s, e) => SelectSource(capturedSource);
                    _sourceTabsPanel.Controls.Add(btn);
                }
            } finally {
                _sourceTabsPanel.ResumeLayout();
            }
        }

        private static string FormatSourceTabLabel(SublimeWaySourceSummary src) {
            if (src.IsFeatSource) {
                return src.DisplayName;
            }
            return $"{src.DisplayName} · IL {src.InitiatorLevel} ({src.ReadiedCount}/{src.ReadiedCapacity})";
        }

        public void PerformGrantNextClick() {
            if (_btnGrantNext.Visible && _btnGrantNext.Enabled && _model.CanGrantNext) {
                _model.GrantNext();
                NotifyHostAndRefresh();
            }
        }

        public void PerformRecoverAllClick() {
            if (_btnRecoverAll.Visible && _btnRecoverAll.Enabled && _model.CanRecoverAll) {
                _model.RecoverAll();
                NotifyHostAndRefresh();
            }
        }

        private void RefreshManeuverLanes() {
            bool inCombat = _model.IsInCombat;
            bool hasSource = !string.IsNullOrEmpty(_model.SelectedSource);

            _lanesHost.SuspendLayout();
            _lanesHost.AutoScrollPosition = Point.Empty;
            _lanesHost.AutoScroll = false;
            foreach (var lane in _lanes) {
                lane.CardsPanel.SuspendLayout();
            }
            try {
                foreach (var lane in _lanes) {
                    lane.Cards.Clear();
                    lane.CardsPanel.Controls.Clear();

                    bool visible = lane.IsVisible(inCombat, hasSource);
                    lane.HeaderRow.Visible = visible;
                    lane.CardsPanel.Visible = visible;
                    lane.HeaderLabel.Text = hasSource ? lane.GetHeaderText() : lane.EmptyHeaderText;

                    if (!hasSource || !visible) {
                        continue;
                    }

                    foreach (var entry in lane.GetEntries()) {
                        var card = lane.BuildCard(entry);
                        lane.Cards.Add(card);
                        lane.CardsPanel.Controls.Add(card);
                    }
                }

                _lblReadiedWarning.Visible = hasSource && !inCombat && _model.IsReadiedOverCapacity;
                _btnGrantNext.Visible = hasSource && inCombat && _model.CanGrantNext;
                _btnRecoverAll.Visible = hasSource && inCombat && _model.RecoverMode == SublimeWayRecoverMode.BulkAll;
                _btnRecoverAll.Enabled = hasSource && inCombat && _model.CanRecoverAll;
            } finally {
                for (int i = _lanes.Length - 1; i >= 0; i--) {
                    _lanes[i].CardsPanel.ResumeLayout();
                }
                _lanesHost.ResumeLayout();
                _lanesHost.AutoScroll = true;
            }
        }

        private ManeuverCardControl CreateManeuverCard(
            SublimeWayManeuverEntry entry,
            string buttonText,
            Color topAccentColor,
            string? verb,
            Color? buttonBackColor = null,
            Color? buttonForeColor = null,
            bool buttonEnabled = true) {
            var card = new ManeuverCardControl(entry.Element) {
                IsSelected = IsElementSelected(entry.Element)
            };
            card.SetCustomAction(
                buttonText: buttonText,
                topAccentColor: topAccentColor,
                buttonBackColor: buttonBackColor,
                buttonForeColor: buttonForeColor,
                buttonEnabled: buttonEnabled);

            card.CardClicked += (s, e) => SelectManeuverElement(entry.Element, card);
            if (buttonEnabled && !string.IsNullOrEmpty(verb)) {
                card.ActionClicked += (s, e) => ExecuteManeuverTransition(entry, verb!);
            }
            return card;
        }

        private void SelectManeuverElement(SubsystemElement element, ManeuverCardControl? clickedCard) {
            _selectedElement = element;
            _detailsControl.SetManeuver(element);
            foreach (var lane in _lanes) {
                foreach (var c in lane.Cards) {
                    c.IsSelected = ReferenceEquals(c, clickedCard);
                }
            }
            UpdateStanceRowSelectionVisuals();
        }

        private void ExecuteManeuverTransition(SublimeWayManeuverEntry entry, string verb) {
            _selectedElement = entry.Element;
            _detailsControl.SetManeuver(entry.Element);
            _model.ExecuteManeuverVerb(entry, verb);
            NotifyHostAndRefresh();
        }

        private void RefreshStances() {
            _stanceRows.Clear();
            _stancesListPanel.SuspendLayout();
            try {
                _stancesListPanel.Controls.Clear();

                _lblStancesHeader.Text = $"Active Stances ({_model.ActiveStanceCount}/{_model.MaxActiveStances})";
                _lblStancesWarning.Visible = _model.IsStancesOverCapacity;
                if (_model.IsStancesOverCapacity) {
                    _lblStancesWarning.Text = $"Over Capacity ({_model.ActiveStanceCount}/{_model.MaxActiveStances})";
                }

                _lblNoStances.Visible = _model.Stances.Count == 0;

                // Add in reverse order for DockStyle.Top stacking
                for (int i = _model.Stances.Count - 1; i >= 0; i--) {
                    var modelEntry = _model.Stances[i];
                    var rowEntry = new StanceRowEntry(modelEntry);
                    var row = CreateStanceRowControl(rowEntry);
                    _stancesListPanel.Controls.Add(row);
                    _stanceRows.Insert(0, rowEntry);
                }
            } finally {
                _stancesListPanel.ResumeLayout();
            }
        }

        private Control CreateStanceRowControl(StanceRowEntry rowEntry) {
            var entry = rowEntry.Entry;
            bool active = entry.IsActive;
            bool isSelected = IsElementSelected(entry.Element);
            var row = new Panel {
                Dock = DockStyle.Top,
                Height = 52,
                Margin = new Padding(0, 0, 0, 4),
                Padding = new Padding(10, 6, 8, 6),
                BackColor = GetStanceRowBackColor(active, isSelected),
                Cursor = Cursors.Hand
            };
            rowEntry.RowPanel = row;

            row.Paint += (s, e) => {
                bool selected = IsElementSelected(entry.Element);
                Color borderColor = active ? BrandBlue : (selected ? Color.FromArgb(71, 85, 105) : BorderSoft);
                using (var pen = new Pen(borderColor, (active || selected) ? 1.5f : 1f)) {
                    e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);
                }
            };

            var lblTitle = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(10f, FontStyle.Bold),
                ForeColor = active ? BrandBlue : TextMain,
                Text = entry.Element.Name,
                Cursor = Cursors.Hand
            };

            int level = ManeuverDisplayHelper.GetLevel(entry.Element);
            string discipline = ManeuverDisplayHelper.GetDiscipline(entry.Element);
            var lblMeta = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(9f),
                ForeColor = TextMuted,
                Text = $"{discipline} · Lvl {level}",
                Cursor = Cursors.Hand
            };

            row.Controls.Add(lblMeta);
            row.Controls.Add(lblTitle);

            var actionHost = new Panel {
                Dock = DockStyle.Right,
                Width = 70,
                BackColor = Color.Transparent
            };
            var btnStanceAction = new Button {
                Size = new Size(64, 26),
                Location = new Point(4, (40 - 26) / 2),
                FlatStyle = FlatStyle.Flat,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                BackColor = active ? BrandBlue : Color.White,
                ForeColor = active ? Color.White : BrandBlue,
                Text = active ? "Active" : "Initiate",
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            btnStanceAction.FlatAppearance.BorderColor = BrandBlue;
            btnStanceAction.FlatAppearance.BorderSize = 1;
            btnStanceAction.Click += (s, e) => OnStanceButtonClicked(rowEntry);
            actionHost.Controls.Add(btnStanceAction);
            row.Controls.Add(actionHost);

            row.Click += (s, e) => OnStanceRowSelected(rowEntry);
            lblTitle.Click += (s, e) => OnStanceRowSelected(rowEntry);
            lblMeta.Click += (s, e) => OnStanceRowSelected(rowEntry);

            var spacer = new Panel {
                Dock = DockStyle.Top,
                Height = 4,
                BackColor = Color.Transparent
            };

            var container = new Panel {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.Transparent
            };
            container.Controls.Add(spacer);
            container.Controls.Add(row);
            return container;
        }

        private bool IsElementSelected(SubsystemElement element) =>
            _selectedElement != null && string.Equals(_selectedElement.Name, element.Name, StringComparison.OrdinalIgnoreCase);

        private static Color GetStanceRowBackColor(bool active, bool isSelected) =>
            isSelected ? BrandBlueSoft : (active ? Color.White : Color.FromArgb(248, 250, 252));

        private void UpdateStanceRowSelectionVisuals() {
            foreach (var rowEntry in _stanceRows) {
                if (rowEntry.RowPanel == null) continue;
                rowEntry.RowPanel.BackColor = GetStanceRowBackColor(rowEntry.Entry.IsActive, IsElementSelected(rowEntry.Entry.Element));
                rowEntry.RowPanel.Invalidate();
            }
        }

        private void OnStanceRowSelected(StanceRowEntry rowEntry) {
            SelectManeuverElement(rowEntry.Entry.Element, null);
        }

        private void OnStanceButtonClicked(StanceRowEntry rowEntry) {
            _selectedElement = rowEntry.Entry.Element;
            _detailsControl.SetManeuver(rowEntry.Entry.Element);
            _model.ToggleStance(rowEntry.Entry);
            NotifyHostAndRefresh();
        }

        private void NotifyHostAndRefresh() {
            _host.RequestRecalculate();
            _host.RequestEffectsRefresh();
            _host.RequestTimelineRefresh();
        }

        private sealed class ManeuverLaneDescriptor {
            public Panel HeaderRow { get; }
            public Label HeaderLabel { get; }
            public FlowLayoutPanel CardsPanel { get; }
            public List<ManeuverCardControl> Cards { get; }
            public string EmptyHeaderText { get; }
            public Func<bool, bool, bool> IsVisible { get; }
            public Func<string> GetHeaderText { get; }
            public Func<IReadOnlyList<SublimeWayManeuverEntry>> GetEntries { get; }
            public Func<SublimeWayManeuverEntry, ManeuverCardControl> BuildCard { get; }

            public ManeuverLaneDescriptor(
                Panel headerRow,
                Label headerLabel,
                FlowLayoutPanel cardsPanel,
                List<ManeuverCardControl> cards,
                string emptyHeaderText,
                Func<bool, bool, bool> isVisible,
                Func<string> getHeaderText,
                Func<IReadOnlyList<SublimeWayManeuverEntry>> getEntries,
                Func<SublimeWayManeuverEntry, ManeuverCardControl> buildCard) {
                HeaderRow = headerRow;
                HeaderLabel = headerLabel;
                CardsPanel = cardsPanel;
                Cards = cards;
                EmptyHeaderText = emptyHeaderText;
                IsVisible = isVisible;
                GetHeaderText = getHeaderText;
                GetEntries = getEntries;
                BuildCard = buildCard;
            }
        }

        private sealed class StanceRowEntry {
            public SublimeWayStanceEntry Entry { get; }
            public Panel? RowPanel { get; set; }

            public StanceRowEntry(SublimeWayStanceEntry entry) {
                Entry = entry;
            }
        }
    }
}
