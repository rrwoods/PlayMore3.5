using System;
using System.Collections.Generic;
using System.Linq;

using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;

namespace PlayMore35.Items {
    public class Item : IJsonable {
        public ItemSlotKind ItemSlot;
        public Effect ItemEffect;
        public string Description;
        public decimal Weight;

        public List<Statistic> NewStats = new List<Statistic>();
        public List<FlagDefinition> NewFlags = new List<FlagDefinition>();

        public JToken ToJson() {
            JObject json = new JObject(
                new JProperty("slot", ItemSlot),
                new JProperty("effect", ItemEffect.ToJson()),
                new JProperty("description", Description),
                new JProperty("weight", Weight)
            );
            json.AddList("stats", NewStats);
            json.AddList("flags", NewFlags);
            return json;
        }

        public Item(
            ItemSlotKind itemSlot,
            Effect itemEffect,
            string description,
            decimal weight = 0m,
            IEnumerable<Statistic>? newStats = null,
            IEnumerable<FlagDefinition>? newFlags = null) {
            ItemSlot = itemSlot;
            ItemEffect = itemEffect ?? throw new ArgumentNullException(nameof(itemEffect));
            Description = description ?? throw new ArgumentNullException(nameof(description));
            Weight = weight;
            if (newStats != null) {
                NewStats.AddRange(newStats);
            }
            if (newFlags != null) {
                NewFlags.AddRange(newFlags);
            }
        }

        public Item(JObject json)
            : this(
                (ItemSlotKind)Enum.Parse(typeof(ItemSlotKind), json.GetRequiredString("slot"), false),
                new Effect(json.GetRequiredObject("effect")),
                json.GetRequiredString("description"),
                (decimal)json["weight"]!,
                json.GetOptionalArray("stats")?.Select(x => new Statistic((JObject)x)),
                json.GetOptionalArray("flags")?.Select(x => new FlagDefinition((JObject)x))) {
        }
    }
}
