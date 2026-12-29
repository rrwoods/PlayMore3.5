using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI {
    public class LevelDetailsControl : UserControl {
        private readonly Panel _scrollHost;
        private readonly Label _lblEmptyState;
        private readonly List<FeatSlotCard> _featSlotCards = new List<FeatSlotCard>();
        private readonly List<ClassFeatureSlotCard> _classFeatureSlotCards = new List<ClassFeatureSlotCard>();
        private readonly List<SlotCard> _subsystemSlotCards = new List<SlotCard>();

        private BuildTabCoordinator? _tabCoordinator;
        private PickerCoordinator? _pickerCoordinator;

        public IReadOnlyList<FeatSlotCard> FeatSlotCards => _featSlotCards;
        public IReadOnlyList<ClassFeatureSlotCard> ClassFeatureSlotCards => _classFeatureSlotCards;
        public IReadOnlyList<SlotCard> SubsystemSlotCards => _subsystemSlotCards;

        public LevelDetailsControl() {
            SuspendLayout();
            Font = AppFonts.Default;
            Dock = DockStyle.Fill;
            BackColor = BuildTabPalette.BgCanvas;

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
            foreach (var c in _classFeatureSlotCards) c.Dispose();
            foreach (var c in _subsystemSlotCards) c.Dispose();
            _featSlotCards.Clear();
            _classFeatureSlotCards.Clear();
            _subsystemSlotCards.Clear();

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

            var rootStack = new TableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, 0, 0, 12),
                Padding = new Padding(0, 0, 0, 12),
                BackColor = Color.Transparent
            };
            rootStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Row 0: 2-column grid (Class Features Granted on left, Feats on right)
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
            string cfHeader = string.IsNullOrWhiteSpace(levelSummary.ClassName)
                ? "CLASS FEATURES"
                : $"{levelSummary.ClassName.ToUpperInvariant()} {levelSummary.ClassLevel} FEATURES";
            cfCol.Controls.Add(CreateSectionHeader(cfHeader));

            var grantedFeatures = _tabCoordinator.GetGrantedClassFeatures(levelIndex);
            if (string.IsNullOrWhiteSpace(levelSummary.ClassName)) {
                cfCol.Controls.Add(CreateEmptySectionLabel("Select a class above to see class features."));
            } else if (grantedFeatures.Count == 0) {
                cfCol.Controls.Add(CreateEmptySectionLabel($"No new class features at {levelSummary.ClassName} {levelSummary.ClassLevel}."));
            } else {
                foreach (var granted in grantedFeatures) {
                    var effectiveDescriptors = session.ChoiceBindings.GetEffectiveDescriptors(granted.Slot, granted.ClassFeature);
                    if (effectiveDescriptors.Count > 0 || granted.SelectedChoices.Count > 0) {
                        var cfNodes = ChoiceDescriptorResolver.ResolveClassFeatureChoiceNodes(session, granted, levelNumber);
                        var cfCard = new ClassFeatureSlotCard(granted, cfNodes);

                        var capturedCf = granted;
                        cfCard.SubChoiceClicked += (s, desc) =>
                            _pickerCoordinator?.OpenClassFeatureChoicePicker(levelIndex, capturedCf.Slot, capturedCf.ClassFeature.Id, desc);
                        cfCard.Cleared += (s, e) =>
                            _pickerCoordinator?.ClearClassFeatureChoice(capturedCf.Slot, capturedCf.ClassFeature.Id);

                        _classFeatureSlotCards.Add(cfCard);
                        cfCol.Controls.Add(cfCard);
                    } else if (!string.IsNullOrWhiteSpace(granted.ClassFeature.Name)) {
                        cfCol.Controls.Add(CreatePassiveClassFeaturePanel(granted.ClassFeature.Name, granted.ClassFeature.Description));
                    }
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

            if (levelFeats.Count == 0) {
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

            rootStack.Controls.Add(twoColGrid, 0, 0);
            if (subsystemGroups.Count > 0) {
                rootStack.Controls.Add(subCol, 0, 1);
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

        private static Control CreatePassiveClassFeaturePanel(string name, string description) {
            var panel = new TableLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = string.IsNullOrWhiteSpace(description) ? 1 : 2,
                Padding = new Padding(10, 2, 4, 2),
                Margin = new Padding(0, 0, 0, 6),
                BackColor = BuildTabPalette.BgCanvas
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            panel.Paint += (s, e) => {
                using var brush = new SolidBrush(BuildTabPalette.RuleStrong);
                e.Graphics.FillRectangle(brush, 0, 0, 2, panel.Height);
            };

            var lblName = new Label {
                Text = name,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = BuildTabPalette.Ink,
                AutoSize = true,
                Margin = new Padding(0)
            };
            panel.Controls.Add(lblName, 0, 0);

            if (!string.IsNullOrWhiteSpace(description)) {
                var lblDesc = new Label {
                    Text = description,
                    Font = AppFonts.Scala(8.5f, FontStyle.Regular),
                    ForeColor = BuildTabPalette.InkMuted,
                    AutoSize = true,
                    MaximumSize = new Size(340, 0),
                    Margin = new Padding(0, 2, 0, 0)
                };
                panel.Controls.Add(lblDesc, 0, 1);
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
                    target.Kind == PickerTargetKind.ClassFeatureChoice &&
                    card.GrantedFeature.Slot.Equals(target.ClassSlotKey) &&
                    string.Equals(card.GrantedFeature.ClassFeature.Id, target.FeatureId, StringComparison.OrdinalIgnoreCase);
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
