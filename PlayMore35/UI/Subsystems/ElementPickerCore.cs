using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems {
    /// <summary>
    /// Composable delegate owning shared element-picker state and mechanics:
    /// search text, HideInvalidChoices, WarningProvider caching, filtering, and element delivery.
    /// </summary>
    public sealed class ElementPickerCore<TItem> {
        private readonly IReadOnlyList<TItem> _items;
        private readonly Func<TItem, SubsystemElement?> _elementSelector;
        private readonly Func<SubsystemElement, IReadOnlyList<ValidationWarning>>? _warningProvider;
        private readonly Func<IReadOnlyList<SubsystemElement>, IReadOnlyDictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>>? _batchWarningProvider;
        private readonly Func<TItem, string, IReadOnlyList<ValidationWarning>, bool>? _searchPredicate;
        private readonly Func<TItem, bool>? _facetPredicate;
        private readonly Func<TItem, bool>? _bypassFilterPredicate;
        private readonly Dictionary<SubsystemElement, IReadOnlyList<ValidationWarning>> _warningsByElement =
            new Dictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>();
        private readonly List<TItem> _filteredItems = new List<TItem>();

        private string _searchText = "";
        private bool _hideInvalidChoices;

        public event Action<SubsystemElement?>? ElementDelivered;
        public event Action<IReadOnlyList<SubsystemElement>>? ElementsDelivered;
        public event EventHandler? StateChanged;

        public ElementPickerCore(
            IReadOnlyList<TItem> items,
            Func<TItem, SubsystemElement?> elementSelector,
            Func<SubsystemElement, IReadOnlyList<ValidationWarning>>? warningProvider = null,
            bool defaultHideInvalidChoices = false,
            Func<TItem, string, IReadOnlyList<ValidationWarning>, bool>? searchPredicate = null,
            Func<TItem, bool>? facetPredicate = null,
            Func<TItem, bool>? bypassFilterPredicate = null,
            Func<IReadOnlyList<SubsystemElement>, IReadOnlyDictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>>? batchWarningProvider = null) {
            _items = items ?? throw new ArgumentNullException(nameof(items));
            _elementSelector = elementSelector ?? throw new ArgumentNullException(nameof(elementSelector));
            _warningProvider = warningProvider;
            _batchWarningProvider = batchWarningProvider;
            _hideInvalidChoices = defaultHideInvalidChoices;
            _searchPredicate = searchPredicate;
            _facetPredicate = facetPredicate;
            _bypassFilterPredicate = bypassFilterPredicate;

            RefreshWarnings();
            ApplyFilter();
        }

        public IReadOnlyList<TItem> Items => _items;
        public IReadOnlyList<TItem> FilteredItems => _filteredItems;

        public string SearchText {
            get => _searchText;
            set {
                var normalized = value ?? "";
                if (_searchText != normalized) {
                    _searchText = normalized;
                    ApplyFilter();
                    OnStateChanged();
                }
            }
        }

        public bool HideInvalidChoices {
            get => _hideInvalidChoices;
            set {
                if (_hideInvalidChoices != value) {
                    _hideInvalidChoices = value;
                    ApplyFilter();
                    OnStateChanged();
                }
            }
        }

        public void RefreshWarnings() {
            _warningsByElement.Clear();
            if (_batchWarningProvider != null) {
                var distinctElements = new List<SubsystemElement>();
                var seen = new HashSet<SubsystemElement>();
                foreach (var item in _items) {
                    var elem = _elementSelector(item);
                    if (elem != null && seen.Add(elem)) {
                        distinctElements.Add(elem);
                    }
                }
                if (distinctElements.Count > 0) {
                    var batch = _batchWarningProvider(distinctElements);
                    foreach (var elem in distinctElements) {
                        _warningsByElement[elem] = batch != null && batch.TryGetValue(elem, out var warnings)
                            ? warnings
                            : Array.Empty<ValidationWarning>();
                    }
                }
                return;
            }
            foreach (var item in _items) {
                var elem = _elementSelector(item);
                if (elem == null || _warningsByElement.ContainsKey(elem)) {
                    continue;
                }
                var warnings = _warningProvider?.Invoke(elem) ?? Array.Empty<ValidationWarning>();
                _warningsByElement[elem] = warnings;
            }
        }

        public IReadOnlyList<ValidationWarning> GetWarnings(SubsystemElement? element) {
            if (element != null && _warningsByElement.TryGetValue(element, out var warnings)) {
                return warnings;
            }
            return Array.Empty<ValidationWarning>();
        }

        public bool HasUnmetWarnings(SubsystemElement? element) =>
            GetWarnings(element).Any(w => w.Kind == WarningKind.Unmet);

        public void RefreshFilter() {
            ApplyFilter();
            OnStateChanged();
        }

        public bool Matches(TItem item) {
            if (_bypassFilterPredicate != null && _bypassFilterPredicate(item)) {
                return true;
            }

            var elem = _elementSelector(item);
            if (_hideInvalidChoices && HasUnmetWarnings(elem)) {
                return false;
            }

            if (_facetPredicate != null && !_facetPredicate(item)) {
                return false;
            }

            var query = _searchText.Trim();
            if (!string.IsNullOrEmpty(query)) {
                if (_searchPredicate != null) {
                    return _searchPredicate(item, query, GetWarnings(elem));
                }
                if (elem == null || elem.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) {
                    return false;
                }
            }

            return true;
        }

        private void ApplyFilter() {
            _filteredItems.Clear();
            foreach (var item in _items) {
                if (Matches(item)) {
                    _filteredItems.Add(item);
                }
            }
        }

        public void DeliverSingle(SubsystemElement? element) {
            ElementDelivered?.Invoke(element);
            ElementsDelivered?.Invoke(element != null
                ? new[] { element }
                : Array.Empty<SubsystemElement>());
        }

        public void DeliverSelection(SubsystemElement? singleElement, IReadOnlyList<SubsystemElement> elements) {
            ElementDelivered?.Invoke(singleElement);
            ElementsDelivered?.Invoke(elements ?? Array.Empty<SubsystemElement>());
        }

        public void NotifyStateChanged() => OnStateChanged();

        private void OnStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
