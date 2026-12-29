using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;

namespace PlayMore35.Subsystems {
    /// <summary>
    /// A named mechanical aspect of a <see cref="SubsystemElement"/> that can be declaratively projected
    /// onto a character by an active <see cref="Effect"/> with an <see cref="EffectProjection"/>.
    /// </summary>
    public sealed class SubsystemElementAspect : IJsonable {
        public List<Effect> Effects { get; } = new List<Effect>();
        public List<string> ClassSkills { get; } = new List<string>();
        public List<FlagDefinition> Flags { get; } = new List<FlagDefinition>();
        public List<SubsystemSlotGrant> Slots { get; } = new List<SubsystemSlotGrant>();
        public List<ChoiceDescriptor> Choices { get; } = new List<ChoiceDescriptor>();

        public SubsystemElementAspect() { }

        public SubsystemElementAspect(JObject json) {
            if (json == null) return;
            ReadJsonArray(json, "effects", Effects, x => new Effect(x));
            ClassSkills.ReadJson("class skills", json);
            ReadJsonArray(json, "flags", Flags, x => new FlagDefinition(x));
            ReadJsonArray(json, "slots", Slots, x => new SubsystemSlotGrant(x));
            ReadJsonArray(json, "choices", Choices, x => new ChoiceDescriptor(x));
        }

        private static void ReadJsonArray<T>(JObject json, string key, List<T> target, Func<JObject, T> factory) {
            if (json.GetValue(key, StringComparison.OrdinalIgnoreCase) is JArray arr) {
                target.AddRange(arr.OfType<JObject>().Select(factory));
            }
        }

        public JToken ToJson() {
            var json = new JObject();
            json.AddList("effects", Effects);
            json.AddList("class skills", ClassSkills);
            json.AddList("flags", Flags);
            json.AddList("slots", Slots);
            json.AddList("choices", Choices);
            return json;
        }
    }
}
