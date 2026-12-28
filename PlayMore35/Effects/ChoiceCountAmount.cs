using System;
using Newtonsoft.Json.Linq;

namespace PlayMore35.Effects {
    public class ChoiceCountAmount : IAmount {
        public string Name { get; }
        public string Option { get; }

        public ChoiceCountAmount(string name, string option) {
            Name = name ?? "";
            Option = option ?? "";
        }

        public ChoiceCountAmount(JObject json)
            : this(
                (string?)json?["name"] ?? "",
                (string?)json?["option"] ?? "") {
        }

        public int Get(EffectPool pool, Items.Equipped items) {
            if (pool == null || string.IsNullOrEmpty(Name) || string.IsNullOrEmpty(Option)) {
                return 0;
            }
            if (!pool.controllableChoices.TryGetValue(Name, out var choice)) {
                return 0;
            }
            int slotCount = Math.Max(0, choice.Count.Get(pool, items));
            return choice.CountSelection(Option, slotCount);
        }

        public JToken ToJson() {
            return new JObject(new JProperty("choice count", new JObject(
                new JProperty("name", Name),
                new JProperty("option", Option)
            )));
        }
    }
}
