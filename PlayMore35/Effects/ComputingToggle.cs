using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public class ComputingToggle : IToggle {
        private readonly StatisticMatcher matcher;

        public ComputingToggle(string target) {
            matcher = new StatisticMatcher(target ?? "");
        }

        private ComputingToggle(StatisticMatcher matcher) {
            this.matcher = matcher;
        }

        public JToken ToJson() {
            return new JObject(new JProperty("computing", matcher.ToJson()));
        }

        public bool On(EffectPool pool, Items.Equipped items) {
            return pool != null && pool.IsComputing(matcher);
        }

        public IToggle ApplyChoices(string[] choices) {
            return new ComputingToggle((StatisticMatcher)matcher.ApplyChoices(choices));
        }

        public IToggle ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            return new ComputingToggle((StatisticMatcher)matcher.ApplyBindings(bindings, originScope));
        }
    }
}
