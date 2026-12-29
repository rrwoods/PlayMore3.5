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
        FeatChoice,
        ClassFeatureChoice,
        SubsystemSlot
    }

    public sealed class PickerSlotTarget {
        public PickerTargetKind Kind { get; }
        public int LevelIndex { get; }
        public ProgressionSlotKey? FeatSlotKey { get; }
        public ProgressionSlotKey? ClassSlotKey { get; }
        public string? FeatureId { get; }
        public ChoiceDescriptor? ChoiceDescriptor { get; }
        public SubsystemProgressionSlotDescriptor? SubsystemGroup { get; }
        public int SlotIndex { get; }
        public bool IsSwap { get; }

        public PickerSlotTarget(int levelIndex, ProgressionSlotKey featSlotKey) {
            Kind = PickerTargetKind.Feat;
            LevelIndex = levelIndex;
            FeatSlotKey = featSlotKey ?? throw new ArgumentNullException(nameof(featSlotKey));
        }

        public PickerSlotTarget(int levelIndex, ProgressionSlotKey featSlotKey, ChoiceDescriptor choiceDescriptor) {
            Kind = PickerTargetKind.FeatChoice;
            LevelIndex = levelIndex;
            FeatSlotKey = featSlotKey ?? throw new ArgumentNullException(nameof(featSlotKey));
            ChoiceDescriptor = choiceDescriptor ?? throw new ArgumentNullException(nameof(choiceDescriptor));
        }

        public PickerSlotTarget(int levelIndex, ProgressionSlotKey classSlotKey, string featureId, ChoiceDescriptor choiceDescriptor) {
            Kind = PickerTargetKind.ClassFeatureChoice;
            LevelIndex = levelIndex;
            ClassSlotKey = classSlotKey ?? throw new ArgumentNullException(nameof(classSlotKey));
            FeatureId = featureId ?? throw new ArgumentNullException(nameof(featureId));
            ChoiceDescriptor = choiceDescriptor ?? throw new ArgumentNullException(nameof(choiceDescriptor));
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
        private readonly BuildTabCoordinator _tabCoordinator;
        private readonly PickerDrawerControl _drawer;
        private readonly SubsystemUIRegistry _uiRegistry;

        private PickerSlotTarget? _activeTarget;

        public event EventHandler? ActiveTargetChanged;

        public PickerSlotTarget? ActiveTarget => _activeTarget;

        public PickerCoordinator(
            BuildTabCoordinator tabCoordinator,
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

        public void OpenFeatChoicePicker(int levelIndex, ProgressionSlotKey featSlotKey, ChoiceDescriptor descriptor) {
            var session = RequireSession();
            if (featSlotKey == null) throw new ArgumentNullException(nameof(featSlotKey));
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

            int levelNumber = levelIndex + 1;
            string? featName = session.GetFeat(featSlotKey);
            var nodes = ChoiceDescriptorResolver.ResolveFeatChoiceNodes(session, featSlotKey, levelNumber, featName);
            var node = nodes.FirstOrDefault(n => string.Equals(n.Descriptor.Id, descriptor.Id, StringComparison.OrdinalIgnoreCase));
            string currentValue = node?.Value ?? (session.GetFeatChoice(featSlotKey, descriptor.Id) ?? "");
            string targetSource = !string.IsNullOrWhiteSpace(node?.TargetSource)
                ? node!.TargetSource
                : session.ResolveFeatTargetSource(featSlotKey);

            var spec = BuildChoiceSpec(
                session,
                levelNumber,
                ProgressionChoiceDomain.Feat,
                featSlotKey,
                descriptor,
                currentValue,
                targetSource);

            SetActiveTarget(new PickerSlotTarget(levelIndex, featSlotKey, descriptor));
            _drawer.Open(spec);
        }

        public void OpenClassFeatureChoicePicker(int levelIndex, ProgressionSlotKey classSlotKey, string featureId, ChoiceDescriptor descriptor) {
            var session = RequireSession();
            if (classSlotKey == null) throw new ArgumentNullException(nameof(classSlotKey));
            if (string.IsNullOrWhiteSpace(featureId)) throw new ArgumentException("Feature ID cannot be empty.", nameof(featureId));
            if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

            int levelNumber = levelIndex + 1;
            var nodes = ResolveClassFeatureChoiceNodes(session, levelIndex, classSlotKey, featureId);
            var node = nodes.FirstOrDefault(n => string.Equals(n.Descriptor.Id, descriptor.Id, StringComparison.OrdinalIgnoreCase));
            string currentValue = node?.Value ?? (session.GetClassFeatureChoice(classSlotKey, featureId, descriptor.Id) ?? "");
            string targetSource = !string.IsNullOrWhiteSpace(node?.TargetSource)
                ? node!.TargetSource
                : classSlotKey.Source;

            var spec = BuildChoiceSpec(
                session,
                levelNumber,
                ProgressionChoiceDomain.ClassFeature,
                classSlotKey,
                descriptor,
                currentValue,
                targetSource,
                featureId: featureId);

            SetActiveTarget(new PickerSlotTarget(levelIndex, classSlotKey, featureId, descriptor));
            _drawer.Open(spec);
        }

        private PickerSpec BuildChoiceSpec(
            ICharacterSession session,
            int levelNumber,
            ProgressionChoiceDomain domain,
            ProgressionSlotKey slot,
            ChoiceDescriptor descriptor,
            string currentValue,
            string targetSource,
            string? featureId = null) {
            string title = string.IsNullOrWhiteSpace(descriptor.Label)
                ? $"Choose {descriptor.Id} (Level {levelNumber})"
                : $"{descriptor.Label} (Level {levelNumber})";

            if (string.Equals(descriptor.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase)) {
                var eligible = session.GetEligibleClassesAtLevel(levelNumber, descriptor.Filter)
                    .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var options = eligible
                    .Select(c => new PickerOption(c, c, c, () => new SimpleOptionCard(c, "Eligible class")))
                    .ToList();
                return new PickerSpec(title, options, showHideInvalidToggle: false);
            }

            if (ChoiceDescriptorResolver.IsSubsystemDescriptor(session, descriptor)) {
                string elementType = !string.IsNullOrWhiteSpace(descriptor.Filter) ? descriptor.Filter : descriptor.Id;
                ISubsystemUI? provider = _uiRegistry.GetByElementType(elementType);
                if (provider == null &&
                    !string.IsNullOrWhiteSpace(descriptor.Domain) &&
                    session.Catalog.TryGetSubsystem(descriptor.Domain, out var domainSubDef) &&
                    !string.IsNullOrWhiteSpace(domainSubDef.ElementType)) {
                    provider = _uiRegistry.GetByElementType(domainSubDef.ElementType);
                    if (provider != null) {
                        elementType = domainSubDef.ElementType;
                    }
                }

                var templateContext = new ProgressionChoiceContext(
                    domain,
                    choiceValue: "",
                    acquisitionLevel: levelNumber,
                    targetSource: targetSource,
                    descriptor: descriptor,
                    slot: slot,
                    featureId: featureId);

                if (provider != null) {
                    var context = BuildPickerContext(
                        session,
                        templateContext,
                        elementType,
                        descriptor.Filter,
                        levelNumber,
                        currentValue);
                    return provider.CreatePickerSpec(session, context);
                }

                return BuildCatalogOnlySubsystemPickerSpec(session, title, templateContext, descriptor);
            }

            if (string.Equals(descriptor.Domain, "CatalogChoices", StringComparison.OrdinalIgnoreCase)) {
                var catalogChoices = session.Catalog.ChoicesForKey(descriptor.Filter)
                    .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (catalogChoices.Count > 0) {
                    var templateContext = new ProgressionChoiceContext(
                        domain,
                        choiceValue: "",
                        acquisitionLevel: levelNumber,
                        targetSource: targetSource,
                        descriptor: descriptor,
                        slot: slot,
                        featureId: featureId);
                    var batchWarnings = session.ValidateProgressionChoices(templateContext, catalogChoices);
                    var options = new List<PickerOption>(catalogChoices.Count);
                    foreach (var c in catalogChoices) {
                        string capturedName = c;
                        IReadOnlyList<ValidationWarning> warnings = batchWarnings.TryGetValue(c, out var w)
                            ? w
                            : Array.Empty<ValidationWarning>();
                        IReadOnlyList<ValidationWarning> capturedWarnings = warnings;
                        options.Add(new PickerOption(
                            id: capturedName,
                            displayName: capturedName,
                            searchText: capturedName,
                            cardFactory: () => new SimpleOptionCard(capturedName, warnings: capturedWarnings),
                            warnings: warnings));
                    }
                    return new PickerSpec(title, options, showHideInvalidToggle: true);
                }
            }

            // Temporary free-text fallback for uncataloged legacy "choice" feats and class-feature choices per ADR-0031.
            return new PickerSpec(
                title,
                Array.Empty<PickerOption>(),
                showHideInvalidToggle: false,
                allowFreeText: true,
                initialFreeText: currentValue);
        }

        private static PickerSpec BuildCatalogOnlySubsystemPickerSpec(
            ICharacterSession session,
            string title,
            ProgressionChoiceContext templateContext,
            ChoiceDescriptor descriptor) {
            var matched = new List<(SubsystemDefinition SubDef, SubsystemElement Element)>();
            if (session.Catalog.Subsystems != null) {
                if (!string.IsNullOrWhiteSpace(descriptor.Domain) &&
                    session.Catalog.TryGetSubsystem(descriptor.Domain, out var directDef) &&
                    directDef.Elements != null) {
                    foreach (var elem in directDef.Elements.Values) {
                        if (string.IsNullOrWhiteSpace(descriptor.Filter) || elem.MatchesFilter(descriptor.Filter, directDef)) {
                            matched.Add((directDef, elem));
                        }
                    }
                } else {
                    foreach (var subDef in session.Catalog.Subsystems.Values) {
                        if (subDef.Elements == null) continue;
                        foreach (var elem in subDef.Elements.Values) {
                            if (string.IsNullOrWhiteSpace(descriptor.Filter) || elem.MatchesFilter(descriptor.Filter, subDef)) {
                                matched.Add((subDef, elem));
                            }
                        }
                    }
                }
            }

            matched = matched
                .OrderBy(m => m.Element.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var names = matched.Select(m => m.Element.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var batchWarnings = session.ValidateProgressionChoices(templateContext, names);

            var options = new List<PickerOption>(matched.Count);
            var types = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (subDef, elem) in matched) {
                string subtitle = subDef.DetailsDisplay.IsExplicit
                    ? subDef.DetailsDisplay.FormatSubtitle(elem)
                    : (elem.Type ?? "");
                string desc = elem.GetProperty<string>("description", "") ?? "";
                IReadOnlyList<ValidationWarning> warnings = batchWarnings.TryGetValue(elem.Name, out var w)
                    ? w
                    : Array.Empty<ValidationWarning>();

                var facets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (!string.IsNullOrWhiteSpace(elem.Type)) {
                    types.Add(elem.Type);
                    facets["type"] = elem.Type;
                }

                string capturedName = elem.Name;
                string capturedSubtitle = subtitle;
                string capturedDesc = desc;
                IReadOnlyList<ValidationWarning> capturedWarnings = warnings;

                options.Add(new PickerOption(
                    id: capturedName,
                    displayName: capturedName,
                    searchText: $"{capturedName} {capturedSubtitle} {capturedDesc}",
                    cardFactory: () => new DetailedOptionCard(capturedName, capturedSubtitle, capturedDesc, capturedWarnings),
                    facets: facets,
                    warnings: warnings));
            }

            var facetFilters = new List<PickerFacetFilter>();
            if (types.Count > 1) {
                facetFilters.Add(new PickerFacetFilter("type", "Type", types.ToList()));
            }

            return new PickerSpec(title, options, facetFilters, showHideInvalidToggle: true);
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

            var context = BuildPickerContext(
                session,
                templateContext,
                group.ElementType,
                group.Filter,
                levelNumber,
                currentSelection,
                candidateElements);

            var spec = provider.CreatePickerSpec(session, context);
            SetActiveTarget(new PickerSlotTarget(levelIndex, group, slotIndex, isSwap));
            _drawer.Open(spec);
        }

        public void ClearClassFeatureChoice(ProgressionSlotKey classSlotKey, string featureId, string? choiceId = null) {
            var session = RequireSession();
            if (classSlotKey == null) throw new ArgumentNullException(nameof(classSlotKey));
            if (string.IsNullOrWhiteSpace(featureId)) throw new ArgumentException("Feature ID cannot be empty.", nameof(featureId));

            session.ClearClassFeatureChoice(classSlotKey, featureId, choiceId);
            if (_activeTarget != null &&
                _activeTarget.Kind == PickerTargetKind.ClassFeatureChoice &&
                _activeTarget.ClassSlotKey != null &&
                _activeTarget.ClassSlotKey.Equals(classSlotKey) &&
                string.Equals(_activeTarget.FeatureId, featureId, StringComparison.OrdinalIgnoreCase)) {
                ClosePicker();
            }
            _tabCoordinator.NotifySessionChanged(RefreshScope.CharacterState);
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

                var featNodes = ChoiceDescriptorResolver.ResolveFeatChoiceNodes(
                    session, target.FeatSlotKey, target.LevelIndex + 1, option.Id);
                var nextChild = featNodes.FirstOrDefault(n => n.IsUnfilled);
                if (nextChild != null) {
                    OpenFeatChoicePicker(target.LevelIndex, target.FeatSlotKey, nextChild.Descriptor);
                    return;
                }

                ClosePicker();
                return;
            }

            if (target.Kind == PickerTargetKind.FeatChoice && target.FeatSlotKey != null && target.ChoiceDescriptor != null) {
                CommitDescriptorChoiceAndAdvance(
                    session,
                    target.LevelIndex,
                    target.ChoiceDescriptor,
                    option.Id,
                    commitChoice: () => session.SetFeatChoice(target.FeatSlotKey, target.ChoiceDescriptor.Id, option.Id),
                    resolveNodes: levelNumber => ChoiceDescriptorResolver.ResolveFeatChoiceNodes(
                        session, target.FeatSlotKey, levelNumber, session.GetFeat(target.FeatSlotKey)),
                    openNext: nextDesc => OpenFeatChoicePicker(target.LevelIndex, target.FeatSlotKey, nextDesc));
                return;
            }

            if (target.Kind == PickerTargetKind.ClassFeatureChoice &&
                target.ClassSlotKey != null &&
                !string.IsNullOrWhiteSpace(target.FeatureId) &&
                target.ChoiceDescriptor != null) {
                CommitDescriptorChoiceAndAdvance(
                    session,
                    target.LevelIndex,
                    target.ChoiceDescriptor,
                    option.Id,
                    commitChoice: () => session.SetClassFeatureChoice(target.ClassSlotKey, target.FeatureId!, target.ChoiceDescriptor.Id, option.Id),
                    resolveNodes: _ => ResolveClassFeatureChoiceNodes(
                        session, target.LevelIndex, target.ClassSlotKey, target.FeatureId!),
                    openNext: nextDesc => OpenClassFeatureChoicePicker(target.LevelIndex, target.ClassSlotKey, target.FeatureId!, nextDesc));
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

        private static PickerContext BuildPickerContext(
            ICharacterSession session,
            ProgressionChoiceContext templateContext,
            string elementType,
            string? filter,
            int acquisitionLevel,
            string? selectedElementName,
            IReadOnlyList<SubsystemElement>? candidateElements = null) {
            return new PickerContext {
                ElementType = elementType,
                Filter = filter,
                CandidateElements = candidateElements,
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
        }

        private void CommitDescriptorChoiceAndAdvance(
            ICharacterSession session,
            int levelIndex,
            ChoiceDescriptor descriptor,
            string optionId,
            Action commitChoice,
            Func<int, IReadOnlyList<ResolvedChoiceNode>> resolveNodes,
            Action<ChoiceDescriptor> openNext) {
            int levelNumber = levelIndex + 1;
            if (ChoiceDescriptorResolver.IsSubsystemDescriptor(session, descriptor)) {
                string? subsystemId = ChoiceDescriptorResolver.ResolveSubsystemId(session, descriptor, optionId);
                if (!string.IsNullOrEmpty(subsystemId)) {
                    session.EjectLaterSubsystemChoices(subsystemId!, optionId, levelNumber);
                }
            }

            commitChoice();
            _tabCoordinator.NotifySessionChanged(RefreshScope.CharacterState);

            var nextChild = resolveNodes(levelNumber).FirstOrDefault(n => n.IsUnfilled);
            if (nextChild != null) {
                openNext(nextChild.Descriptor);
                return;
            }

            ClosePicker();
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

        private static IReadOnlyList<ResolvedChoiceNode> ResolveClassFeatureChoiceNodes(
            ICharacterSession session,
            int levelIndex,
            ProgressionSlotKey classSlotKey,
            string featureId) {
            var granted = session.GetGrantedClassFeatures(levelIndex)
                .FirstOrDefault(f => f.Slot.Equals(classSlotKey) &&
                                     string.Equals(f.ClassFeature.Id, featureId, StringComparison.OrdinalIgnoreCase));
            return granted != null
                ? ChoiceDescriptorResolver.ResolveClassFeatureChoiceNodes(session, granted, levelIndex + 1)
                : Array.Empty<ResolvedChoiceNode>();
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
