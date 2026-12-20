using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Items;

namespace PlayMore35.Effects {
    public class ChoiceToggle : IToggle {
        private readonly string expected;
        private readonly string? actual;

        public ChoiceToggle(string expected, string? actual = null) {
            this.expected = expected ?? "";
            this.actual = actual;
        }

        public JToken ToJson() {
            return new JObject(new JProperty("choice", expected));
        }

        public bool On(EffectPool pool, Equipped items) {
            return !string.IsNullOrEmpty(actual) &&
                   string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }

        public IToggle ApplyChoices(string[] choices) {
            if (string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase)) {
                return this;
            }
            string? match = choices?.FirstOrDefault(c =>
                !string.IsNullOrEmpty(c) &&
                string.Equals(c, expected, StringComparison.OrdinalIgnoreCase));
            return new ChoiceToggle(expected, match ?? (choices != null && choices.Length > 0 ? choices[0] : null));
        }
    }
}
