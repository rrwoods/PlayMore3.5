using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems {
    public sealed class ElementMetadataLine {
        public string Label { get; }
        public string Value { get; }

        public ElementMetadataLine(string label, string value) {
            Label = label;
            Value = value;
        }
    }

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

            if (_definition == null && elements != null) {
                var firstElem = elements.FirstOrDefault();
                if (firstElem != null) {
                    if (session.Catalog?.Subsystems != null) {
                        _definition = session.Catalog.Subsystems.Values.FirstOrDefault(d => d.Elements.ContainsKey(firstElem.Name));
                    }
                    if (_definition == null && session.Subsystems != null) {
                        _definition = session.Subsystems.Select(e => e.Definition).FirstOrDefault(d => d.Elements.ContainsKey(firstElem.Name));
                    }
                }
            }

            if (elements != null) {
                _allElements = new List<SubsystemElement>(elements);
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

        private static bool MatchesSearch(SubsystemElement element, IReadOnlyList<ValidationWarning> warnings, string searchText) {
            if (element.Name.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0) {
                return true;
            }
            var desc = element.GetProperty<string>("description", "");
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

        private static readonly HashSet<string> ReservedDetailsProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "name", "description", "discipline", "level", "type", "actionType",
            "prerequisites", "prerequisiteCount", "source", "verbs", "effects"
        };

        private static ElementDetailsModel BuildElementDetails(SubsystemElement element, IReadOnlyList<ValidationWarning> warnings) {
            var subtitleParts = new List<string>();

            var discipline = element.GetProperty<string>("discipline", "").Trim();
            if (!string.IsNullOrEmpty(discipline)) {
                subtitleParts.Add(discipline);
            }

            var hasLevel = element.Properties.ContainsKey("level");
            var level = element.GetProperty<int>("level", 0);
            var type = element.Type.Trim();
            var showType = !string.IsNullOrEmpty(type) && !string.Equals(type, "Other", StringComparison.OrdinalIgnoreCase);

            if (hasLevel && level > 0) {
                subtitleParts.Add(showType ? $"Level {level} {type}" : $"Level {level}");
            } else if (showType) {
                subtitleParts.Add(type);
            }

            var actionType = element.GetProperty<string>("actionType", "").Trim();
            if (!string.IsNullOrEmpty(actionType)) {
                subtitleParts.Add($"{CapitalizeFirst(actionType)} action");
            }

            var metadata = new List<ElementMetadataLine>();
            var prerequisites = element.GetProperty<string>("prerequisites", "").Trim();
            if (!string.IsNullOrEmpty(prerequisites)) {
                metadata.Add(new ElementMetadataLine("Prerequisites", prerequisites));
            }

            foreach (var kvp in element.Properties) {
                if (ReservedDetailsProperties.Contains(kvp.Key) || kvp.Value == null) {
                    continue;
                }
                if (kvp.Value is JObject || kvp.Value is JArray || kvp.Value is System.Collections.IEnumerable && !(kvp.Value is string)) {
                    continue;
                }
                var text = kvp.Value.ToString()?.Trim() ?? "";
                if (string.IsNullOrEmpty(text)) {
                    continue;
                }
                metadata.Add(new ElementMetadataLine(HumanizePropertyKey(kvp.Key), text));
            }

            var sourceText = FormatSource(element);
            var description = element.GetProperty<string>("description", "");

            return ElementDetailsModel.ForElement(
                element.Name,
                string.Join(" · ", subtitleParts),
                metadata.AsReadOnly(),
                warnings,
                description,
                sourceText);
        }

        private static string FormatSource(SubsystemElement element) {
            if (!element.Properties.TryGetValue("source", out var rawSource) || rawSource == null) {
                return "";
            }
            if (rawSource is JObject srcObj) {
                var book = srcObj["book"]?.ToString()?.Trim() ?? "";
                var page = srcObj["page"]?.ToString()?.Trim() ?? "";
                if (!string.IsNullOrEmpty(book) && !string.IsNullOrEmpty(page)) {
                    return $"{book}, p. {page}";
                }
                return book;
            }
            return rawSource.ToString()?.Trim() ?? "";
        }

        private static string CapitalizeFirst(string value) {
            if (string.IsNullOrEmpty(value)) return value;
            return char.ToUpper(value[0], CultureInfo.CurrentCulture) + value.Substring(1);
        }

        private static string HumanizePropertyKey(string key) {
            if (string.IsNullOrEmpty(key)) return key;
            var sb = new StringBuilder();
            for (int i = 0; i < key.Length; i++) {
                char c = key[i];
                if (c == '_' || c == '-') {
                    sb.Append(' ');
                    continue;
                }
                if (i > 0 && char.IsUpper(c) && !char.IsUpper(key[i - 1]) && key[i - 1] != ' ') {
                    sb.Append(' ');
                }
                sb.Append(i == 0 ? char.ToUpper(c, CultureInfo.CurrentCulture) : c);
            }
            return sb.ToString();
        }

        private static string FormatElementDetails(SubsystemElement element, IReadOnlyList<ValidationWarning> warnings) {
            var desc = element.GetProperty<string>("description", "");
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
