using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Effects;
using PlayMore35.Subsystems;

namespace PlayMore35.CharacterChoices {
    /// <summary>
    /// A named, level-indexed capability granted by a character class.
    /// </summary>
    public class ClassFeature : IJsonable {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public List<Effect> Effects { get; } = new List<Effect>();
        public List<FlagDefinition> Flags { get; } = new List<FlagDefinition>();
        public List<RuntimeChoiceDefinition> RuntimeChoices { get; } = new List<RuntimeChoiceDefinition>();
        public List<ChoiceDescriptor> Choices { get; } = new List<ChoiceDescriptor>();
        public bool BonusFeat { get; }
        public List<string> Subsystems { get; } = new List<string>();
        public List<SubsystemSlotGrant> Slots { get; } = new List<SubsystemSlotGrant>();

        public ClassFeature(
            string name = "",
            string? id = null,
            string? description = null,
            IEnumerable<Effect>? effects = null,
            IEnumerable<FlagDefinition>? flags = null,
            IEnumerable<ChoiceDescriptor>? choices = null,
            bool bonusFeat = false,
            IEnumerable<string>? subsystems = null,
            IEnumerable<SubsystemSlotGrant>? slots = null,
            IEnumerable<RuntimeChoiceDefinition>? runtimeChoices = null) {
            Name = name ?? "";
            Id = string.IsNullOrWhiteSpace(id) ? Name : id!;
            Description = description ?? "";
            BonusFeat = bonusFeat;
            if (effects != null) Effects.AddRange(effects.Where(e => e != null));
            if (flags != null) Flags.AddRange(flags.Where(f => f != null));
            if (runtimeChoices != null) RuntimeChoices.AddRange(runtimeChoices.Where(rc => rc != null));
            if (choices != null) Choices.AddRange(choices.Where(c => c != null));
            if (subsystems != null) Subsystems.AddRange(subsystems.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (slots != null) Slots.AddRange(slots.Where(s => s != null));
        }

        public ClassFeature(JObject json)
            : this(
                name: (string?)json?["name"] ?? "",
                id: (string?)json?["id"],
                description: (string?)json?["description"],
                effects: json?["effects"]?.OfType<JObject>().Select(x => new Effect(x)),
                flags: json?["flags"]?.OfType<JObject>().Select(x => new FlagDefinition(x)),
                choices: json?["choices"]?.OfType<JObject>().Select(x => new ChoiceDescriptor(x)),
                bonusFeat: (bool?)json?["bonus feat"] ?? false,
                subsystems: json?["subsystems"]?.Select(x => (string?)x ?? "").Where(s => !string.IsNullOrWhiteSpace(s)),
                slots: json?["slots"]?.OfType<JObject>().Select(x => new SubsystemSlotGrant(x)),
                runtimeChoices: json?["runtime choices"]?.OfType<JObject>().Select(x => new RuntimeChoiceDefinition(x))) {
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("name", Name)
            );
            if (!string.Equals(Id, Name, StringComparison.Ordinal)) {
                json["id"] = Id;
            }
            if (!string.IsNullOrWhiteSpace(Description)) {
                json["description"] = Description;
            }
            if (Effects.Any()) {
                json["effects"] = new JArray(Effects.Select(e => e.ToJson()));
            }
            if (Flags.Any()) {
                json["flags"] = new JArray(Flags.Select(f => f.ToJson()));
            }
            if (RuntimeChoices.Any()) {
                json["runtime choices"] = new JArray(RuntimeChoices.Select(rc => rc.ToJson()));
            }
            if (Choices.Any()) {
                json["choices"] = new JArray(Choices.Select(c => c.ToJson()));
            }
            if (BonusFeat) {
                json["bonus feat"] = true;
            }
            if (Subsystems.Any()) {
                json["subsystems"] = new JArray(Subsystems);
            }
            if (Slots.Any()) {
                json["slots"] = new JArray(Slots.Select(s => s.ToJson()));
            }
            return json;
        }
    }
}
