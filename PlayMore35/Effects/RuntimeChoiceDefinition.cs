using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace PlayMore35.Effects {
    public class RuntimeChoiceDefinition : IJsonable {
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public string Description { get; set; } = "";
        public IToggle Show { get; set; } = AlwaysOn.Instance;
        public IAmount Count { get; set; } = new FixedAmount(1);
        public bool AllowDuplicates { get; set; }
        public List<string> Options { get; } = new List<string>();

        public RuntimeChoiceDefinition(
            string name = "",
            string category = "",
            string description = "",
            IToggle? show = null,
            IAmount? count = null,
            bool allowDuplicates = false,
            IEnumerable<string>? options = null) {
            Name = name ?? "";
            Category = category ?? "";
            Description = description ?? "";
            Show = show ?? AlwaysOn.Instance;
            Count = count ?? new FixedAmount(1);
            AllowDuplicates = allowDuplicates;
            if (options != null) {
                Options.AddRange(options.Where(o => !string.IsNullOrWhiteSpace(o)));
            }
        }

        public RuntimeChoiceDefinition(JObject json)
            : this(
                (string?)json?["name"] ?? "",
                (string?)json?["category"] ?? "",
                (string?)json?["description"] ?? "",
                json?["show"] != null ? Toggle.FromJson(json["show"]!) : AlwaysOn.Instance,
                json?["count"] != null ? Amount.FromJson(json["count"]!) : new FixedAmount(1),
                (bool?)json?["allow_duplicates"] ?? false,
                json?["options"]?.Select(x => (string?)x ?? "")) {
        }

        public virtual JToken ToJson() {
            var json = new JObject(
                new JProperty("name", Name),
                new JProperty("category", Category),
                new JProperty("description", Description),
                new JProperty("options", new JArray(Options))
            );
            if (Show != AlwaysOn.Instance) {
                json.Add(new JProperty("show", Show.ToJson()));
            }
            json.Add(new JProperty("count", Count.ToJson()));
            if (AllowDuplicates) {
                json.Add(new JProperty("allow_duplicates", true));
            }
            return json;
        }
    }
}
