using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems {
    public sealed class ElementDetailsModel {
        public bool HasElement { get; }
        public string EmptyMessage { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public IReadOnlyList<ElementMetadataLine> MetadataLines { get; }
        public IReadOnlyList<ValidationWarning> Warnings { get; }
        public string Description { get; }
        public string SourceText { get; }

        private ElementDetailsModel(
            bool hasElement,
            string emptyMessage,
            string title,
            string subtitle,
            IReadOnlyList<ElementMetadataLine> metadataLines,
            IReadOnlyList<ValidationWarning> warnings,
            string description,
            string sourceText) {
            HasElement = hasElement;
            EmptyMessage = emptyMessage;
            Title = title;
            Subtitle = subtitle;
            MetadataLines = metadataLines;
            Warnings = warnings;
            Description = description;
            SourceText = sourceText;
        }

        public static ElementDetailsModel Empty(string message) =>
            new ElementDetailsModel(
                hasElement: false,
                emptyMessage: message,
                title: "",
                subtitle: "",
                metadataLines: Array.Empty<ElementMetadataLine>(),
                warnings: Array.Empty<ValidationWarning>(),
                description: "",
                sourceText: "");

        public static ElementDetailsModel ForElement(
            string title,
            string subtitle,
            IReadOnlyList<ElementMetadataLine> metadataLines,
            IReadOnlyList<ValidationWarning> warnings,
            string description,
            string sourceText) =>
            new ElementDetailsModel(
                hasElement: true,
                emptyMessage: "",
                title: title,
                subtitle: subtitle,
                metadataLines: metadataLines,
                warnings: warnings,
                description: description,
                sourceText: sourceText);

        public static ElementDetailsModel FromElement(
            SubsystemElement? element,
            ElementDetailsDisplayDefinition? display,
            IReadOnlyList<ValidationWarning>? warnings = null,
            string emptyMessage = "Select an element to view details.") {
            if (element == null) {
                return Empty(emptyMessage);
            }
            var def = display ?? ElementDetailsDisplayDefinition.Default;
            return ForElement(
                element.Name,
                def.FormatSubtitle(element),
                def.GetMetadataLines(element),
                warnings ?? Array.Empty<ValidationWarning>(),
                def.GetDescription(element),
                def.GetSourceText(element));
        }
    }
    public class DefaultElementPickerItem {
        public SubsystemElement? Element { get; }
        public string DisplayName => Element != null ? Element.Name : "(None)";
        public IReadOnlyList<ValidationWarning> Warnings { get; }
        public bool HasWarning => Warnings.Count > 0;

        public WarningKind? WorstWarningKind {
            get {
                if (Warnings.Count == 0) return null;
                return Warnings.Any(w => w.Kind == WarningKind.Unmet)
                    ? WarningKind.Unmet
                    : WarningKind.ItemDependent;
            }
        }

        public string? BadgeText {
            get {
                if (!HasWarning) return null;
                return WorstWarningKind == WarningKind.Unmet ? "⚠" : "🛈";
            }
        }

        public DefaultElementPickerItem(SubsystemElement? element, IEnumerable<ValidationWarning>? warnings = null) {
            Element = element;
            Warnings = warnings != null ? warnings.ToList().AsReadOnly() : (IReadOnlyList<ValidationWarning>)Array.Empty<ValidationWarning>();
        }

        public override string ToString() => DisplayName;
    }

    public class DefaultElementPickerViewModel {
        private readonly ICharacterSession _session;
        private readonly ElementPickerContext _context;
        private readonly SubsystemDefinition? _definition;
        private readonly List<SubsystemElement> _allElements;

        private string _searchText = "";
        private bool _hideInvalidChoices = false;
        private int _selectedIndex = -1;
        private readonly List<DefaultElementPickerItem> _filteredItems = new List<DefaultElementPickerItem>();

        public event Action<SubsystemElement?>? ElementDelivered;
        public event Action<IReadOnlyList<SubsystemElement>>? ElementsDelivered;
        public event EventHandler? StateChanged;

        public DefaultElementPickerViewModel(ICharacterSession session, ElementPickerContext context, IEnumerable<SubsystemElement>? elements = null) {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _context = context ?? throw new ArgumentNullException(nameof(context));

            if (!string.IsNullOrEmpty(context.ElementType)) {
                if (session.Catalog != null && session.Catalog.TryGetSubsystem(context.ElementType!, out var subDef)) {
                    _definition = subDef;
                } else if (session.Subsystems != null) {
                    var engine = session.GetSubsystem(context.ElementType!) ??
                                 session.Subsystems.FirstOrDefault(e =>
                                     e.Definition.SlotGroups.Values.Any(g => string.Equals(g.Filter, context.ElementType, StringComparison.OrdinalIgnoreCase)) ||
                                     e.Definition.Elements.Values.Any(el => el.MatchesFilter(context.ElementType, e.Definition)));
                    if (engine != null) {
                        _definition = engine.Definition;
                    }
                }
            }

            var sourceElements = elements ?? context.CandidateElements;
            if (_definition == null && sourceElements != null) {
                var firstElem = sourceElements.FirstOrDefault();
                if (firstElem != null) {
                    if (session.Catalog?.Subsystems != null) {
                        _definition = session.Catalog.Subsystems.Values.FirstOrDefault(d => d.Elements.ContainsKey(firstElem.Name));
                    }
                    if (_definition == null && session.Subsystems != null) {
                        _definition = session.Subsystems.Select(e => e.Definition).FirstOrDefault(d => d.Elements.ContainsKey(firstElem.Name));
                    }
                }
            }

            if (sourceElements != null) {
                _allElements = new List<SubsystemElement>(sourceElements);
            } else if (string.Equals(context.ElementType, "feats", StringComparison.OrdinalIgnoreCase) &&
                       session.Catalog?.Feats != null &&
                       session.Catalog.Feats.Count > 0) {
                _allElements = session.Catalog.Feats.Values
                    .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            } else if (_definition != null) {
                _allElements = new List<SubsystemElement>(_definition.Elements.Values);
            } else {
                _allElements = new List<SubsystemElement>();
            }

            ApplyFilter();
        }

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

        public IReadOnlyList<DefaultElementPickerItem> FilteredItems => _filteredItems;

        public int SelectedIndex {
            get => _selectedIndex;
            set => SetSelectedIndex(value);
        }

        public string DetailsText {
            get {
                if (_selectedIndex < 0) {
                    return "Select an element to view details.";
                }
                var item = _filteredItems[_selectedIndex];
                if (item.Element != null) {
                    return FormatElementDetails(item.Element, item.Warnings);
                }
                return "(None selected)";
            }
        }

        public ElementDetailsModel SelectedDetails {
            get {
                if (_selectedIndex < 0) {
                    return ElementDetailsModel.Empty("Select an element to view details.");
                }
                var item = _filteredItems[_selectedIndex];
                if (item.Element == null) {
                    return ElementDetailsModel.Empty("(None selected)");
                }
                return BuildElementDetails(item.Element, item.Warnings);
            }
        }

        private void SetSelectedIndex(int index) {
            if (_selectedIndex == index) {
                return;
            }
            if (index < -1 || index >= _filteredItems.Count) {
                index = -1;
            }
            _selectedIndex = index;
            OnStateChanged();
            if (index >= 0 && index < _filteredItems.Count) {
                var item = _filteredItems[index];
                if (item.Element != null) {
                    ElementDelivered?.Invoke(item.Element);
                    ElementsDelivered?.Invoke(new[] { item.Element });
                } else {
                    ElementDelivered?.Invoke(null);
                    ElementsDelivered?.Invoke(Array.Empty<SubsystemElement>());
                }
            }
        }

        private void ApplyFilter() {
            _filteredItems.Clear();

            // Always add (None) option at the top
            _filteredItems.Add(new DefaultElementPickerItem(null, Array.Empty<ValidationWarning>()));

            var searchText = _searchText.Trim();
            var filter = _context.Filter;
            foreach (var elem in _allElements) {
                if (!elem.MatchesFilter(filter, _definition)) {
                    continue;
                }

                IReadOnlyList<ValidationWarning> warnings = Array.Empty<ValidationWarning>();
                if (_context.WarningProvider != null) {
                    warnings = _context.WarningProvider(elem) ?? Array.Empty<ValidationWarning>();
                }

                if (_hideInvalidChoices && warnings.Any(w => w.Kind == WarningKind.Unmet)) {
                    continue;
                }

                if (!string.IsNullOrEmpty(searchText) &&
                    !MatchesSearch(elem, warnings, searchText)) {
                    continue;
                }

                _filteredItems.Add(new DefaultElementPickerItem(elem, warnings));
            }

            _selectedIndex = -1;
        }

        private bool MatchesSearch(SubsystemElement element, IReadOnlyList<ValidationWarning> warnings, string searchText) {
            if (element.Name.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0) {
                return true;
            }
            var display = _definition?.DetailsDisplay ?? ElementDetailsDisplayDefinition.Default;
            var desc = display.GetDescription(element);
            if (!string.IsNullOrEmpty(desc) && desc.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0) {
                return true;
            }
            foreach (var w in warnings) {
                if (FormatWarning(w).IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0) {
                    return true;
                }
            }
            return false;
        }

        private ElementDetailsModel BuildElementDetails(SubsystemElement element, IReadOnlyList<ValidationWarning> warnings) {
            return ElementDetailsModel.FromElement(element, _definition?.DetailsDisplay, warnings);
        }

        private string FormatElementDetails(SubsystemElement element, IReadOnlyList<ValidationWarning> warnings) {
            var display = _definition?.DetailsDisplay ?? ElementDetailsDisplayDefinition.Default;
            var desc = display.GetDescription(element);
            var warningText = warnings.Count > 0
                ? "\n\n" + string.Join("\n", warnings.Select(FormatWarning))
                : "";
            return $"{element.Name}\n{desc}{warningText}";
        }

        private static string FormatWarning(ValidationWarning warning) {
            return warning.Kind == WarningKind.ItemDependent
                ? $"[Item-Dependent: {warning.Message} (satisfied by equipped items)]"
                : $"[Warning: {warning.Message}]";
        }

        protected virtual void OnStateChanged() {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
