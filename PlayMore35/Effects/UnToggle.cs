using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    class UnToggle : IToggle {
        private readonly IToggle basis;

        public JToken ToJson() {
            return new JObject(new JProperty("not", basis.ToJson()));
        }

        public UnToggle(IToggle basis) {
            this.basis = basis ?? AlwaysOn.Instance;
        }

        public UnToggle(JToken json) : this(Toggle.FromJson(json) ?? AlwaysOn.Instance) {
        }

        public bool On(EffectPool pool, Items.Equipped items) {
            return !basis.On(pool, items);
        }

        public IToggle ApplyChoices(string[] choices) {
            return new UnToggle(basis.ApplyChoices(choices));
        }

        public IToggle ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            return new UnToggle(basis.ApplyBindings(bindings, originScope));
        }
    }
}
