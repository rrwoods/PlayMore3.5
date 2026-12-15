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
        private readonly List<SubsystemElement> _pool;
        private readonly Dictionary<SubsystemElement, IReadOnlyList<ValidationWarning>> _warningsByElement =
            new Dictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>();
        private readonly List<SubsystemElement> _pickedElements = new List<SubsystemElement>();

        private string _searchText = "";
        private bool _hideInvalidChoices = true;
        private int? _selectedLevelFilter;
        private string? _selectedDisciplineFilter;
        private string? _selectedTypeFilter;
        private SubsystemElement? _focusedElement;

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
        public IReadOnlyList<SubsystemElement> Pool => _pool;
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

            _pool = source
                .OrderBy(ManeuverDisplayHelper.GetLevel)
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            ShowTypeFilters = !string.Equals(context.Filter, "stance", StringComparison.OrdinalIgnoreCase) &&
                              _pool.Any(e => !string.Equals(e.Type, "Stance", StringComparison.OrdinalIgnoreCase));

            RefreshWarnings();
            SeedPickedElements(context.InitialSelections);
            _focusedElement = GetFilteredElements().FirstOrDefault() ?? _pool.FirstOrDefault();
        }

        public string SearchText {
            get => _searchText;
            set {
                var val = value ?? "";
                if (_searchText != val) {
                    _searchText = val;
                    OnStateChanged();
                }
            }
        }

        public bool HideInvalidChoices {
            get => _hideInvalidChoices;
            set {
                if (_hideInvalidChoices != value) {
                    _hideInvalidChoices = value;
                    if (_hideInvalidChoices) {
                        if (_selectedLevelFilter.HasValue && !GetVisibleLevels().Contains(_selectedLevelFilter.Value)) {
                            _selectedLevelFilter = null;
                        }
                        if (!string.IsNullOrEmpty(_selectedDisciplineFilter) &&
                            !GetVisibleDisciplines().Contains(_selectedDisciplineFilter!, StringComparer.OrdinalIgnoreCase)) {
                            _selectedDisciplineFilter = null;
                        }
                    }
                    OnStateChanged();
                }
            }
        }

        public int? SelectedLevelFilter {
            get => _selectedLevelFilter;
            set {
                if (_selectedLevelFilter != value) {
                    _selectedLevelFilter = value;
                    OnStateChanged();
                }
            }
        }

        public string? SelectedDisciplineFilter {
            get => _selectedDisciplineFilter;
            set {
                if (!string.Equals(_selectedDisciplineFilter, value, StringComparison.OrdinalIgnoreCase)) {
                    _selectedDisciplineFilter = value;
                    OnStateChanged();
                }
            }
        }

        public string? SelectedTypeFilter {
            get => _selectedTypeFilter;
            set {
                if (!string.Equals(_selectedTypeFilter, value, StringComparison.OrdinalIgnoreCase)) {
                    _selectedTypeFilter = value;
                    OnStateChanged();
                }
            }
        }

        public void RefreshWarnings() {
            _warningsByElement.Clear();
            foreach (var elem in _pool) {
                var warnings = _context.WarningProvider?.Invoke(elem) ?? Array.Empty<ValidationWarning>();
                _warningsByElement[elem] = warnings;
            }
        }

        public IReadOnlyList<ValidationWarning> GetWarnings(SubsystemElement element) {
            if (element != null && _warningsByElement.TryGetValue(element, out var warnings)) {
                return warnings;
            }
            return Array.Empty<ValidationWarning>();
        }

        public bool HasUnmetWarnings(SubsystemElement element) =>
            GetWarnings(element).Any(w => w.Kind == WarningKind.Unmet);

        public IReadOnlyList<int> GetVisibleLevels() {
            IEnumerable<SubsystemElement> candidates = _pool;
            if (_hideInvalidChoices) {
                candidates = candidates.Where(e => !HasUnmetWarnings(e));
            }
            return candidates
                .Select(ManeuverDisplayHelper.GetLevel)
                .Where(l => l > 0)
                .Distinct()
                .OrderBy(l => l)
                .ToList();
        }

        public IReadOnlyList<string> GetVisibleDisciplines() {
            IEnumerable<SubsystemElement> candidates = _pool;
            if (_hideInvalidChoices) {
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

        public IReadOnlyList<SubsystemElement> GetFilteredElements() {
            return _pool.Where(MatchesFilters).ToList();
        }

        public bool IsPicked(SubsystemElement element) =>
            element != null && _pickedElements.Contains(element);

        public void SyncPickedElements(IEnumerable<SubsystemElement>? elements) {
            SeedPickedElements(elements);
            RefreshWarnings();
            OnStateChanged();
        }

        private void SeedPickedElements(IEnumerable<SubsystemElement>? elements) {
            _pickedElements.Clear();
            if (elements == null) return;
            foreach (var elem in elements) {
                if (elem == null) continue;
                var poolMatch = _pool.Contains(elem)
                    ? elem
                    : _pool.FirstOrDefault(p => string.Equals(p.Name, elem.Name, StringComparison.OrdinalIgnoreCase));
                if (poolMatch != null && !_pickedElements.Contains(poolMatch)) {
                    _pickedElements.Add(poolMatch);
                }
            }
        }

        public void FocusElement(SubsystemElement? element) {
            if (!Equals(_focusedElement, element)) {
                _focusedElement = element;
                OnStateChanged();
            }
        }

        public void SelectElementByName(string name) {
            if (string.IsNullOrEmpty(name)) return;
            var elem = _pool.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase));
            if (elem != null) {
                DeliverElement(elem);
            }
        }

        public void DeliverElement(SubsystemElement element) {
            if (element == null) return;

            _focusedElement = element;

            if (IsSwapMode) {
                if (_pickedElements.Contains(element)) {
                    _pickedElements.Clear();
                    ElementDelivered?.Invoke(null);
                    ElementDeselected?.Invoke(element);
                    ElementsDelivered?.Invoke(Array.Empty<SubsystemElement>());
                } else {
                    _pickedElements.Clear();
                    _pickedElements.Add(element);
                    ElementDelivered?.Invoke(element);
                    ElementsDelivered?.Invoke(_pickedElements.ToList().AsReadOnly());
                }
            } else {
                if (_pickedElements.Contains(element)) {
                    _pickedElements.Remove(element);
                    ElementDelivered?.Invoke(null);
                    ElementDeselected?.Invoke(element);
                } else {
                    _pickedElements.Add(element);
                    ElementDelivered?.Invoke(element);
                }
                ElementsDelivered?.Invoke(_pickedElements.ToList().AsReadOnly());
            }

            OnStateChanged();
        }

        private bool MatchesFilters(SubsystemElement elem) {
            if (_hideInvalidChoices && HasUnmetWarnings(elem)) {
                return false;
            }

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

            if (!string.IsNullOrWhiteSpace(_searchText)) {
                string q = _searchText.Trim();
                bool matchName = elem.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                bool matchDisc = ManeuverDisplayHelper.GetDiscipline(elem).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                bool matchDesc = ManeuverDisplayHelper.GetDescription(elem).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!matchName && !matchDisc && !matchDesc) {
                    return false;
                }
            }

            return true;
        }

        private void OnStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
