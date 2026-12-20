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
        private readonly FlowLayoutPanel _contentFlow;
        private readonly Label _lblEmptyState;
        private readonly List<FeatSlotCard> _featSlotCards = new List<FeatSlotCard>();
        private readonly List<ClassFeatureSlotCard> _classFeatureSlotCards = new List<ClassFeatureSlotCard>();
        private readonly List<SlotCard> _subsystemSlotCards = new List<SlotCard>();

        private CharacterTabCoordinator? _tabCoordinator;
        private PickerCoordinator? _pickerCoordinator;

        public IReadOnlyList<FeatSlotCard> FeatSlotCards => _featSlotCards;
        public IReadOnlyList<ClassFeatureSlotCard> ClassFeatureSlotCards => _classFeatureSlotCards;
        public IReadOnlyList<SlotCard> SubsystemSlotCards => _subsystemSlotCards;

        public LevelDetailsControl() {
            SuspendLayout();
            Font = AppFonts.Default;
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(248, 250, 252);

            _contentFlow = new FlowLayoutPanel {
                Name = "flpLevelDetails",
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(12)
            };

            _lblEmptyState = new Label {
                Name = "lblLevelDetailsEmpty",
                Text = "Select or add a level to view progression choices.",
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Margin = new Padding(4)
            };

            Controls.Add(_contentFlow);
            ResumeLayout(false);
        }

        public void BindCoordinators(CharacterTabCoordinator tabCoordinator, PickerCoordinator pickerCoordinator) {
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
            _contentFlow.SuspendLayout();
            _contentFlow.AutoScrollPosition = Point.Empty;
            _contentFlow.AutoScroll = false;

            foreach (var c in _featSlotCards) c.Dispose();
            foreach (var c in _classFeatureSlotCards) c.Dispose();
            foreach (var c in _subsystemSlotCards) c.Dispose();
            _featSlotCards.Clear();
            _classFeatureSlotCards.Clear();
            _subsystemSlotCards.Clear();

            foreach (Control ctrl in _contentFlow.Controls) {
                if (ctrl != _lblEmptyState) {
                    ctrl.Dispose();
                }
            }
            _contentFlow.Controls.Clear();

            var session = _tabCoordinator?.Session;
            int levelIndex = _tabCoordinator?.SelectedLevelIndex ?? -1;

            if (session == null || levelIndex < 0 || levelIndex >= session.Character.classLevels.Count) {
                _contentFlow.Controls.Add(_lblEmptyState);
                _contentFlow.AutoScroll = true;
                _contentFlow.ResumeLayout(true);
                return;
            }

            int levelNumber = levelIndex + 1;
            var featSlotsByLevel = session.GetFeatSlots();
            List<ProgressionSlotKey> levelFeats = featSlotsByLevel.TryGetValue(levelNumber, out var feats)
                ? feats
                : new List<ProgressionSlotKey>();

            if (levelFeats.Count > 0) {
                AddSectionHeader($"Feats (Level {levelNumber})");
                var featFlow = CreateCardsRow();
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
                        placeholder: "Choose feat...",
                        warnings: warnings,
                        choiceNodes: choiceNodes);

                    var capturedSlot = slotKey;
                    card.Click += (s, e) => _pickerCoordinator?.OpenFeatSlotPicker(levelIndex, capturedSlot);
                    card.SubChoiceClicked += (s, desc) => _pickerCoordinator?.OpenFeatChoicePicker(levelIndex, capturedSlot, desc);
                    card.Cleared += (s, e) => _tabCoordinator?.NotifySessionChanged(RefreshScope.CharacterState);

                    _featSlotCards.Add(card);
                    featFlow.Controls.Add(card);
                }
                _contentFlow.Controls.Add(featFlow);
            }

            var classFeatureSlots = session.GetClassFeatureSlots(levelIndex);
            if (classFeatureSlots.Count > 0) {
                AddSectionHeader($"Class Features (Level {levelNumber})");
                var cfFlow = CreateCardsRow();
                foreach (var cfSlot in classFeatureSlots) {
                    var cfNodes = ChoiceDescriptorResolver.ResolveClassFeatureChoiceNodes(session, cfSlot, levelNumber);
                    var cfCard = new ClassFeatureSlotCard(session, cfSlot, cfNodes);

                    var capturedCf = cfSlot;
                    cfCard.SubChoiceClicked += (s, desc) =>
                        _pickerCoordinator?.OpenClassFeatureChoicePicker(levelIndex, capturedCf.Slot, capturedCf.FeatureId, desc);
                    cfCard.Cleared += (s, e) => _tabCoordinator?.NotifySessionChanged(RefreshScope.CharacterState);

                    _classFeatureSlotCards.Add(cfCard);
                    cfFlow.Controls.Add(cfCard);
                }
                _contentFlow.Controls.Add(cfFlow);
            }

            var subsystemGroups = session.GetProgressionSlots(levelIndex);
            foreach (var group in subsystemGroups) {
                AddSectionHeader(group.Label);
                var groupFlow = CreateCardsRow();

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

                    string slotTitle = group.SlotCount > 1 ? $"{group.Label} {i + 1}" : group.Label;
                    var card = new SlotCard(
                        slotLabel: slotTitle,
                        value: currentVal,
                        placeholder: $"Choose {group.ElementType}...",
                        warnings: warnings,
                        subsystemGroup: group,
                        slotIndex: i);

                    var capturedGroup = group;
                    int capturedIndex = i;
                    card.Click += (s, e) => _pickerCoordinator?.OpenSubsystemSlotPicker(levelIndex, capturedGroup, capturedIndex);
                    card.ClearRequested += (s, e) => {
                        session.ClearProgressionSlot(capturedGroup.SubsystemId, capturedGroup.SlotGroup, capturedGroup.GrantKey, capturedIndex);
                        _tabCoordinator?.NotifySessionChanged(RefreshScope.CharacterState);
                    };

                    _subsystemSlotCards.Add(card);
                    groupFlow.Controls.Add(card);
                }

                if (group.CanSwap && !string.IsNullOrEmpty(group.SwappedOutElement)) {
                    var swapCard = new SlotCard(
                        slotLabel: $"Swap ({group.SwappedOutElement})",
                        value: group.SwappedInElement,
                        placeholder: $"Choose replacement {group.ElementType}...",
                        subsystemGroup: group,
                        slotIndex: group.SlotCount,
                        isSwap: true);

                    var capturedGroup = group;
                    swapCard.Click += (s, e) => _pickerCoordinator?.OpenSubsystemSlotPicker(levelIndex, capturedGroup, capturedGroup.SlotCount, isSwap: true);
                    swapCard.ClearRequested += (s, e) => {
                        session.ClearProgressionSwap(capturedGroup.SubsystemId, capturedGroup.SlotGroup, capturedGroup.Source, capturedGroup.GrantKey.Level);
                        _tabCoordinator?.NotifySessionChanged(RefreshScope.CharacterState);
                    };

                    _subsystemSlotCards.Add(swapCard);
                    groupFlow.Controls.Add(swapCard);
                }

                _contentFlow.Controls.Add(groupFlow);
            }

            if (levelFeats.Count == 0 && classFeatureSlots.Count == 0 && subsystemGroups.Count == 0) {
                var lblNone = new Label {
                    Text = $"No progression choices at Level {levelNumber}.",
                    ForeColor = Color.FromArgb(100, 116, 139),
                    AutoSize = true,
                    Margin = new Padding(4)
                };
                _contentFlow.Controls.Add(lblNone);
            }

            UpdateActiveTargetHighlights();
            _contentFlow.AutoScroll = true;
            _contentFlow.ResumeLayout(true);
        }

        private void AddSectionHeader(string title) {
            var lbl = new Label {
                Text = title,
                Font = AppFonts.Scala(9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                AutoSize = true,
                Margin = new Padding(4, 10, 4, 4)
            };
            _contentFlow.Controls.Add(lbl);
        }

        private static FlowLayoutPanel CreateCardsRow() {
            return new FlowLayoutPanel {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0, 0, 0, 4)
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
                    card.FeatureSlot.Slot.Equals(target.ClassSlotKey) &&
                    string.Equals(card.FeatureSlot.FeatureId, target.FeatureId, StringComparison.OrdinalIgnoreCase);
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
                ? $"Level {slotKey.Level} Feat"
                : $"{slotKey.Source} Bonus Feat";
        }
    }
}
