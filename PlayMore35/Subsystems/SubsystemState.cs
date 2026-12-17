using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Global;

namespace PlayMore35.Subsystems {
    public class SubsystemSwap : IJsonable, IEquatable<SubsystemSwap> {
        public string SlotGroup { get; }
        public string Source { get; }
        public int ClassLevel { get; }
        public string OldElement { get; }
        public string NewElement { get; }

        public SubsystemSwap(string slotGroup, string source, int classLevel, string oldElement, string newElement) {
            SlotGroup = slotGroup ?? "";
            Source = source ?? "";
            ClassLevel = classLevel;
            OldElement = oldElement ?? "";
            NewElement = newElement ?? "";
        }

        public SubsystemSwap(JObject? json)
            : this(
                (string?)(json?["slot_group"] ?? "") ?? "",
                (string?)(json?["source"] ?? "") ?? "",
                (int?)(json?["class_level"]) ?? 0,
                (string?)(json?["old_element"] ?? "") ?? "",
                (string?)(json?["new_element"] ?? "") ?? "") {
        }

        public JToken ToJson() {
            return new JObject(
                new JProperty("slot_group", SlotGroup),
                new JProperty("source", Source),
                new JProperty("class_level", ClassLevel),
                new JProperty("old_element", OldElement),
                new JProperty("new_element", NewElement)
            );
        }

        public bool Equals(SubsystemSwap? other) {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return string.Equals(SlotGroup, other.SlotGroup, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(Source, other.Source, StringComparison.OrdinalIgnoreCase) &&
                   ClassLevel == other.ClassLevel &&
                   string.Equals(OldElement, other.OldElement, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(NewElement, other.NewElement, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object? obj) => Equals(obj as SubsystemSwap);

        public override int GetHashCode() {
            unchecked {
                int hash = StringComparer.OrdinalIgnoreCase.GetHashCode(SlotGroup);
                hash = (hash * 397) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(Source);
                hash = (hash * 397) ^ ClassLevel;
                hash = (hash * 397) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(OldElement);
                hash = (hash * 397) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(NewElement);
                return hash;
            }
        }
    }

    public class SubsystemState : IJsonable {
        public Dictionary<string, List<SubsystemSlot>> Slots { get; } =
            new Dictionary<string, List<SubsystemSlot>>(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, int> Pools { get; } =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public List<SubsystemSwap> Swaps { get; } = new List<SubsystemSwap>();

        internal List<SubsystemSlot> ActiveSlotOrder { get; } = new List<SubsystemSlot>();

        public SubsystemState() { }

        public SubsystemState(JObject json) {
            if (json == null) return;

            if (json["slots"] is JObject slotsObj) {
                foreach (var prop in slotsObj.Properties()) {
                    if (prop.Value is JArray slotArray) {
                        var list = new List<SubsystemSlot>();
                        foreach (var item in slotArray) {
                            if (item is JObject slotObj) {
                                var slot = new SubsystemSlot(slotObj);
                                list.Add(slot);
                                if (string.Equals(slot.State, "active", StringComparison.OrdinalIgnoreCase)) {
                                    ActiveSlotOrder.Add(slot);
                                }
                            }
                        }
                        Slots[prop.Name] = list;
                    }
                }
            }

            if (json["pools"] is JObject poolsObj) {
                foreach (var prop in poolsObj.Properties()) {
                    if (prop.Value != null && prop.Value.Type == JTokenType.Integer) {
                        Pools[prop.Name] = (int)prop.Value;
                    }
                }
            }

            if (json["swaps"] is JArray swapsArray) {
                foreach (var item in swapsArray) {
                    if (item is JObject swapObj) {
                        Swaps.Add(new SubsystemSwap(swapObj));
                    }
                }
            }
        }

        public JToken ToJson() {
            var slotsObj = new JObject();
            foreach (var kvp in Slots) {
                slotsObj[kvp.Key] = new JArray(kvp.Value.Select(s => s != null ? s.ToJson() : new SubsystemSlot().ToJson()));
            }

            var poolsObj = new JObject();
            foreach (var kvp in Pools) {
                poolsObj[kvp.Key] = kvp.Value;
            }

            var result = new JObject(
                new JProperty("slots", slotsObj),
                new JProperty("pools", poolsObj)
            );
            if (Swaps.Count > 0) {
                result["swaps"] = new JArray(Swaps.Select(s => s.ToJson()));
            }
            return result;
        }
    }
}
