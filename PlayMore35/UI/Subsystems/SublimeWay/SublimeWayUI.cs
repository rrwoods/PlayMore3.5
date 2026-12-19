using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.SublimeWay {
    public class SublimeWayUI : ISubsystemUI {
        public string SubsystemId => "martial_maneuvers";

        public bool IsActive(ICharacterSession session) {
            if (session == null) return false;
            return session.IsSubsystemActive(SubsystemId);
        }

        public Control? CreateDedicatedTab(ISubsystemUIHost host) {
            if (host == null) throw new ArgumentNullException(nameof(host));
            return new SublimeWayHostTabPage(host);
        }

        private sealed class SublimeWayHostTabPage : TabPage, ISubsystemTab {
            private readonly SublimeWayTabPage _content;

            public SublimeWayHostTabPage(ISubsystemUIHost host) {
                Text = "Maneuvers";
                Font = AppFonts.Default;
                _content = new SublimeWayTabPage(host) {
                    Dock = DockStyle.Fill
                };
                Controls.Add(_content);
                Enter += (s, e) => RefreshTab();
            }

            public void RefreshTab() => _content.RefreshTab();
        }

        public ISubsystemElementPicker CreateElementPicker(ICharacterSession session, ElementPickerContext context) {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (context == null) throw new ArgumentNullException(nameof(context));
            return new ManeuverPicker(session, context);
        }

        public PickerSpec CreatePickerSpec(ICharacterSession session, PickerContext context) {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (context == null) throw new ArgumentNullException(nameof(context));

            SubsystemDefinition? definition = null;
            if (session.Catalog != null && session.Catalog.TryGetSubsystem(SubsystemId, out var subDef)) {
                definition = subDef;
            } else {
                definition = session.GetSubsystem(SubsystemId)?.Definition;
            }

            IEnumerable<SubsystemElement> source;
            if (context.CandidateElements != null) {
                source = context.CandidateElements;
            } else if (definition != null) {
                source = definition.Elements.Values
                    .Where(e => string.IsNullOrEmpty(context.Filter) || e.MatchesFilter(context.Filter, definition));
            } else {
                source = Array.Empty<SubsystemElement>();
            }

            var pool = source
                .OrderBy(ManeuverDisplayHelper.GetLevel)
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            IReadOnlyDictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>? batchWarnings =
                context.BatchWarningProvider != null ? context.BatchWarningProvider(pool) : null;

            bool isStanceOnly = string.Equals(context.Filter, "stance", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(context.ElementType, "stance", StringComparison.OrdinalIgnoreCase) ||
                pool.All(e => string.Equals(e.Type, "Stance", StringComparison.OrdinalIgnoreCase));

            var options = new List<PickerOption>(pool.Count);
            var levels = new SortedSet<int>();
            var disciplines = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var types = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var elem in pool) {
                IReadOnlyList<ValidationWarning> warnings = batchWarnings != null && batchWarnings.TryGetValue(elem, out var bw)
                    ? bw
                    : (context.WarningProvider != null ? context.WarningProvider(elem) : Array.Empty<ValidationWarning>());

                int level = ManeuverDisplayHelper.GetLevel(elem);
                string discipline = ManeuverDisplayHelper.GetDiscipline(elem);
                string type = elem.Type ?? "";
                string desc = ManeuverDisplayHelper.GetDescription(elem);

                if (level > 0) levels.Add(level);
                if (!string.IsNullOrWhiteSpace(discipline)) disciplines.Add(discipline);
                if (!isStanceOnly && !string.IsNullOrWhiteSpace(type)) types.Add(type);

                var facets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (level > 0) facets["level"] = level.ToString();
                if (!string.IsNullOrWhiteSpace(discipline)) facets["discipline"] = discipline;
                if (!isStanceOnly && !string.IsNullOrWhiteSpace(type)) facets["type"] = type;

                string searchText = $"{elem.Name} {discipline} {type} {desc}";
                var capturedElem = elem;
                var capturedWarnings = warnings;
                options.Add(new PickerOption(
                    id: elem.Name,
                    displayName: elem.Name,
                    searchText: searchText,
                    cardFactory: () => new ManeuverCard(capturedElem, capturedWarnings),
                    facets: facets,
                    warnings: warnings));
            }

            var facetFilters = new List<PickerFacetFilter>();
            if (levels.Count > 0) {
                facetFilters.Add(new PickerFacetFilter("level", "Level", levels.Select(l => l.ToString()).ToList()));
            }
            if (disciplines.Count > 0) {
                facetFilters.Add(new PickerFacetFilter("discipline", "Discipline", disciplines.ToList()));
            }
            if (!isStanceOnly && types.Count > 0) {
                string[] preferredOrder = { "Strike", "Boost", "Counter", "Other" };
                var orderedTypes = preferredOrder.Where(t => types.Contains(t))
                    .Concat(types.Where(t => !preferredOrder.Contains(t, StringComparer.OrdinalIgnoreCase)).OrderBy(t => t))
                    .ToList();
                facetFilters.Add(new PickerFacetFilter("type", "Type", orderedTypes));
            }

            string title = isStanceOnly ? "Select Stance" : "Select Maneuver";
            return new PickerSpec(title, options, facetFilters, showHideInvalidToggle: true);
        }
    }
}
