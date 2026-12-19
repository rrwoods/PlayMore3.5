using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems {
    public class PickerContext {
        public string ElementType { get; set; } = "";
        public string? Filter { get; set; }
        public int AcquisitionLevel { get; set; }
        public IReadOnlyList<SubsystemElement>? CandidateElements { get; set; }
        public string? SelectedElementName { get; set; }
        public Func<SubsystemElement, IReadOnlyList<ValidationWarning>> WarningProvider { get; set; } = _ => Array.Empty<ValidationWarning>();
        public Func<IReadOnlyList<SubsystemElement>, IReadOnlyDictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>>? BatchWarningProvider { get; set; }
    }

    public sealed class PickerOption {
        public string Id { get; }
        public string DisplayName { get; }
        public string SearchText { get; }
        public IReadOnlyDictionary<string, string> Facets { get; }
        public IReadOnlyList<ValidationWarning> Warnings { get; }
        public bool HasUnmetWarnings { get; }
        public Func<Control> CardFactory { get; }

        public PickerOption(
            string id,
            string displayName,
            string searchText,
            Func<Control> cardFactory,
            IReadOnlyDictionary<string, string>? facets = null,
            IReadOnlyList<ValidationWarning>? warnings = null) {
            Id = id ?? "";
            DisplayName = displayName ?? id ?? "";
            SearchText = searchText ?? DisplayName;
            CardFactory = cardFactory ?? throw new ArgumentNullException(nameof(cardFactory));
            Facets = facets ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Warnings = warnings ?? Array.Empty<ValidationWarning>();
            HasUnmetWarnings = Warnings.Any(w => w.Kind == WarningKind.Unmet);
        }
    }

    public sealed class PickerFacetFilter {
        public string Key { get; }
        public string Label { get; }
        public IReadOnlyList<string> Values { get; }

        public PickerFacetFilter(string key, string label, IReadOnlyList<string> values) {
            Key = key ?? throw new ArgumentNullException(nameof(key));
            Label = label ?? key;
            Values = values ?? Array.Empty<string>();
        }
    }

    public sealed class PickerSpec {
        public string Title { get; }
        public IReadOnlyList<PickerOption> Options { get; }
        public IReadOnlyList<PickerFacetFilter> Facets { get; }
        public bool ShowHideInvalidToggle { get; }
        public bool AllowFreeText { get; }
        public string InitialFreeText { get; }

        public PickerSpec(
            string title,
            IReadOnlyList<PickerOption> options,
            IReadOnlyList<PickerFacetFilter>? facets = null,
            bool showHideInvalidToggle = true,
            bool allowFreeText = false,
            string? initialFreeText = null) {
            Title = title ?? "Select Option";
            Options = options ?? Array.Empty<PickerOption>();
            Facets = facets ?? Array.Empty<PickerFacetFilter>();
            ShowHideInvalidToggle = showHideInvalidToggle;
            AllowFreeText = allowFreeText;
            InitialFreeText = initialFreeText ?? "";
        }
    }
}
