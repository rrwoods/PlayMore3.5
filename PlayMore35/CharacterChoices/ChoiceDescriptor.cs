using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Effects;

namespace PlayMore35.CharacterChoices {
    public enum ChoiceUniqueScope {
        None,
        Slot,
        Source,
        Character
    }

    public class ChoiceDescriptor : IJsonable {
        public string Id { get; }
        public string Key { get; }
        public string Label { get; }
        public string Domain { get; }
        public string Filter { get; }
        public string Fallback { get; }
        public string DependsOn { get; }
        public int MinimumPrerequisiteCount { get; }
        public string? SlotGroup { get; }
        public IReadOnlyList<string> ExcludeValues { get; }
        public IReadOnlyList<string> DistinctFrom { get; }
        public IToggle? When { get; }
        public ChoiceUniqueScope UniqueScope { get; }
        public IReadOnlyList<string> Options { get; }

        public ChoiceDescriptor(
            string id,
            string label,
            string domain,
            string? filter = null,
            string? fallback = null,
            string? dependsOn = null,
            int minimumPrerequisiteCount = 0,
            string? slotGroup = null,
            string? key = null,
            IEnumerable<string>? excludeValues = null,
            IEnumerable<string>? distinctFrom = null,
            IToggle? when = null,
            ChoiceUniqueScope uniqueScope = ChoiceUniqueScope.None,
            IEnumerable<string>? options = null) {
            Id = id ?? "";
            Key = !string.IsNullOrWhiteSpace(key) ? key! : Id;
            Label = label ?? "";
            Domain = domain ?? "";
            Filter = filter ?? "";
            Fallback = fallback ?? "";
            DependsOn = dependsOn ?? "";
            MinimumPrerequisiteCount = minimumPrerequisiteCount;
            SlotGroup = slotGroup;
            ExcludeValues = NormalizeStringList(excludeValues);
            DistinctFrom = NormalizeStringList(distinctFrom);
            When = when;
            UniqueScope = uniqueScope;
            Options = NormalizeStringList(options);
        }

        public ChoiceDescriptor(JObject json)
            : this(
                id: (string?)json?["id"] ?? "",
                label: (string?)json?["label"] ?? "",
                domain: (string?)json?["domain"] ?? "",
                filter: (string?)json?["filter"],
                fallback: (string?)json?["fallback"],
                dependsOn: (string?)json?["dependsOn"],
                minimumPrerequisiteCount: (int?)json?["minimumPrerequisiteCount"] ?? 0,
                slotGroup: (string?)json?["slotGroup"],
                key: (string?)json?["key"],
                excludeValues: ParseStringList(json?["exclude_values"]),
                distinctFrom: ParseStringList(json?["distinct_from"]),
                when: Toggle.FromJson(json?["when"]),
                uniqueScope: ParseUniqueScope((string?)json?["unique_scope"]),
                options: ParseStringList(json?["options"])) {
        }

        public static ChoiceUniqueScope ParseUniqueScope(string? value) {
            if (string.IsNullOrWhiteSpace(value)) {
                return ChoiceUniqueScope.None;
            }
            string trimmed = value!.Trim();
            if (string.Equals(trimmed, "slot", StringComparison.OrdinalIgnoreCase)) {
                return ChoiceUniqueScope.Slot;
            }
            if (string.Equals(trimmed, "source", StringComparison.OrdinalIgnoreCase)) {
                return ChoiceUniqueScope.Source;
            }
            if (string.Equals(trimmed, "character", StringComparison.OrdinalIgnoreCase)) {
                return ChoiceUniqueScope.Character;
            }
            return ChoiceUniqueScope.None;
        }

        private static IReadOnlyList<string> NormalizeStringList(IEnumerable<string>? source) {
            if (source == null) {
                return Array.Empty<string>();
            }
            var list = new List<string>();
            foreach (var item in source) {
                if (!string.IsNullOrWhiteSpace(item)) {
                    list.Add(item.Trim());
                }
            }
            return list.Count == 0 ? (IReadOnlyList<string>)Array.Empty<string>() : list.AsReadOnly();
        }

        private static IEnumerable<string>? ParseStringList(JToken? token) {
            if (token is JArray arr) {
                return arr.Select(t => (string?)t ?? "").Where(s => !string.IsNullOrWhiteSpace(s));
            }
            return null;
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("id", Id),
                new JProperty("label", Label),
                new JProperty("domain", Domain)
            );
            if (!string.IsNullOrEmpty(Key) && !string.Equals(Key, Id, StringComparison.Ordinal)) {
                json.Add(new JProperty("key", Key));
            }
            if (!string.IsNullOrEmpty(Filter)) {
                json.Add(new JProperty("filter", Filter));
            }
            if (!string.IsNullOrEmpty(Fallback)) {
                json.Add(new JProperty("fallback", Fallback));
            }
            if (!string.IsNullOrEmpty(DependsOn)) {
                json.Add(new JProperty("dependsOn", DependsOn));
            }
            if (MinimumPrerequisiteCount != 0) {
                json.Add(new JProperty("minimumPrerequisiteCount", MinimumPrerequisiteCount));
            }
            if (!string.IsNullOrEmpty(SlotGroup)) {
                json.Add(new JProperty("slotGroup", SlotGroup));
            }
            if (ExcludeValues.Count > 0) {
                json.Add(new JProperty("exclude_values", new JArray(ExcludeValues)));
            }
            if (DistinctFrom.Count > 0) {
                json.Add(new JProperty("distinct_from", new JArray(DistinctFrom)));
            }
            if (When != null) {
                json.Add(new JProperty("when", When.ToJson()));
            }
            if (UniqueScope != ChoiceUniqueScope.None) {
                json.Add(new JProperty("unique_scope", UniqueScope.ToString().ToLowerInvariant()));
            }
            if (Options.Count > 0) {
                json.Add(new JProperty("options", new JArray(Options)));
            }
            return json;
        }
    }
}
