using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using PlayMore35.Global;
using PlayMore35.Subsystems;

namespace PlayMore35.UI.Subsystems.PactMagic {
    public class PactMagicUI : ISubsystemUI {
        public string SubsystemId => "pact_magic";

        public bool IsActive(ICharacterSession session) {
            if (session == null) return false;

            if (session.IsSubsystemActive("pact_magic")) return true;

            var capacityStat = session.GetStatistic("number of vestiges");
            if (capacityStat != null && capacityStat.Value > 0) return true;

            var slots = session.GetSubsystemSlots("pact_magic", "vestiges");
            if (slots.Any(s => !string.IsNullOrEmpty(s.Element) && s.State != "empty")) {
                return true;
            }

            return false;
        }

        public Control? CreateDedicatedTab(ISubsystemUIHost host) {
            if (host == null) throw new ArgumentNullException(nameof(host));
            return new PactMagicTabPage(host);
        }

        public ISubsystemElementPicker CreateElementPicker(ICharacterSession session, ElementPickerContext context) {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (context == null) throw new ArgumentNullException(nameof(context));
            return new PactMagicElementPicker(session, context);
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

            var pool = source.OrderBy(v => v.GetProperty<int>("level")).ThenBy(v => v.Name, StringComparer.OrdinalIgnoreCase).ToList();
            IReadOnlyDictionary<SubsystemElement, IReadOnlyList<ValidationWarning>>? batchWarnings =
                context.BatchWarningProvider != null ? context.BatchWarningProvider(pool) : null;

            var options = new List<PickerOption>(pool.Count);
            var levels = new SortedSet<int>();

            foreach (var elem in pool) {
                IReadOnlyList<ValidationWarning> warnings = batchWarnings != null && batchWarnings.TryGetValue(elem, out var bw)
                    ? bw
                    : (context.WarningProvider != null ? context.WarningProvider(elem) : Array.Empty<ValidationWarning>());

                int level = elem.GetProperty<int>("level");
                if (level > 0) levels.Add(level);
                string desc = elem.GetProperty<string>("description", "") ?? "";
                string metadata = level > 0 ? $"Level {level} Vestige" : "Vestige";

                var facets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (level > 0) facets["level"] = level.ToString();

                var capturedElem = elem;
                var capturedWarnings = warnings;
                options.Add(new PickerOption(
                    id: elem.Name,
                    displayName: elem.Name,
                    searchText: $"{elem.Name} {metadata} {desc}",
                    cardFactory: () => new DetailedOptionCard(capturedElem.Name, metadata, desc, capturedWarnings),
                    facets: facets,
                    warnings: warnings));
            }

            var facetFilters = new List<PickerFacetFilter>();
            if (levels.Count > 0) {
                facetFilters.Add(new PickerFacetFilter("level", "Level", levels.Select(l => l.ToString()).ToList()));
            }

            return new PickerSpec("Select Vestige", options, facetFilters, showHideInvalidToggle: true);
        }
    }
}
