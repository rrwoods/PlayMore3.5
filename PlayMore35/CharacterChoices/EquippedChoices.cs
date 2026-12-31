using System;
using System.Collections.Generic;
using System.Linq;

using Newtonsoft.Json.Linq;

namespace PlayMore35.CharacterChoices {
    public class EquippedChoices : IJsonable {
        public WeaponChoice? PrimaryHandWeapon = null;
        public WeaponChoice? OffHandWeapon = null;

        public ArmorChoice? DonnedArmor = null;
        public ArmorChoice? OffHandShield = null;

        public Dictionary<Items.Equipped.Slot, string> SlottedItems = new Dictionary<Items.Equipped.Slot, string>();
        public List<string> SlotlessItems = new List<string>();

        private void JsonProperty(JObject json, string key, IJsonable? value) {
            if (value != null) {
                json[key] = value.ToJson();
            }
        }

        public JToken ToJson() {
            JObject json = new JObject();
            JsonProperty(json, "primary", PrimaryHandWeapon);
            JsonProperty(json, "offhand", OffHandWeapon);
            JsonProperty(json, "armor", DonnedArmor);
            JsonProperty(json, "shield", OffHandShield);
            json["slots"] = new JObject(SlottedItems.Select(x => new JProperty(x.Key.ToString(), x.Value)));
            json["slotless"] = new JArray(SlotlessItems);
            return json;
        }

        public EquippedChoices(JObject json) {
            if (json.GetOptionalObject("primary") is JObject primaryObj) {
                PrimaryHandWeapon = new WeaponChoice(primaryObj);
            }
            if (json.GetOptionalObject("offhand") is JObject offhandObj) {
                OffHandWeapon = new WeaponChoice(offhandObj);
            }
            if (json.GetOptionalObject("armor") is JObject armorObj) {
                DonnedArmor = new ArmorChoice(armorObj);
            }
            if (json.GetOptionalObject("shield") is JObject shieldObj) {
                OffHandShield = new ArmorChoice(shieldObj) { IsShield = true };
            }

            SlottedItems = json.GetRequiredObject("slots").Properties().ToDictionary(
                x => (Items.Equipped.Slot)Enum.Parse(typeof(Items.Equipped.Slot), x.Name, false),
                x => x.Value.GetRequiredStringValue("slots")
            );
            SlotlessItems = json.GetRequiredArray("slotless").Select(x => x.GetRequiredStringValue("slotless")).ToList();
        }

        public EquippedChoices() { }

        public EquippedChoices Clone() {
            return new EquippedChoices {
                PrimaryHandWeapon = PrimaryHandWeapon?.Clone(),
                OffHandWeapon = OffHandWeapon?.Clone(),
                DonnedArmor = DonnedArmor?.Clone(),
                OffHandShield = OffHandShield?.Clone(),
                SlottedItems = SlottedItems != null ? new Dictionary<Items.Equipped.Slot, string>(SlottedItems) : new Dictionary<Items.Equipped.Slot, string>(),
                SlotlessItems = SlotlessItems != null ? new List<string>(SlotlessItems) : new List<string>()
            };
        }
    }
}
