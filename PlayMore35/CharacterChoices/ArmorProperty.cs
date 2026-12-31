using PlayMore35.Effects;

using Newtonsoft.Json.Linq;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Items {
    public class ArmorProperty : IJsonable {
        public readonly string Name;

        public Effect? GlobalEffect = null;
        public Modifier? AcModifier = null;
        public Modifier? MaxDexModifier = null;
        public Modifier? AcpModifier = null; // ACP is negative, so a "reduction" here should be positive
        public Modifier? AsfModifier = null;

        public JToken ToJson() {
            JObject json = new JObject(new JProperty("name", Name));
            if (GlobalEffect != null) {
                json["effect"] = GlobalEffect.ToJson();
            }
            if (AcModifier != null) {
                json["AC modifier"] = AcModifier.ToJson();
            }
            if (MaxDexModifier != null) {
                json["max dex modifier"] = MaxDexModifier.ToJson();
            }
            if (AcpModifier != null) {
                json["armor check penalty modifier"] = AcpModifier.ToJson();
            }
            if (AsfModifier != null) {
                json["spell failure modifier"] = AsfModifier.ToJson();
            }
            return json;
        }

        public ArmorProperty(
            string name,
            Effect? globalEffect = null,
            Modifier? acModifier = null,
            Modifier? maxDexModifier = null,
            Modifier? acpModifier = null,
            Modifier? asfModifier = null) {
            Name = name ?? "";
            GlobalEffect = globalEffect;
            AcModifier = acModifier;
            MaxDexModifier = maxDexModifier;
            AcpModifier = acpModifier;
            AsfModifier = asfModifier;
        }

        public ArmorProperty(JObject json)
            : this(
                json.GetRequiredString("name"),
                json.GetOptionalObject("effect") is JObject effectObj ? new Effect(effectObj) : null,
                json.GetOptionalObject("AC modifier") is JObject acObj ? new Modifier(acObj) : null,
                json.GetOptionalObject("max dex modifier") is JObject maxDexObj ? new Modifier(maxDexObj) : null,
                json.GetOptionalObject("armor check penalty modifier") is JObject acpObj ? new Modifier(acpObj) : null,
                json.GetOptionalObject("spell failure modifier") is JObject asfObj ? new Modifier(asfObj) : null) {
        }
    }
}
