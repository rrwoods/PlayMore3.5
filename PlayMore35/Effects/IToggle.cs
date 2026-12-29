using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public interface IToggle : IJsonable {
        bool On(EffectPool pool, Items.Equipped items);
        IToggle ApplyChoices(string[] choices);
        IToggle ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope);
    }

    public static class Toggle {
        public static IToggle? FromJson(JToken? json) {
            if (json == null) return null;
            if (json.ToString().Equals("always")) {
                return AlwaysOn.Instance;
            }
            if (json["all"] != null) {
                return new AllToggle((JArray)json["all"]!);
            }
            if (json["any"] != null) {
                return new AnyToggle((JArray)json["any"]!);
            }
            if (json["choice"] != null) {
                if (json["choice"] is JObject choiceObj) {
                    return new ChoiceToggle(choiceObj);
                }
                return new ChoiceToggle((string)json["choice"]!);
            }
            if (json["computing"] != null) {
                return new ComputingToggle((string)json["computing"]!);
            }
            if (json["proficient"] != null) {
                return new ArmorProficiencyToggle((string)json["proficient"]!);
            }
            if (json["conditional"] != null) {
                return new ConditionalToggle((JObject)json["conditional"]!);
            }
            if (json["flag"] != null) {
                return new FlagToggle((string)json["flag"]!);
            }
            if (json["not"] != null) {
                return new UnToggle(json["not"]!);
            }
            return null;
        }
    }

    public sealed class AlwaysOn : IToggle {
        public JToken ToJson() {
            return new JValue("always");
        }

        public bool On(EffectPool pool, Items.Equipped items) {
            return true;
        }

        public IToggle ApplyChoices(string[] choices) {
            return this;
        }

        public IToggle ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            return this;
        }

        public static IToggle Instance { get; } = new AlwaysOn();
    }
}
