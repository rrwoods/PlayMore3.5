using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;
using PlayMore35.Subsystems;
using PlayMore35.UI.Subsystems;

namespace PlayMore35.UI {
    public enum PickerTargetKind {
        Feat,
        SubsystemSlot
    }

    public sealed class PickerSlotTarget {
        public PickerTargetKind Kind { get; }
        public int LevelIndex { get; }
        public ProgressionSlotKey? FeatSlotKey { get; }
        public SubsystemProgressionSlotDescriptor? SubsystemGroup { get; }
        public int SlotIndex { get; }
        public bool IsSwap { get; }

        public PickerSlotTarget(int levelIndex, ProgressionSlotKey featSlotKey) {
            Kind = PickerTargetKind.Feat;
            LevelIndex = levelIndex;
            FeatSlotKey = featSlotKey ?? throw new ArgumentNullException(nameof(featSlotKey));
        }

        public PickerSlotTarget(int levelIndex, SubsystemProgressionSlotDescriptor group, int slotIndex, bool isSwap = false) {
            Kind = PickerTargetKind.SubsystemSlot;
            LevelIndex = levelIndex;
            SubsystemGroup = group ?? throw new ArgumentNullException(nameof(group));
            SlotIndex = slotIndex;
            IsSwap = isSwap;
        }
    }

    public sealed class PickerCoordinator : IDisposable {
        private readonly CharacterTabCoordinator _tabCoordinator;
        private readonly PickerDrawerControl _drawer;
        private readonly SubsystemUIRegistry _uiRegistry;

        private PickerSlotTarget? _activeTarget;

        public event EventHandler? ActiveTargetChanged;

        public PickerSlotTarget? ActiveTarget => _activeTarget;

        public PickerCoordinator(
            CharacterTabCoordinator tabCoordinator,
            PickerDrawerControl drawer,
            SubsystemUIRegistry uiRegistry) {
            _tabCoordinator = tabCoordinator ?? throw new ArgumentNullException(nameof(tabCoordinator));
            _drawer = drawer ?? throw new ArgumentNullException(nameof(drawer));
            _uiRegistry = uiRegistry ?? throw new ArgumentNullException(nameof(uiRegistry));

            _drawer.OptionSelected += OnDrawerOptionSelected;
            _drawer.Closed += OnDrawerClosed;
        }

        public void OpenFeatSlotPicker(int levelIndex, ProgressionSlotKey featSlotKey) {
            var session = RequireSession();
            if (featSlotKey == null) throw new ArgumentNullException(nameof(featSlotKey));

            int levelNumber = levelIndex + 1;
            var featNames = session.Catalog.Feats.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
            var templateContext = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Feat,
                choiceValue: "",
                acquisitionLevel: levelNumber,
                targetSource: session.ResolveFeatTargetSource(featSlotKey),
                descriptor: null,
                slot: featSlotKey);
            var batchWarnings = session.ValidateProgressionChoices(templateContext, featNames);

            var options = new List<PickerOption>(featNames.Count);
            var types = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var name in featNames) {
                var feat = session.Catalog.Feats[name];
                string featType = feat.Type ?? "";
                if (!string.IsNullOrWhiteSpace(featType)) {
                    types.Add(featType);
                }
                IReadOnlyList<ValidationWarning> warnings = batchWarnings.TryGetValue(name, out var w)
                    ? w
                    : Array.Empty<ValidationWarning>();

                var facets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (!string.IsNullOrWhiteSpace(featType)) {
                    facets["type"] = featType;
                }

                string desc = feat.GetProperty<string>("description", "") ?? "";
                string capturedName = name;
                IReadOnlyList<ValidationWarning> capturedWarnings = warnings;
                options.Add(new PickerOption(
                    id: name,
                    displayName: name,
                    searchText: $"{name} {featType} {desc}",
                    cardFactory: () => new DetailedOptionCard(capturedName, featType, desc, capturedWarnings),
                    facets: facets,
                    warnings: warnings));
            }

            var facetFilters = new List<PickerFacetFilter>();
            if (types.Count > 0) {
                facetFilters.Add(new PickerFacetFilter("type", "Type", types.ToList()));
            }

            SetActiveTarget(new PickerSlotTarget(levelIndex, featSlotKey));
            _drawer.Open(new PickerSpec($"Select Feat (Level {levelNumber})", options, facetFilters, showHideInvalidToggle: true));
        }

        public void OpenSubsystemSlotPicker(int levelIndex, SubsystemProgressionSlotDescriptor group, int slotIndex, bool isSwap = false) {
            var session = RequireSession();
            if (group == null) throw new ArgumentNullException(nameof(group));

            ISubsystemUI? provider = _uiRegistry.GetByElementType(group.ElementType);
            if (provider == null) {
                throw new InvalidOperationException(
                    $"No ISubsystemUI is registered for elementType '{group.ElementType}' (subsystem '{group.SubsystemId}').");
            }

            int levelNumber = levelIndex + 1;
            IReadOnlyList<SubsystemElement>? candidateElements = isSwap
                ? session.GetSwapOutCandidates(levelIndex, group.SubsystemId, group.SlotGroup, group.Source)
                : null;

            string? currentSelection = null;
            if (!isSwap && slotIndex >= 0 && slotIndex < group.SelectedElements.Count) {
                currentSelection = group.SelectedElements[slotIndex];
            } else if (isSwap && !string.IsNullOrEmpty(group.SwappedInElement)) {
                currentSelection = group.SwappedInElement;
            }

            var choiceDesc = new ChoiceDescriptor(
                id: group.SlotGroup,
                label: group.Label,
                domain: "SubsystemElements",
                filter: group.Filter,
                slotGroup: group.SlotGroup);
            var templateContext = new ProgressionChoiceContext(
                ProgressionChoiceDomain.Subsystem,
                choiceValue: "",
                acquisitionLevel: levelNumber,
                targetSource: group.Source,
                descriptor: choiceDesc,
                slot: group.GrantKey,
                slotIndex: slotIndex >= 0 ? (int?)slotIndex : null);

            var context = new PickerContext {
                ElementType = group.ElementType,
                Filter = group.Filter,
                AcquisitionLevel = levelNumber,
                CandidateElements = candidateElements,
                SelectedElementName = currentSelection,
                WarningProvider = elem => {
                    var res = session.ValidateProgressionChoices(templateContext, new[] { elem.Name });
                    return res.TryGetValue(elem.Name, out var w) ? w : Array.Empty<ValidationWarning>();
                },
                BatchWarningProvider = elems => {
                    var names = elems.Select(e => e.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    var byName = session.ValidateProgressionChoices(templateContext, names);
                    var result = new Dictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>();
                    foreach (var elem in elems) {
                        result[elem] = byName.TryGetValue(elem.Name, out var w)
                            ? w
                            : Array.Empty<ValidationWarning>();
                    }
                    return result;
                }
            };

            var spec = provider.CreatePickerSpec(session, context);
            SetActiveTarget(new PickerSlotTarget(levelIndex, group, slotIndex, isSwap));
            _drawer.Open(spec);
        }

        public void ClosePicker() {
            SetActiveTarget(null);
            _drawer.Close();
        }

        public void Dispose() {
            _drawer.OptionSelected -= OnDrawerOptionSelected;
            _drawer.Closed -= OnDrawerClosed;
        }

        private void OnDrawerClosed(object? sender, EventArgs e) {
            SetActiveTarget(null);
        }

        private void OnDrawerOptionSelected(object? sender, PickerOption option) {
            if (_activeTarget == null || _tabCoordinator.Session == null) {
                return;
            }

            var target = _activeTarget;
            var session = _tabCoordinator.Session;

            if (target.Kind == PickerTargetKind.Feat && target.FeatSlotKey != null) {
                session.SetFeat(target.FeatSlotKey, option.Id);
                _tabCoordinator.NotifySessionChanged(RefreshScope.CharacterState);
                ClosePicker();
                return;
            }

            if (target.Kind == PickerTargetKind.SubsystemSlot && target.SubsystemGroup != null) {
                var group = target.SubsystemGroup;
                int levelNumber = target.LevelIndex + 1;

                session.EjectLaterSubsystemChoices(group.SubsystemId, option.Id, levelNumber);

                if (target.IsSwap) {
                    session.SetProgressionSwap(
                        group.SubsystemId,
                        group.SlotGroup,
                        group.Source,
                        group.GrantKey.Level,
                        group.SwappedOutElement,
                        option.Id);
                } else {
                    session.SetProgressionSlot(
                        group.SubsystemId,
                        group.SlotGroup,
                        group.GrantKey,
                        target.SlotIndex,
                        option.Id);
                }

                _tabCoordinator.NotifySessionChanged(RefreshScope.CharacterState);

                // Auto-advance: find next unfilled sibling slot in the same group; otherwise close drawer.
                if (!target.IsSwap) {
                    var updatedGroup = session.GetProgressionSlots(target.LevelIndex)
                        .FirstOrDefault(g =>
                            string.Equals(g.SubsystemId, group.SubsystemId, StringComparison.Ordinal) &&
                            string.Equals(g.SlotGroup, group.SlotGroup, StringComparison.Ordinal) &&
                            g.GrantKey.Equals(group.GrantKey));

                    if (updatedGroup != null) {
                        int? nextUnfilled = FindNextUnfilledSlotIndex(updatedGroup, target.SlotIndex);
                        if (nextUnfilled.HasValue) {
                            OpenSubsystemSlotPicker(target.LevelIndex, updatedGroup, nextUnfilled.Value);
                            return;
                        }
                    }
                }

                ClosePicker();
            }
        }

        private static int? FindNextUnfilledSlotIndex(SubsystemProgressionSlotDescriptor group, int currentSlotIndex) {
            for (int offset = 1; offset <= group.SlotCount; offset++) {
                int idx = (currentSlotIndex + offset) % group.SlotCount;
                if (idx == currentSlotIndex) continue;
                string existing = idx < group.SelectedElements.Count ? group.SelectedElements[idx] : "";
                if (string.IsNullOrWhiteSpace(existing)) {
                    return idx;
                }
            }
            return null;
        }

        private void SetActiveTarget(PickerSlotTarget? target) {
            _activeTarget = target;
            ActiveTargetChanged?.Invoke(this, EventArgs.Empty);
        }

        private ICharacterSession RequireSession() {
            return _tabCoordinator.Session ?? throw new InvalidOperationException("No character session is bound.");
        }
    }
}
