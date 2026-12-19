using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public class ManeuverPickerViewModel {
        private static readonly string[] CanonicalManeuverTypes = { "Strike", "Boost", "Counter", "Other" };

        private readonly ICharacterSession _session;
        private readonly ElementPickerContext _context;
        private readonly SubsystemDefinition? _definition;
        private readonly ElementPickerCore<SubsystemElement> _core;
        private readonly List<SubsystemElement> _pickedElements = new List<SubsystemElement>();

        private int? _selectedLevelFilter;
        private string? _selectedDisciplineFilter;
        private string? _selectedTypeFilter;
        private SubsystemElement? _focusedElement;
        private bool _isDelivering;
        private bool _syncedDuringDelivery;

        public event Action<SubsystemElement?>? ElementDelivered;
        public event Action<SubsystemElement>? ElementDeselected;
        public event Action<IReadOnlyList<SubsystemElement>>? ElementsDelivered;
        public event EventHandler? StateChanged;

        public ICharacterSession Session => _session;
        public ElementPickerContext Context => _context;
        public ElementDetailsDisplayDefinition DetailsDisplay =>
            _definition?.DetailsDisplay ?? ElementDetailsDisplayDefinition.Default;
        public bool IsSwapMode => _context.CandidateElements != null;
        public bool ShowTypeFilters { get; }
        public IReadOnlyList<SubsystemElement> Pool => _core.Items;
        public IReadOnlyList<SubsystemElement> PickedElements => _pickedElements;
        public SubsystemElement? FocusedElement => _focusedElement;

        public ManeuverPickerViewModel(
            ICharacterSession session,
            ElementPickerContext context,
            IEnumerable<SubsystemElement>? elements = null) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _context = context ?? throw new ArgumentNullException(nameof(context));

            if (session.Catalog != null && session.Catalog.TryGetSubsystem("martial_maneuvers", out var subDef)) {
                _definition = subDef;
            } else {
                _definition = session.GetSubsystem("martial_maneuvers")?.Definition;
            }

            IEnumerable<SubsystemElement> source;
            if (elements != null) {
                source = elements;
            } else if (context.CandidateElements != null) {
                source = context.CandidateElements;
            } else if (_definition != null) {
                source = _definition.Elements.Values
                    .Where(e => string.IsNullOrEmpty(context.Filter) || e.MatchesFilter(context.Filter, _definition));
            } else {
                source = Array.Empty<SubsystemElement>();
            }

            var pool = source
                .OrderBy(ManeuverDisplayHelper.GetLevel)
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            ShowTypeFilters = !string.Equals(context.Filter, "stance", StringComparison.OrdinalIgnoreCase) &&
                              pool.Any(e => !string.Equals(e.Type, "Stance", StringComparison.OrdinalIgnoreCase));

            _core = new ElementPickerCore<SubsystemElement>(
                items: pool,
                elementSelector: e => e,
                warningProvider: context.WarningProvider,
                defaultHideInvalidChoices: true,
                searchPredicate: (elem, q, _) =>
                    elem.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    ManeuverDisplayHelper.GetDiscipline(elem).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    ManeuverDisplayHelper.GetDescription(elem).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0,
                facetPredicate: MatchesFacetFilters,
                batchWarningProvider: context.BatchWarningProvider);

            _core.ElementDelivered += e => ElementDelivered?.Invoke(e);
            _core.ElementsDelivered += list => ElementsDelivered?.Invoke(list);
            _core.StateChanged += (_, __) => OnStateChanged();

            SeedPickedElements(context.InitialSelections);
            _focusedElement = GetFilteredElements().FirstOrDefault() ?? _core.Items.FirstOrDefault();
        }

        public string SearchText {
            get => _core.SearchText;
            set => _core.SearchText = value;
        }

        public bool HideInvalidChoices {
            get => _core.HideInvalidChoices;
            set {
                if (_core.HideInvalidChoices != value) {
                    if (value) {
                        if (_selectedLevelFilter.HasValue && !GetVisibleLevels(hideInvalid: true).Contains(_selectedLevelFilter.Value)) {
                            _selectedLevelFilter = null;
                        }
                        if (!string.IsNullOrEmpty(_selectedDisciplineFilter) &&
                            !GetVisibleDisciplines(hideInvalid: true).Contains(_selectedDisciplineFilter!, StringComparer.OrdinalIgnoreCase)) {
                            _selectedDisciplineFilter = null;
                        }
                    }
                    _core.HideInvalidChoices = value;
                }
            }
        }

        public int? SelectedLevelFilter {
            get => _selectedLevelFilter;
            set {
                if (_selectedLevelFilter != value) {
                    _selectedLevelFilter = value;
                    _core.RefreshFilter();
                }
            }
        }

        public string? SelectedDisciplineFilter {
            get => _selectedDisciplineFilter;
            set {
                if (!string.Equals(_selectedDisciplineFilter, value, StringComparison.OrdinalIgnoreCase)) {
                    _selectedDisciplineFilter = value;
                    _core.RefreshFilter();
                }
            }
        }

        public string? SelectedTypeFilter {
            get => _selectedTypeFilter;
            set {
                if (!string.Equals(_selectedTypeFilter, value, StringComparison.OrdinalIgnoreCase)) {
                    _selectedTypeFilter = value;
                    _core.RefreshFilter();
                }
            }
        }

        public void RefreshWarnings() => _core.RefreshWarnings();

        public IReadOnlyList<ValidationWarning> GetWarnings(SubsystemElement element) =>
            _core.GetWarnings(element);

        public bool HasUnmetWarnings(SubsystemElement element) =>
            _core.HasUnmetWarnings(element);

        public IReadOnlyList<int> GetVisibleLevels() => GetVisibleLevels(_core.HideInvalidChoices);

        private IReadOnlyList<int> GetVisibleLevels(bool hideInvalid) {
            IEnumerable<SubsystemElement> candidates = _core.Items;
            if (hideInvalid) {
                candidates = candidates.Where(e => !HasUnmetWarnings(e));
            }
            return candidates
                .Select(ManeuverDisplayHelper.GetLevel)
                .Where(l => l > 0)
                .Distinct()
                .OrderBy(l => l)
                .ToList();
        }

        public IReadOnlyList<string> GetVisibleDisciplines() => GetVisibleDisciplines(_core.HideInvalidChoices);

        private IReadOnlyList<string> GetVisibleDisciplines(bool hideInvalid) {
            IEnumerable<SubsystemElement> candidates = _core.Items;
            if (hideInvalid) {
                candidates = candidates.Where(e => !HasUnmetWarnings(e));
            }
            return candidates
                .Select(ManeuverDisplayHelper.GetDiscipline)
                .Where(d => !string.IsNullOrEmpty(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public IReadOnlyList<string> GetVisibleTypes() {
            if (!ShowTypeFilters) return Array.Empty<string>();
            return CanonicalManeuverTypes;
        }

        public IReadOnlyList<SubsystemElement> GetFilteredElements() => _core.FilteredItems;

        public bool IsPicked(SubsystemElement element) =>
            element != null && _pickedElements.Contains(element);

        public void SyncPickedElements(IEnumerable<SubsystemElement>? elements) {
            if (_isDelivering) {
                _syncedDuringDelivery = true;
            }
            SeedPickedElements(elements);
            _core.RefreshWarnings();
            _core.RefreshFilter();
        }

        private void SeedPickedElements(IEnumerable<SubsystemElement>? elements) {
            _pickedElements.Clear();
            if (elements == null) return;
            foreach (var elem in elements) {
                if (elem == null) continue;
                var poolMatch = _core.Items.Contains(elem)
                    ? elem
                    : _core.Items.FirstOrDefault(p => string.Equals(p.Name, elem.Name, StringComparison.OrdinalIgnoreCase));
                if (poolMatch != null && !_pickedElements.Contains(poolMatch)) {
                    _pickedElements.Add(poolMatch);
                }
            }
        }

        public void FocusElement(SubsystemElement? element) {
            if (!Equals(_focusedElement, element)) {
                _focusedElement = element;
                _core.NotifyStateChanged();
            }
        }

        public void SelectElementByName(string name) {
            if (string.IsNullOrEmpty(name)) return;
            var elem = _core.Items.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase));
            if (elem != null) {
                DeliverElement(elem);
            }
        }

        public void DeliverElement(SubsystemElement element) {
            if (element == null) return;

            _focusedElement = element;
            _isDelivering = true;
            _syncedDuringDelivery = false;
            try {
                if (IsSwapMode) {
                    if (_pickedElements.Contains(element)) {
                        _pickedElements.Clear();
                        _core.DeliverSelection(null, Array.Empty<SubsystemElement>());
                        ElementDeselected?.Invoke(element);
                    } else {
                        _pickedElements.Clear();
                        _pickedElements.Add(element);
                        _core.DeliverSelection(element, _pickedElements.ToList().AsReadOnly());
                    }
                } else {
                    if (_pickedElements.Contains(element)) {
                        _pickedElements.Remove(element);
                        _core.DeliverSelection(null, _pickedElements.ToList().AsReadOnly());
                        ElementDeselected?.Invoke(element);
                    } else {
                        _pickedElements.Add(element);
                        _core.DeliverSelection(element, _pickedElements.ToList().AsReadOnly());
                    }
                }

                if (!_syncedDuringDelivery) {
                    _core.NotifyStateChanged();
                }
            } finally {
                _isDelivering = false;
                _syncedDuringDelivery = false;
            }
        }

        private bool MatchesFacetFilters(SubsystemElement elem) {
            if (_selectedLevelFilter.HasValue && ManeuverDisplayHelper.GetLevel(elem) != _selectedLevelFilter.Value) {
                return false;
            }

            if (!string.IsNullOrEmpty(_selectedDisciplineFilter) &&
                !string.Equals(ManeuverDisplayHelper.GetDiscipline(elem), _selectedDisciplineFilter, StringComparison.OrdinalIgnoreCase)) {
                return false;
            }

            if (!string.IsNullOrEmpty(_selectedTypeFilter) &&
                !string.Equals(elem.Type, _selectedTypeFilter, StringComparison.OrdinalIgnoreCase)) {
                return false;
            }

            return true;
        }

        private void OnStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
