using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI {
    public sealed class TopStripTradeRowView : Panel {
        private readonly Label _lblReplaced;
        private readonly Label _lblArrow;
        private readonly Label _lblGained;
        private readonly Label? _lblWarning;
        private readonly Button? _btnRestore;

        public string ModificationId { get; }
        public string ReplacedTraitText => _lblReplaced.Text;
        public string ModificationNameText => _lblGained.Text;
        public Label? WarningBadge => _lblWarning;
        public Button? RestoreButton => _btnRestore;

        public event EventHandler? RestoreClicked;

        public TopStripTradeRowView(TopStripTradeRow trade, ToolTip toolTip) {
            if (trade == null) throw new ArgumentNullException(nameof(trade));
            ModificationId = trade.ModificationId;

            SuspendLayout();
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Color.Transparent;
            Margin = new Padding(0, 0, 0, 3);
            Padding = new Padding(0);

            int cursorX = 0;
            const int textY = 2;

            _lblReplaced = new Label {
                Name = "lblTopStripReplaced",
                Text = trade.ReplacedTraitText,
                Font = AppFonts.Scala(8.5f, FontStyle.Strikeout),
                ForeColor = BuildTabPalette.InkFaint,
                AutoSize = true,
                Location = new Point(cursorX, textY)
            };
            Controls.Add(_lblReplaced);
            cursorX += _lblReplaced.PreferredSize.Width + 3;

            _lblArrow = new Label {
                Name = "lblTopStripArrow",
                Text = "→",
                Font = AppFonts.Scala(9f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Brass,
                AutoSize = true,
                Location = new Point(cursorX, textY - 1)
            };
            Controls.Add(_lblArrow);
            cursorX += _lblArrow.PreferredSize.Width + 3;

            _lblGained = new Label {
                Name = "lblTopStripGained",
                Text = trade.ModificationName,
                Font = AppFonts.Scala(8.75f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink,
                AutoSize = true,
                Location = new Point(cursorX, textY)
            };
            Controls.Add(_lblGained);
            cursorX += _lblGained.PreferredSize.Width + 6;

            if (trade.Warnings.Count > 0) {
                _lblWarning = new Label {
                    Name = "lblTopStripWarning",
                    Text = "⚠",
                    Font = AppFonts.Scala(9f, FontStyle.Bold),
                    ForeColor = BuildTabPalette.Brass,
                    AutoSize = true,
                    Location = new Point(cursorX, textY - 1),
                    Visible = true
                };
                string tipText = string.Join("\n", trade.Warnings.Select(w => w.Message));
                toolTip?.SetToolTip(_lblWarning, tipText);
                Controls.Add(_lblWarning);
                cursorX += _lblWarning.PreferredSize.Width + 4;
            }

            if (trade.CanRestore) {
                _btnRestore = new Button {
                    Name = "btnTopStripRestore",
                    Text = "↩",
                    Font = AppFonts.Scala(9f, FontStyle.Regular),
                    ForeColor = BuildTabPalette.InkMuted,
                    BackColor = Color.Transparent,
                    FlatStyle = FlatStyle.Flat,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Padding = new Padding(2, 0, 2, 0),
                    Margin = new Padding(0),
                    Location = new Point(cursorX, textY - 2),
                    Cursor = Cursors.Hand,
                    TabStop = false
                };
                _btnRestore.FlatAppearance.BorderSize = 0;
                _btnRestore.FlatAppearance.MouseOverBackColor = BuildTabPalette.SelectedOptBg;
                toolTip?.SetToolTip(_btnRestore, $"Restore {trade.ReplacedTraitText}");
                _btnRestore.Click += (s, e) => RestoreClicked?.Invoke(this, EventArgs.Empty);
                Controls.Add(_btnRestore);
            }

            ResumeLayout(true);
        }
    }

    public class LevelDetailsControl : UserControl {
        private readonly Panel _scrollHost;
        private readonly Label _lblEmptyState;
        private readonly ToolTip _toolTip;
        private readonly List<FeatSlotCard> _featSlotCards = new List<FeatSlotCard>();
        private readonly List<ReservedFeatSlotCard> _reservedFeatSlotCards = new List<ReservedFeatSlotCard>();
        private readonly List<ClassFeatureSlotCard> _classFeatureSlotCards = new List<ClassFeatureSlotCard>();
        private readonly List<SlotCard> _subsystemSlotCards = new List<SlotCard>();
        private readonly List<TopStripTradeRowView> _topStripTradeRows = new List<TopStripTradeRowView>();
        private Panel? _topStripPanel;
        private Button? _btnTopStripPicker;
        private Label? _lblClassFeaturesHeader;

        private BuildTabCoordinator? _tabCoordinator;
        private PickerCoordinator? _pickerCoordinator;

        public IReadOnlyList<FeatSlotCard> FeatSlotCards => _featSlotCards;
        public IReadOnlyList<ReservedFeatSlotCard> ReservedFeatSlotCards => _reservedFeatSlotCards;
        public IReadOnlyList<ClassFeatureSlotCard> ClassFeatureSlotCards => _classFeatureSlotCards;
        public IReadOnlyList<SlotCard> SubsystemSlotCards => _subsystemSlotCards;
        public bool IsTopStripVisible => _topStripPanel != null && _topStripPanel.Visible;
        public Button? TopStripPickerButton => _btnTopStripPicker;
        public IReadOnlyList<TopStripTradeRowView> TopStripTradeRows => _topStripTradeRows;
        public string ClassFeaturesHeaderText => _lblClassFeaturesHeader?.Text ?? "";

        public LevelDetailsControl() {
            SuspendLayout();
            Font = AppFonts.Default;
            Dock = DockStyle.Fill;
            BackColor = BuildTabPalette.BgCanvas;

            _toolTip = new ToolTip();

            _scrollHost = new Panel {
                Name = "flpLevelDetails",
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = BuildTabPalette.BgCanvas,
                Padding = new Padding(16, 12, 16, 12)
            };
            _scrollHost.SizeChanged += (s, e) => UpdateScrollAndWrapLayout();

            _lblEmptyState = new Label {
                Name = "lblLevelDetailsEmpty",
                Text = "Select or add a level to view progression choices.",
                Font = AppFonts.Scala(9.5f, FontStyle.Italic),
                ForeColor = BuildTabPalette.InkMuted,
                AutoSize = true,
                Location = new Point(16, 16)
            };

            Controls.Add(_scrollHost);
            ResumeLayout(false);
        }

        public void BindCoordinators(BuildTabCoordinator tabCoordinator, PickerCoordinator pickerCoordinator) {
            if (_tabCoordinator != null) {
                _tabCoordinator.RefreshRequested -= OnTabRefreshRequested;
            }
            if (_pickerCoordinator != null) {
                _pickerCoordinator.ActiveTargetChanged -= OnActiveTargetChanged;
            }

            _tabCoordinator = tabCoordinator ?? throw new ArgumentNullException(nameof(tabCoordinator));
            _pickerCoordinator = pickerCoordinator ?? throw new ArgumentNullException(nameof(pickerCoordinator));

            _tabCoordinator.RefreshRequested += OnTabRefreshRequested;
            _pickerCoordinator.ActiveTargetChanged += OnActiveTargetChanged;

            Rebuild();
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                if (_tabCoordinator != null) {
                    _tabCoordinator.RefreshRequested -= OnTabRefreshRequested;
                }
                if (_pickerCoordinator != null) {
                    _pickerCoordinator.ActiveTargetChanged -= OnActiveTargetChanged;
                }
                _toolTip.Dispose();
            }
            base.Dispose(disposing);
        }

        private void OnTabRefreshRequested(RefreshScope scope) {
            if (scope == RefreshScope.CharacterState) {
                Rebuild();
            }
        }

        private void OnActiveTargetChanged(object? sender, EventArgs e) {
            UpdateActiveTargetHighlights();
        }

        private void Rebuild() {
            _scrollHost.SuspendLayout();
            _scrollHost.AutoScrollPosition = Point.Empty;
            _scrollHost.AutoScroll = false;

            foreach (var c in _featSlotCards) c.Dispose();
            foreach (var c in _reservedFeatSlotCards) c.Dispose();
            foreach (var c in _classFeatureSlotCards) c.Dispose();
            foreach (var c in _subsystemSlotCards) c.Dispose();
            foreach (var r in _topStripTradeRows) r.Dispose();
            _featSlotCards.Clear();
            _reservedFeatSlotCards.Clear();
            _classFeatureSlotCards.Clear();
            _subsystemSlotCards.Clear();
            _topStripTradeRows.Clear();
            _topStripPanel = null;
            _btnTopStripPicker = null;
            _lblClassFeaturesHeader = null;

            foreach (Control ctrl in _scrollHost.Controls) {
                if (ctrl != _lblEmptyState) {
                    ctrl.Dispose();
                }
            }
            _scrollHost.Controls.Clear();

            var session = _tabCoordinator?.Session;
            int levelIndex = _tabCoordinator?.SelectedLevelIndex ?? -1;

            if (session == null || levelIndex < 0 || levelIndex >= session.Character.classLevels.Count) {
                _scrollHost.Controls.Add(_lblEmptyState);
                _scrollHost.AutoScroll = true;
                _scrollHost.ResumeLayout(true);
                return;
            }

            int levelNumber = levelIndex + 1;
            var levelSummary = _tabCoordinator!.GetLevelRow(levelIndex);
            var modProjection = _tabCoordinator.GetLevelModificationProjection(levelIndex);
            bool showTopStrip = modProjection.TopStrip.IsVisible;

            var rootStack = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = showTopStrip ? 3 : 2,
                Margin = new Padding(0, 0, 0, 12),
                Padding = new Padding(0, 0, 0, 12),
                BackColor = Color.Transparent
            };
            rootStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            if (showTopStrip) {
                rootStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _topStripPanel = BuildTopStripPanel(levelIndex, modProjection.TopStrip);
                rootStack.Controls.Add(_topStripPanel, 0, 0);
            }

            // 2-column grid (Class Features Granted on left, Feats on right)
            var twoColGrid = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 14),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
            twoColGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            twoColGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            twoColGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Left column: Class Features Granted
            var cfCol = CreateVerticalSectionPanel();
            string cfHeader;
            if (string.IsNullOrWhiteSpace(levelSummary.ClassName)) {
                cfHeader = "CLASS FEATURES";
            } else if (!string.Equals(levelSummary.DisplayClassName, levelSummary.ClassName, StringComparison.OrdinalIgnoreCase)) {
                cfHeader = $"{levelSummary.DisplayClassName.ToUpperInvariant()} ({levelSummary.ClassName.ToUpperInvariant()}) {levelSummary.ClassLevel} FEATURES";
            } else {
                cfHeader = $"{levelSummary.ClassName.ToUpperInvariant()} {levelSummary.ClassLevel} FEATURES";
            }
            _lblClassFeaturesHeader = CreateSectionHeader(cfHeader);
            cfCol.Controls.Add(_lblClassFeaturesHeader);

            var featureRows = modProjection.Features;
            if (string.IsNullOrWhiteSpace(levelSummary.ClassName)) {
                cfCol.Controls.Add(CreateEmptySectionLabel("Select a class above to see class features."));
            } else if (featureRows.Count == 0) {
                cfCol.Controls.Add(CreateEmptySectionLabel($"No new class features at {levelSummary.DisplayClassName} {levelSummary.ClassLevel}."));
            } else {
                foreach (var row in featureRows) {
                    if (string.IsNullOrWhiteSpace(row.DisplayName) && row.ChoiceNodes.Count == 0) {
                        continue;
                    }
                    var cfCard = new ClassFeatureSlotCard(row);

                    var capturedRow = row;
                    cfCard.SwapClicked += (s, e) =>
                        _pickerCoordinator?.OpenClassModificationPicker(levelIndex, capturedRow.FeatureId);
                    cfCard.RestoreClicked += (s, e) => {
                        if (!string.IsNullOrWhiteSpace(capturedRow.SourceModificationId)) {
                            _tabCoordinator?.RemoveFeatureModification(levelIndex, capturedRow.SourceModificationId!);
                        }
                    };
                    cfCard.SubChoiceClicked += (s, desc) =>
                        _pickerCoordinator?.OpenClassFeatureChoicePicker(levelIndex, capturedRow.Slot, capturedRow.FeatureId, desc);
                    cfCard.Cleared += (s, e) =>
                        _pickerCoordinator?.ClearClassFeatureChoice(capturedRow.Slot, capturedRow.FeatureId);

                    _classFeatureSlotCards.Add(cfCard);
                    cfCol.Controls.Add(cfCard);
                }
            }

            // Right column: Feats
            var featCol = CreateVerticalSectionPanel();
            featCol.Margin = new Padding(12, 0, 0, 0);
            featCol.Controls.Add(CreateSectionHeader("FEATS"));

            var featSlotsByLevel = session.GetFeatSlots();
            List<ProgressionSlotKey> levelFeats = featSlotsByLevel.TryGetValue(levelNumber, out var feats)
                ? feats
                : new List<ProgressionSlotKey>();
            var reservedFeatSlots = modProjection.ReservedFeatSlots;

            if (levelFeats.Count == 0 && reservedFeatSlots.Count == 0) {
                featCol.Controls.Add(CreateEmptySectionLabel($"No feats at Level {levelNumber}."));
            } else {
                foreach (var slotKey in levelFeats) {
                    string? chosenFeat = session.GetFeat(slotKey);
                    IReadOnlyList<ValidationWarning> warnings = Array.Empty<ValidationWarning>();
                    if (!string.IsNullOrWhiteSpace(chosenFeat)) {
                        var ctx = new ProgressionChoiceContext(
                            ProgressionChoiceDomain.Feat,
                            chosenFeat!,
                            levelNumber,
                            session.ResolveFeatTargetSource(slotKey),
                            descriptor: null,
                            slot: slotKey);
                        warnings = session.ValidateProgressionChoice(ctx);
                    }

                    string label = FormatFeatSlotLabel(slotKey);
                    var choiceNodes = ChoiceDescriptorResolver.ResolveFeatChoiceNodes(session, slotKey, levelNumber, chosenFeat);
                    var card = new FeatSlotCard(
                        session: session,
                        featSlotKey: slotKey,
                        slotLabel: label,
                        value: chosenFeat,
                        placeholder: "Choose feat…",
                        warnings: warnings,
                        choiceNodes: choiceNodes);

                    var capturedSlot = slotKey;
                    card.Click += (s, e) => _pickerCoordinator?.OpenFeatSlotPicker(levelIndex, capturedSlot);
                    card.SubChoiceClicked += (s, desc) => _pickerCoordinator?.OpenFeatChoicePicker(levelIndex, capturedSlot, desc);
                    card.Cleared += (s, e) => _tabCoordinator?.NotifySessionChanged(RefreshScope.CharacterState);

                    _featSlotCards.Add(card);
                    featCol.Controls.Add(card);
                }

                foreach (var reserved in reservedFeatSlots) {
                    var reservedCard = new ReservedFeatSlotCard(reserved);
                    _reservedFeatSlotCards.Add(reservedCard);
                    featCol.Controls.Add(reservedCard);
                }
            }

            twoColGrid.Controls.Add(cfCol, 0, 0);
            twoColGrid.Controls.Add(featCol, 1, 0);

            // Row 1: Tailored subsystem progression sections (omitted when none exist at this level)
            var subsystemGroups = session.GetProgressionSlots(levelIndex);
            var subCol = CreateVerticalSectionPanel();
            if (subsystemGroups.Count > 0) {
                foreach (var group in subsystemGroups) {
                    subCol.Controls.Add(CreateSectionHeader(group.Label.ToUpperInvariant()));
                    var cardsFlow = CreateCardsRow();
                    cardsFlow.Margin = new Padding(0, 0, 0, 12);

                    for (int i = 0; i < group.SlotCount; i++) {
                        string currentVal = i < group.SelectedElements.Count ? group.SelectedElements[i] : "";
                        IReadOnlyList<ValidationWarning> warnings = Array.Empty<ValidationWarning>();
                        if (!string.IsNullOrWhiteSpace(currentVal)) {
                            var desc = new ChoiceDescriptor(group.SlotGroup, group.Label, "SubsystemElements", group.Filter, group.SlotGroup);
                            var ctx = new ProgressionChoiceContext(
                                ProgressionChoiceDomain.Subsystem,
                                currentVal,
                                levelNumber,
                                group.Source,
                                desc,
                                slot: group.GrantKey,
                                slotIndex: i);
                            warnings = session.ValidateProgressionChoice(ctx);
                        }

                        SubsystemElement? element = ResolveSubsystemElement(session, group.SubsystemId, currentVal);
                        string slotTitle = group.SlotCount > 1 ? $"{group.Label} {i + 1}" : group.Label;
                        var card = new SlotCard(
                            slotLabel: slotTitle,
                            value: currentVal,
                            placeholder: $"Choose {group.ElementType}…",
                            warnings: warnings,
                            subsystemGroup: group,
                            slotIndex: i,
                            element: element);

                        var capturedGroup = group;
                        int capturedIndex = i;
                        card.Click += (s, e) => _pickerCoordinator?.OpenSubsystemSlotPicker(levelIndex, capturedGroup, capturedIndex);
                        card.ClearRequested += (s, e) => {
                            session.ClearProgressionSlot(capturedGroup.SubsystemId, capturedGroup.SlotGroup, capturedGroup.GrantKey, capturedIndex);
                            _tabCoordinator?.NotifySessionChanged(RefreshScope.CharacterState);
                        };

                        _subsystemSlotCards.Add(card);
                        cardsFlow.Controls.Add(card);
                    }

                    if (group.CanSwap && !string.IsNullOrEmpty(group.SwappedOutElement)) {
                        SubsystemElement? swapElement = ResolveSubsystemElement(session, group.SubsystemId, group.SwappedInElement);
                        var swapCard = new SlotCard(
                            slotLabel: $"Swap ({group.SwappedOutElement})",
                            value: group.SwappedInElement,
                            placeholder: $"Choose replacement {group.ElementType}…",
                            subsystemGroup: group,
                            slotIndex: group.SlotCount,
                            isSwap: true,
                            element: swapElement);

                        var capturedGroup = group;
                        swapCard.Click += (s, e) => _pickerCoordinator?.OpenSubsystemSlotPicker(levelIndex, capturedGroup, capturedGroup.SlotCount, isSwap: true);
                        swapCard.ClearRequested += (s, e) => {
                            session.ClearProgressionSwap(capturedGroup.SubsystemId, capturedGroup.SlotGroup, capturedGroup.Source, capturedGroup.GrantKey.Level);
                            _tabCoordinator?.NotifySessionChanged(RefreshScope.CharacterState);
                        };

                        _subsystemSlotCards.Add(swapCard);
                        cardsFlow.Controls.Add(swapCard);
                    }

                    subCol.Controls.Add(cardsFlow);
                }
            }

            int gridRow = showTopStrip ? 1 : 0;
            rootStack.Controls.Add(twoColGrid, 0, gridRow);
            if (subsystemGroups.Count > 0) {
                rootStack.Controls.Add(subCol, 0, gridRow + 1);
            }

            _scrollHost.Controls.Add(rootStack);

            UpdateActiveTargetHighlights();
            _scrollHost.AutoScroll = true;
            _scrollHost.ResumeLayout(true);
            UpdateScrollAndWrapLayout();
        }

        private void UpdateScrollAndWrapLayout() {
            if (_scrollHost.IsDisposed) {
                return;
            }
            UpdateCardsWrapWidth();
            _scrollHost.PerformLayout();
            int contentHeight = 0;
            foreach (Control root in _scrollHost.Controls) {
                contentHeight = Math.Max(contentHeight, root.Height + _scrollHost.Padding.Vertical);
            }
            _scrollHost.AutoScrollMinSize = new Size(0, contentHeight);
        }

        private void UpdateCardsWrapWidth() {
            int maxWidth = Math.Max(220, _scrollHost.ClientSize.Width - _scrollHost.Padding.Horizontal - 4);
            foreach (Control root in _scrollHost.Controls) {
                if (root is TableLayoutPanel rootStack) {
                    foreach (Control child in rootStack.Controls) {
                        if (child is FlowLayoutPanel subCol) {
                            foreach (Control subChild in subCol.Controls) {
                                if (subChild is FlowLayoutPanel cardsFlow && cardsFlow.WrapContents) {
                                    cardsFlow.MaximumSize = new Size(maxWidth, 0);
                                }
                            }
                        }
                    }
                }
            }
        }

        private static SubsystemElement? ResolveSubsystemElement(ICharacterSession session, string subsystemId, string? elementName) {
            if (string.IsNullOrWhiteSpace(elementName)) {
                return null;
            }
            if (session.Catalog != null && session.Catalog.TryGetSubsystem(subsystemId, out var def) &&
                def.Elements.TryGetValue(elementName!, out var catElem)) {
                return catElem;
            }
            var subState = session.GetSubsystem(subsystemId);
            if (subState?.Definition != null &&
                subState.Definition.Elements.TryGetValue(elementName!, out var stateElem)) {
                return stateElem;
            }
            return null;
        }

        private Panel BuildTopStripPanel(int levelIndex, TopStripProjection topStrip) {
            var panel = new FlowLayoutPanel {
                Name = "pnlLevelTopStrip",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 10),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };

            foreach (var trade in topStrip.AppliedTrades) {
                var rowView = new TopStripTradeRowView(trade, _toolTip);
                string capturedModId = trade.ModificationId;
                rowView.RestoreClicked += (s, e) =>
                    _tabCoordinator?.RemoveFeatureModification(levelIndex, capturedModId);
                _topStripTradeRows.Add(rowView);
                panel.Controls.Add(rowView);
            }

            if (topStrip.CanOpenPicker) {
                var btn = new Button {
                    Name = "btnTopStripTrades",
                    Text = "class-level trades …",
                    Font = AppFonts.Scala(8.25f, FontStyle.Regular),
                    ForeColor = BuildTabPalette.InkMuted,
                    BackColor = BuildTabPalette.BgCanvas,
                    FlatStyle = FlatStyle.Flat,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Padding = new Padding(6, 2, 6, 2),
                    Margin = new Padding(0, 2, 0, 0),
                    Cursor = Cursors.Hand,
                    TabStop = false
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = BuildTabPalette.SelectedOptBg;
                btn.Paint += (s, e) => {
                    using var pen = new Pen(BuildTabPalette.RuleStrong, 1f) { DashStyle = DashStyle.Dash };
                    e.Graphics.DrawRectangle(pen, 0, 0, btn.Width - 1, btn.Height - 1);
                };
                btn.Click += (s, e) => _pickerCoordinator?.OpenClassModificationPicker(levelIndex, null);
                _btnTopStripPicker = btn;
                panel.Controls.Add(btn);
            }

            return panel;
        }

        private static FlowLayoutPanel CreateVerticalSectionPanel() {
            return new FlowLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
        }

        private static Label CreateSectionHeader(string title) {
            return new Label {
                Text = title,
                Font = AppFonts.Scala(8f, FontStyle.Bold),
                ForeColor = BuildTabPalette.InkMuted,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            };
        }

        private static Label CreateEmptySectionLabel(string text) {
            return new Label {
                Text = text,
                Font = AppFonts.Scala(9f, FontStyle.Italic),
                ForeColor = BuildTabPalette.InkMuted,
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 4)
            };
        }

        private static FlowLayoutPanel CreateCardsRow() {
            return new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
        }

        private void UpdateActiveTargetHighlights() {
            var target = _pickerCoordinator?.ActiveTarget;
            foreach (var card in _featSlotCards) {
                bool isActive = target != null &&
                    (target.Kind == PickerTargetKind.Feat || target.Kind == PickerTargetKind.FeatChoice) &&
                    card.FeatSlotKey.Equals(target.FeatSlotKey);
                card.Chrome.IsActiveTarget = isActive;
            }
            foreach (var card in _classFeatureSlotCards) {
                bool isActive = target != null &&
                    (target.Kind == PickerTargetKind.ClassFeatureChoice || target.Kind == PickerTargetKind.ClassModification) &&
                    card.Row.Slot.Equals(target.ClassSlotKey) &&
                    string.Equals(card.Row.FeatureId, target.FeatureId, StringComparison.OrdinalIgnoreCase);
                card.Chrome.IsActiveTarget = isActive;
            }
            foreach (var card in _subsystemSlotCards) {
                bool isActive = target != null &&
                    target.Kind == PickerTargetKind.SubsystemSlot &&
                    target.SubsystemGroup != null &&
                    card.SubsystemGroup != null &&
                    string.Equals(card.SubsystemGroup.SubsystemId, target.SubsystemGroup.SubsystemId, StringComparison.Ordinal) &&
                    string.Equals(card.SubsystemGroup.SlotGroup, target.SubsystemGroup.SlotGroup, StringComparison.Ordinal) &&
                    card.SubsystemGroup.GrantKey.Equals(target.SubsystemGroup.GrantKey) &&
                    card.SlotIndex == target.SlotIndex &&
                    card.IsSwap == target.IsSwap;
                card.Chrome.IsActiveTarget = isActive;
            }
        }

        private static string FormatFeatSlotLabel(ProgressionSlotKey slotKey) {
            return string.IsNullOrWhiteSpace(slotKey.Source)
                ? $"Lv {slotKey.Level} Feat"
                : $"{slotKey.Source} Feat";
        }
    }
}
