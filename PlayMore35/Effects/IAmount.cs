using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;

namespace PlayMore35.Effects {
    public interface IAmount : IJsonable {
        int Get(EffectPool pool, Items.Equipped items);
    }

    public static class Amount {
        public static IAmount? FromJson(JToken? json) {
            if (json == null) return null;
            if (json["choice binding count"] != null) {
                return new ChoiceBindingCountAmount((JObject)json["choice binding count"]!);
            }
            if (json["choice count"] != null) {
                return new ChoiceCountAmount((JObject)json["choice count"]!);
            }
            if (json["controllable"] != null) {
                return new ControllableAmount((string)json["controllable"]!);
            }
            if (json["fixed"] != null) {
                return new FixedAmount((int)json["fixed"]!);
            }
            if (json["item value"] != null) {
                return new ItemAmount((string)json["item value"]!);
            }
            if (json["largest"] != null) {
                return new LargestAmount((JArray)json["largest"]!);
            }
            if (json["lookup"] != null) {
                return new LookupAmount((JObject)json["lookup"]!);
            }
            if (json["multiply"] != null) {
                return new MultiplyAmount((JObject)json["multiply"]!);
            }
            if (json["smallest"] != null) {
                return new SmallestAmount((JArray)json["smallest"]!);
            }
            if (json["stat value"] != null) {
                return new VariableAmount((string)json["stat value"]!);
            }
            return null;
        }

        public static IAmount BindScope(IAmount amount, ChoiceBindingScope? originScope) {
            if (amount is ChoiceBindingCountAmount bindingCount) {
                return bindingCount.BindScope(originScope);
            }
            if (amount is MultiplyAmount multiply) {
                return multiply.BindScope(originScope);
            }
            if (amount is LargestAmount largest) {
                return largest.BindScope(originScope);
            }
            if (amount is SmallestAmount smallest) {
                return smallest.BindScope(originScope);
            }
            if (amount is LookupAmount lookup) {
                return lookup.BindScope(originScope);
            }
            return amount;
        }
    }
}
