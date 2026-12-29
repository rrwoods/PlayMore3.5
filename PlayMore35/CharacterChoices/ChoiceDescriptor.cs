using Newtonsoft.Json.Linq;
using PlayMore35.Effects;

namespace PlayMore35.CharacterChoices {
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

        public ChoiceDescriptor(string id, string label, string domain, string? filter = null, string? fallback = null, string? dependsOn = null, int minimumPrerequisiteCount = 0, string? slotGroup = null, string? key = null) {
            Id = id ?? "";
            Key = !string.IsNullOrWhiteSpace(key) ? key! : Id;
            Label = label ?? "";
            Domain = domain ?? "";
            Filter = filter ?? "";
            Fallback = fallback ?? "";
            DependsOn = dependsOn ?? "";
            MinimumPrerequisiteCount = minimumPrerequisiteCount;
            SlotGroup = slotGroup;
        }

        public ChoiceDescriptor(JObject json)
            : this((string?)json?["id"] ?? "", (string?)json?["label"] ?? "", (string?)json?["domain"] ?? "", (string?)json?["filter"], (string?)json?["fallback"], (string?)json?["dependsOn"], (int?)json?["minimumPrerequisiteCount"] ?? 0, (string?)json?["slotGroup"], (string?)json?["key"]) {
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("id", Id),
                new JProperty("label", Label),
                new JProperty("domain", Domain)
            );
            if (!string.IsNullOrEmpty(Key) && !string.Equals(Key, Id, System.StringComparison.Ordinal)) {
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
            return json;
        }
    }
}
