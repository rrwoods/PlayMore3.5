using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public class FlagToggle : IToggle {
        private readonly string flag;

        public JToken ToJson() {
            return new JObject(new JProperty("flag", flag));
        }

        public FlagToggle(string flag) {
            this.flag = flag;
        }

        public bool On(EffectPool pool, Items.Equipped items) {
            return pool.HasFlag(flag, items);
        }

        public IToggle ApplyChoices(string[] choices) {
            return this;
        }

        public IToggle ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            if (bindings == null) return this;
            string expanded = bindings.ExpandTemplate(flag, originScope);
            return string.Equals(expanded, flag, System.StringComparison.Ordinal)
                ? this
                : new FlagToggle(expanded);
        }
    }
}
