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
        private const string SubsystemId = "martial_maneuvers";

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

        private readonly ISubsystemUIHost _host;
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
        private string _selectedSource = "";
        private string? _activeRoundGrantVerb;
        private SubsystemElement? _selectedElement;

        public ManeuverDetailsControl DetailsControl => _detailsControl;
        public TimelinePanel TimelinePanel => _timelinePanel;
        public string ActiveStancesHeaderText => _lblStancesHeader.Text;
        public bool IsStancesOverCapacity => _lblStancesWarning.Visible;
        public string StancesWarningText => _lblStancesWarning.Visible ? _lblStancesWarning.Text : "";
        public IReadOnlyList<string> SourceTabLabels => _sourceTabLabels;
        public string SelectedSource => _selectedSource;
        public bool IsInCombat => _host.Session.Timeline.Combat;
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
            _stanceRows.Where(r => r.IsActive).Select(r => r.Slot.Element ?? "").Where(n => !string.IsNullOrEmpty(n)).ToList();

        public SublimeWayTabPage(ISubsystemUIHost host) {
            _host = host ?? throw new ArgumentNullException(nameof(host));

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

            _detailsControl = new ManeuverDetailsControl {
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

            _readiedHeaderRow = new Panel {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = Color.Transparent
            };

            _lblReadiedHeader = new Label {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = TextMain,
                Text = "Readied (0/0)",
                Padding = new Padding(0, 4, 8, 0)
            };

            _lblReadiedWarning = new Label {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = AppFonts.Scala(7.5f, FontStyle.Bold),
                BackColor = WarnBg,
                ForeColor = WarnText,
                Padding = new Padding(6, 3, 6, 3),
                Margin = new Padding(4, 3, 0, 3),
                Text = "Over Capacity",
                Visible = false
            };

            _readiedHeaderRow.Controls.Add(_lblReadiedWarning);
            _readiedHeaderRow.Controls.Add(_lblReadiedHeader);

            _readiedCardsPanel = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 226),
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 12)
            };

            _knownHeaderRow = new Panel {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = Color.Transparent
            };

            _lblKnownHeader = new Label {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = TextMain,
                Text = "Known (0)",
                Padding = new Padding(0, 4, 8, 0)
            };
            _knownHeaderRow.Controls.Add(_lblKnownHeader);

            _knownCardsPanel = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 12)
            };

            _availableHeaderRow = new Panel {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = Color.Transparent,
                Visible = false
            };

            _lblAvailableHeader = new Label {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = TextMain,
                Text = "Available (0)",
                Padding = new Padding(0, 4, 8, 0)
            };
            _availableHeaderRow.Controls.Add(_lblAvailableHeader);

            _availableCardsPanel = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 12),
                Visible = false
            };

            _withheldHeaderRow = new Panel {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = Color.Transparent,
                Visible = false
            };

            _lblWithheldHeader = new Label {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = TextMain,
                Text = "Withheld (0)",
                Padding = new Padding(0, 4, 8, 0)
            };

            _btnGrantNext = new Button {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Height = 24,
                FlatStyle = FlatStyle.Flat,
                Font = AppFonts.Scala(8f, FontStyle.Bold),
                BackColor = WarnBg,
                ForeColor = WarnText,
                Text = "Grant Next / Reshuffle",
                Padding = new Padding(8, 2, 8, 2),
                Cursor = Cursors.Hand,
                Visible = false
            };
            _btnGrantNext.FlatAppearance.BorderColor = WithheldAmber;
            _btnGrantNext.Click += (s, e) => PerformGrantNextClick();

            _withheldHeaderRow.Controls.Add(_btnGrantNext);
            _withheldHeaderRow.Controls.Add(_lblWithheldHeader);

            _withheldCardsPanel = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 12),
                Visible = false
            };

            _expendedHeaderRow = new Panel {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = Color.Transparent,
                Visible = false
            };

            _lblExpendedHeader = new Label {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = TextMain,
                Text = "Expended (0)",
                Padding = new Padding(0, 4, 8, 0)
            };

            _btnRecoverAll = new Button {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Height = 24,
                FlatStyle = FlatStyle.Flat,
                Font = AppFonts.Scala(8f, FontStyle.Bold),
                BackColor = WarnBg,
                ForeColor = WarnText,
                Text = "Recover All (Swift + Attack)",
                Padding = new Padding(8, 2, 8, 2),
                Cursor = Cursors.Hand,
                Visible = false
            };
            _btnRecoverAll.FlatAppearance.BorderColor = WithheldAmber;
            _btnRecoverAll.Click += (s, e) => PerformRecoverAllClick();

            _expendedHeaderRow.Controls.Add(_btnRecoverAll);
            _expendedHeaderRow.Controls.Add(_lblExpendedHeader);

            _expendedCardsPanel = new FlowLayoutPanel {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 12),
                Visible = false
            };

            // Top-to-bottom visual order
            _lanesHost.Controls.Add(_readiedHeaderRow);
            _lanesHost.Controls.Add(_readiedCardsPanel);
            _lanesHost.Controls.Add(_knownHeaderRow);
            _lanesHost.Controls.Add(_knownCardsPanel);
            _lanesHost.Controls.Add(_availableHeaderRow);
            _lanesHost.Controls.Add(_availableCardsPanel);
            _lanesHost.Controls.Add(_withheldHeaderRow);
            _lanesHost.Controls.Add(_withheldCardsPanel);
            _lanesHost.Controls.Add(_expendedHeaderRow);
            _lanesHost.Controls.Add(_expendedCardsPanel);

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

        public void RefreshTab() {
            var engine = _host.Session.GetSubsystem(SubsystemId);
            RefreshStances(engine);
            RefreshSourceTabs(engine);
            RefreshManeuverLanes(engine);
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
            _selectedSource = source;
            var engine = _host.Session.GetSubsystem(SubsystemId);
            RefreshSourceTabs(engine);
            RefreshManeuverLanes(engine);
        }

        public void ClickStance(string stanceName) {
            var entry = _stanceRows.FirstOrDefault(r =>
                string.Equals(r.Slot.Element, stanceName, StringComparison.OrdinalIgnoreCase));
            if (entry != null) {
                OnStanceRowClicked(entry);
            }
        }

        private void RefreshSourceTabs(SubsystemEngine? engine) {
            _sourceTabLabels.Clear();
            _sourceTabsPanel.SuspendLayout();
            try {
                _sourceTabsPanel.Controls.Clear();
                if (engine == null) {
                    _selectedSource = "";
                    return;
                }

                var sources = engine.GetActiveSources();
                if (sources.Count == 0) {
                    _selectedSource = "";
                    return;
                }

                if (string.IsNullOrEmpty(_selectedSource) ||
                    !sources.Any(s => string.Equals(s, _selectedSource, StringComparison.OrdinalIgnoreCase))) {
                    _selectedSource = sources[0];
                }

                foreach (var src in sources) {
                    string label = FormatSourceTabLabel(engine, src);
                    _sourceTabLabels.Add(label);

                    bool isSelected = string.Equals(src, _selectedSource, StringComparison.OrdinalIgnoreCase);
                    var btn = new Button {
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        Height = 28,
                        FlatStyle = FlatStyle.Flat,
                        Font = AppFonts.Scala(8.5f, isSelected ? FontStyle.Bold : FontStyle.Regular),
                        BackColor = isSelected ? BrandBlue : Color.White,
                        ForeColor = isSelected ? Color.White : TextMain,
                        Margin = new Padding(0, 0, 6, 0),
                        Padding = new Padding(10, 3, 10, 3),
                        Text = label,
                        Cursor = Cursors.Hand
                    };
                    btn.FlatAppearance.BorderColor = isSelected ? BrandBlue : BorderSoft;
                    string capturedSource = src;
                    btn.Click += (s, e) => SelectSource(capturedSource);
                    _sourceTabsPanel.Controls.Add(btn);
                }
            } finally {
                _sourceTabsPanel.ResumeLayout();
            }
        }

        private string FormatSourceTabLabel(SubsystemEngine engine, string source) {
            if (string.Equals(source, "Feats", StringComparison.OrdinalIgnoreCase)) {
                return "Martial Study (Feat)";
            }

            string key = source.ToLowerInvariant();
            int il = _host.Session.GetStatistic($"initiator level:{key}")?.Value ?? 0;
            int readiedCapacity = _host.Session.GetStatistic($"maneuvers readied:{key}")?.Value ?? 0;
            var slots = engine.GetSlots("maneuvers", source);
            int readiedCount = slots.Count(s =>
                !string.IsNullOrEmpty(s.Element) &&
                !string.Equals(s.State, "unreadied", StringComparison.OrdinalIgnoreCase));

            return $"{source} · IL {il} ({readiedCount}/{readiedCapacity})";
        }

        public void PerformGrantNextClick() {
            if (_btnGrantNext.Visible && _btnGrantNext.Enabled && !string.IsNullOrEmpty(_activeRoundGrantVerb)) {
                ExecuteSourceVerb(_activeRoundGrantVerb!, $"Grant Next ({_selectedSource})");
            }
        }

        public void PerformRecoverAllClick() {
            if (_btnRecoverAll.Visible && _btnRecoverAll.Enabled) {
                ExecuteSourceVerb("recover", $"Recover All ({_selectedSource})");
            }
        }

        private void RefreshManeuverLanes(SubsystemEngine? engine) {
            _readiedCards.Clear();
            _knownCards.Clear();
            _availableCards.Clear();
            _withheldCards.Clear();
            _expendedCards.Clear();
            _activeRoundGrantVerb = null;

            bool inCombat = _host.Session.Timeline.Combat;

            _lanesHost.SuspendLayout();
            _lanesHost.AutoScrollPosition = Point.Empty;
            _lanesHost.AutoScroll = false;
            _readiedCardsPanel.SuspendLayout();
            _knownCardsPanel.SuspendLayout();
            _availableCardsPanel.SuspendLayout();
            _withheldCardsPanel.SuspendLayout();
            _expendedCardsPanel.SuspendLayout();
            try {
                _readiedCardsPanel.Controls.Clear();
                _knownCardsPanel.Controls.Clear();
                _availableCardsPanel.Controls.Clear();
                _withheldCardsPanel.Controls.Clear();
                _expendedCardsPanel.Controls.Clear();

                _readiedHeaderRow.Visible = !inCombat;
                _readiedCardsPanel.Visible = !inCombat;
                _knownHeaderRow.Visible = !inCombat;
                _knownCardsPanel.Visible = !inCombat;

                _availableHeaderRow.Visible = inCombat;
                _availableCardsPanel.Visible = inCombat;
                _expendedHeaderRow.Visible = inCombat;
                _expendedCardsPanel.Visible = inCombat;

                if (engine == null || string.IsNullOrEmpty(_selectedSource)) {
                    _lblReadiedHeader.Text = "Readied (0/0)";
                    _lblReadiedWarning.Visible = false;
                    _lblKnownHeader.Text = "Known (0)";
                    _lblAvailableHeader.Text = "Available (0)";
                    _lblWithheldHeader.Text = "Withheld (0)";
                    _lblExpendedHeader.Text = "Expended (0)";
                    _withheldHeaderRow.Visible = false;
                    _withheldCardsPanel.Visible = false;
                    _btnGrantNext.Visible = false;
                    _btnRecoverAll.Visible = false;
                    return;
                }

                var slots = engine.GetSlots("maneuvers", _selectedSource);

                if (!inCombat) {
                    _withheldHeaderRow.Visible = false;
                    _withheldCardsPanel.Visible = false;
                    _btnGrantNext.Visible = false;
                    _btnRecoverAll.Visible = false;

                    int readiedCapacity = _host.Session.GetStatistic($"maneuvers readied:{_selectedSource.ToLowerInvariant()}")?.Value ?? 0;

                    var readiedEntries = new List<(SubsystemSlot Slot, int Index, SubsystemElement Element)>();
                    var knownEntries = new List<(SubsystemSlot Slot, int Index, SubsystemElement Element)>();

                    for (int i = 0; i < slots.Count; i++) {
                        var slot = slots[i];
                        if (string.IsNullOrEmpty(slot.Element)) continue;
                        var elem = engine.GetElement(slot.Element!);
                        if (elem == null) continue;

                        if (string.Equals(slot.State, "unreadied", StringComparison.OrdinalIgnoreCase)) {
                            knownEntries.Add((slot, i, elem));
                        } else {
                            readiedEntries.Add((slot, i, elem));
                        }
                    }

                    _lblReadiedHeader.Text = $"Readied ({readiedEntries.Count}/{readiedCapacity})";
                    _lblReadiedWarning.Visible = readiedEntries.Count > readiedCapacity;
                    _lblKnownHeader.Text = $"Known ({knownEntries.Count})";

                    foreach (var entry in readiedEntries) {
                        var card = CreateOutOfCombatCard(entry.Element, entry.Index, isReadied: true);
                        _readiedCards.Add(card);
                        _readiedCardsPanel.Controls.Add(card);
                    }

                    foreach (var entry in knownEntries) {
                        var card = CreateOutOfCombatCard(entry.Element, entry.Index, isReadied: false);
                        _knownCards.Add(card);
                        _knownCardsPanel.Controls.Add(card);
                    }
                    return;
                }

                var feature = GetSelectedSourceFeature();
                bool hasWithheldLane = HasWithheldDeckBehavior(feature, slots);
                _activeRoundGrantVerb = feature != null &&
                    feature.Lifecycle.TryGetValue("on_combat_round", out var roundVerb) &&
                    !string.IsNullOrEmpty(roundVerb)
                    ? roundVerb
                    : null;

                string? recoverSelector = GetRecoverSelector(feature);
                bool hasBulkRecover = string.Equals(recoverSelector, "all", StringComparison.OrdinalIgnoreCase);
                bool hasSelectRecover = string.Equals(recoverSelector, "select", StringComparison.OrdinalIgnoreCase);

                var availableEntries = new List<(SubsystemSlot Slot, int Index, SubsystemElement Element)>();
                var withheldEntries = new List<(SubsystemSlot Slot, int Index, SubsystemElement Element)>();
                var expendedEntries = new List<(SubsystemSlot Slot, int Index, SubsystemElement Element)>();

                for (int i = 0; i < slots.Count; i++) {
                    var slot = slots[i];
                    if (string.IsNullOrEmpty(slot.Element)) continue;
                    var elem = engine.GetElement(slot.Element!);
                    if (elem == null) continue;

                    if (string.Equals(slot.State, "available", StringComparison.OrdinalIgnoreCase)) {
                        availableEntries.Add((slot, i, elem));
                    } else if (string.Equals(slot.State, "withheld", StringComparison.OrdinalIgnoreCase)) {
                        withheldEntries.Add((slot, i, elem));
                    } else if (string.Equals(slot.State, "expended", StringComparison.OrdinalIgnoreCase)) {
                        expendedEntries.Add((slot, i, elem));
                    }
                }

                _withheldHeaderRow.Visible = hasWithheldLane;
                _withheldCardsPanel.Visible = hasWithheldLane;
                _btnGrantNext.Visible = hasWithheldLane && !string.IsNullOrEmpty(_activeRoundGrantVerb);

                _btnRecoverAll.Visible = hasBulkRecover;
                _btnRecoverAll.Enabled = hasBulkRecover && expendedEntries.Count > 0;

                _lblAvailableHeader.Text = $"Available ({availableEntries.Count})";
                _lblWithheldHeader.Text = $"Withheld ({withheldEntries.Count})";
                _lblExpendedHeader.Text = $"Expended ({expendedEntries.Count})";

                foreach (var entry in availableEntries) {
                    var card = CreateCombatCard(entry.Element, entry.Index, "Initiate", ReadiedGreen, BrandBlue, Color.White, true, "expend");
                    _availableCards.Add(card);
                    _availableCardsPanel.Controls.Add(card);
                }

                if (hasWithheldLane) {
                    foreach (var entry in withheldEntries) {
                        var card = CreateCombatCard(entry.Element, entry.Index, "Locked in deck", WithheldAmber, Color.White, TextMuted, false, null);
                        _withheldCards.Add(card);
                        _withheldCardsPanel.Controls.Add(card);
                    }
                }

                foreach (var entry in expendedEntries) {
                    var card = hasSelectRecover
                        ? CreateCombatCard(entry.Element, entry.Index, "Recover", ExpendedRed, WarnBg, WarnText, true, "recover")
                        : CreateCombatCard(entry.Element, entry.Index, "Expended", ExpendedRed, Color.White, TextMuted, false, null);
                    _expendedCards.Add(card);
                    _expendedCardsPanel.Controls.Add(card);
                }
            } finally {
                _expendedCardsPanel.ResumeLayout();
                _withheldCardsPanel.ResumeLayout();
                _availableCardsPanel.ResumeLayout();
                _knownCardsPanel.ResumeLayout();
                _readiedCardsPanel.ResumeLayout();
                _lanesHost.ResumeLayout();
                _lanesHost.AutoScroll = true;
            }
        }

        private SubsystemFeature? GetSelectedSourceFeature() {
            if (string.IsNullOrEmpty(_selectedSource)) return null;
            if (_host.Session.Catalog.TryGetClass(_selectedSource, out var cls) &&
                cls.Subsystems != null &&
                cls.Subsystems.TryGetValue(SubsystemId, out var feature)) {
                return feature;
            }
            return null;
        }

        private static bool HasWithheldDeckBehavior(SubsystemFeature? feature, IReadOnlyList<SubsystemSlot> slots) {
            if (slots.Any(s => string.Equals(s.State, "withheld", StringComparison.OrdinalIgnoreCase))) {
                return true;
            }
            if (feature == null) return false;
            if (feature.Lifecycle.ContainsKey("on_combat_round")) return true;
            return feature.Verbs.Values
                .SelectMany(steps => steps)
                .Any(step => string.Equals(step.ToState, "withheld", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(step.FromState, "withheld", StringComparison.OrdinalIgnoreCase));
        }

        private static string? GetRecoverSelector(SubsystemFeature? feature) {
            if (feature == null || !feature.Verbs.TryGetValue("recover", out var steps)) {
                return null;
            }
            return steps.FirstOrDefault(s => string.Equals(s.SlotGroup, "maneuvers", StringComparison.OrdinalIgnoreCase))?.Selector;
        }

        private ManeuverCardControl CreateOutOfCombatCard(SubsystemElement element, int slotIndex, bool isReadied) {
            var card = new ManeuverCardControl(element) {
                IsSelected = _selectedElement != null && string.Equals(_selectedElement.Name, element.Name, StringComparison.OrdinalIgnoreCase)
            };
            card.SetCustomAction(
                buttonText: isReadied ? "Unready" : "Ready",
                topAccentColor: isReadied ? ReadiedGreen : TextMuted);

            card.CardClicked += (s, e) => SelectManeuverElement(element, card);
            card.ActionClicked += (s, e) => ExecuteManeuverTransition(element, slotIndex, isReadied ? "unready" : "ready");
            return card;
        }

        private ManeuverCardControl CreateCombatCard(
            SubsystemElement element,
            int slotIndex,
            string buttonText,
            Color topAccentColor,
            Color buttonBackColor,
            Color buttonForeColor,
            bool buttonEnabled,
            string? verb) {
            var card = new ManeuverCardControl(element) {
                IsSelected = _selectedElement != null && string.Equals(_selectedElement.Name, element.Name, StringComparison.OrdinalIgnoreCase)
            };
            card.SetCustomAction(
                buttonText: buttonText,
                topAccentColor: topAccentColor,
                buttonBackColor: buttonBackColor,
                buttonForeColor: buttonForeColor,
                buttonEnabled: buttonEnabled);

            card.CardClicked += (s, e) => SelectManeuverElement(element, card);
            if (buttonEnabled && !string.IsNullOrEmpty(verb)) {
                card.ActionClicked += (s, e) => ExecuteManeuverTransition(element, slotIndex, verb!);
            }
            return card;
        }

        private void SelectManeuverElement(SubsystemElement element, ManeuverCardControl clickedCard) {
            _selectedElement = element;
            _detailsControl.SetManeuver(element);
            foreach (var c in _readiedCards) c.IsSelected = ReferenceEquals(c, clickedCard);
            foreach (var c in _knownCards) c.IsSelected = ReferenceEquals(c, clickedCard);
            foreach (var c in _availableCards) c.IsSelected = ReferenceEquals(c, clickedCard);
            foreach (var c in _withheldCards) c.IsSelected = ReferenceEquals(c, clickedCard);
            foreach (var c in _expendedCards) c.IsSelected = ReferenceEquals(c, clickedCard);
        }

        private void ExecuteSourceVerb(string verb, string actionName) {
            if (string.IsNullOrEmpty(_selectedSource)) return;
            _host.Session.PerformAction(new SheetAction {
                Name = actionName,
                Subsystem = SubsystemId,
                SlotGroup = "maneuvers",
                Source = _selectedSource,
                Verb = verb
            });

            NotifyHostAndRefresh();
        }

        private void ExecuteManeuverTransition(SubsystemElement element, int slotIndex, string verb) {
            _selectedElement = element;
            _detailsControl.SetManeuver(element);

            _host.Session.PerformAction(new SheetAction {
                Name = $"{verb} {element.Name}",
                Subsystem = SubsystemId,
                SlotGroup = "maneuvers",
                SlotIndex = slotIndex,
                Source = _selectedSource,
                Verb = verb
            });

            NotifyHostAndRefresh();
        }

        private void RefreshStances(SubsystemEngine? engine) {
            _stanceRows.Clear();
            _stancesListPanel.SuspendLayout();
            try {
                _stancesListPanel.Controls.Clear();

                if (engine == null) {
                    _lblStancesHeader.Text = "Active Stances (0/1)";
                    _lblStancesWarning.Visible = false;
                    _lblNoStances.Visible = true;
                    return;
                }

                var sources = engine.GetActiveSources();
                var entries = new List<StanceRowEntry>();
                foreach (var src in sources) {
                    var slots = engine.GetSlots("stances", src);
                    for (int i = 0; i < slots.Count; i++) {
                        var slot = slots[i];
                        if (string.IsNullOrEmpty(slot.Element)) continue;
                        var elem = engine.GetElement(slot.Element!);
                        if (elem == null) continue;
                        entries.Add(new StanceRowEntry(slot, i, src, elem));
                    }
                }

                int activeCount = entries.Count(e => e.IsActive);
                int maxActive = Math.Max(1, _host.Session.GetStatistic("active stances")?.Value ?? 1);
                _lblStancesHeader.Text = $"Active Stances ({activeCount}/{maxActive})";
                _lblStancesWarning.Visible = activeCount > maxActive;
                if (activeCount > maxActive) {
                    _lblStancesWarning.Text = $"Over Capacity ({activeCount}/{maxActive})";
                }

                _lblNoStances.Visible = entries.Count == 0;

                // Add in reverse order for DockStyle.Top stacking
                for (int i = entries.Count - 1; i >= 0; i--) {
                    var entry = entries[i];
                    var row = CreateStanceRowControl(entry);
                    _stancesListPanel.Controls.Add(row);
                    _stanceRows.Insert(0, entry);
                }
            } finally {
                _stancesListPanel.ResumeLayout();
            }
        }

        private Control CreateStanceRowControl(StanceRowEntry entry) {
            bool active = entry.IsActive;
            var row = new Panel {
                Dock = DockStyle.Top,
                Height = 42,
                Margin = new Padding(0, 0, 0, 4),
                Padding = new Padding(28, 5, 8, 5),
                BackColor = active ? Color.White : Color.FromArgb(248, 250, 252),
                Cursor = Cursors.Hand
            };

            row.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color borderColor = active ? BrandBlue : BorderSoft;
                using (var pen = new Pen(borderColor, active ? 1.5f : 1f)) {
                    e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);
                }

                var dotRect = new Rectangle(9, (row.Height - 12) / 2, 12, 12);
                using (var ringPen = new Pen(active ? BrandBlue : TextMuted, 1.5f)) {
                    e.Graphics.DrawEllipse(ringPen, dotRect);
                }
                if (active) {
                    var innerRect = new Rectangle(dotRect.X + 3, dotRect.Y + 3, 6, 6);
                    using (var fill = new SolidBrush(BrandBlue)) {
                        e.Graphics.FillEllipse(fill, innerRect);
                    }
                }
            };

            var lblTitle = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(8.5f, FontStyle.Bold),
                ForeColor = active ? BrandBlue : TextMain,
                Text = entry.Element.Name,
                Cursor = Cursors.Hand
            };

            int level = ManeuverDisplayHelper.GetLevel(entry.Element);
            string discipline = ManeuverDisplayHelper.GetDiscipline(entry.Element);
            var lblMeta = new Label {
                Dock = DockStyle.Top,
                AutoSize = true,
                Font = AppFonts.Scala(7.5f),
                ForeColor = TextMuted,
                Text = $"{discipline} · Lvl {level}",
                Cursor = Cursors.Hand
            };

            row.Controls.Add(lblMeta);
            row.Controls.Add(lblTitle);

            if (active) {
                var badgeHost = new Panel {
                    Dock = DockStyle.Right,
                    Width = 52,
                    BackColor = Color.Transparent
                };
                var lblBadge = new Label {
                    AutoSize = true,
                    Font = AppFonts.Scala(7f, FontStyle.Bold),
                    BackColor = BrandBlueSoft,
                    ForeColor = BrandBlue,
                    Padding = new Padding(5, 2, 5, 2),
                    Text = "Active",
                    Location = new Point(4, 2),
                    Cursor = Cursors.Hand
                };
                lblBadge.Click += (s, e) => OnStanceRowClicked(entry);
                badgeHost.Click += (s, e) => OnStanceRowClicked(entry);
                badgeHost.Controls.Add(lblBadge);
                row.Controls.Add(badgeHost);
            }

            row.Click += (s, e) => OnStanceRowClicked(entry);
            lblTitle.Click += (s, e) => OnStanceRowClicked(entry);
            lblMeta.Click += (s, e) => OnStanceRowClicked(entry);

            var spacer = new Panel {
                Dock = DockStyle.Top,
                Height = 4,
                BackColor = Color.Transparent
            };

            var container = new Panel {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.Transparent
            };
            container.Controls.Add(spacer);
            container.Controls.Add(row);
            return container;
        }

        private void OnStanceRowClicked(StanceRowEntry entry) {
            _selectedElement = entry.Element;
            _detailsControl.SetManeuver(entry.Element);

            string verb = entry.IsActive ? "exit_stance" : "adopt_stance";
            _host.Session.PerformAction(new SheetAction {
                Name = $"{(entry.IsActive ? "Exit" : "Adopt")} {entry.Element.Name}",
                Subsystem = SubsystemId,
                SlotGroup = "stances",
                SlotIndex = entry.SlotIndex,
                Source = entry.Source,
                Verb = verb
            });

            NotifyHostAndRefresh();
        }

        private void NotifyHostAndRefresh() {
            _host.RequestRecalculate();
            _host.RequestEffectsRefresh();
            _host.RequestTimelineRefresh();
            RefreshTab();
        }

        private sealed class StanceRowEntry {
            public SubsystemSlot Slot { get; }
            public int SlotIndex { get; }
            public string Source { get; }
            public SubsystemElement Element { get; }
            public bool IsActive => string.Equals(Slot.State, "active", StringComparison.OrdinalIgnoreCase);

            public StanceRowEntry(SubsystemSlot slot, int slotIndex, string source, SubsystemElement element) {
                Slot = slot;
                SlotIndex = slotIndex;
                Source = source;
                Element = element;
            }
        }
    }
}
