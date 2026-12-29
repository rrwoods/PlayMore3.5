using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Global;

namespace PlayMore35.Subsystems {
    public class SubsystemSlot : IJsonable, IEquatable<SubsystemSlot> {
        public string Element { get; set; } = "";
        public string State { get; set; } = "";
        public string Source { get; set; } = "";
        public ProgressionSlotKey? GrantSlot { get; set; } = null;
        public int? Level { get; set; } = null;
        public int MinimumPrerequisiteCount { get; set; } = 0;
        public bool IsFeatBound => GrantSlot != null && GrantSlot.Kind != SlotKind.Class;
        public bool IsGrantedByEquippedItem => GrantSlot?.Kind == SlotKind.Item;

        public SubsystemSlot() { }

        public SubsystemSlot(string? element, string? state, string? source = null, ProgressionSlotKey? grantSlot = null, int? level = null, int minimumPrerequisiteCount = 0) {
            Element = element ?? "";
            State = state ?? "";
            Source = source ?? "";
            GrantSlot = grantSlot;
            Level = level;
            MinimumPrerequisiteCount = minimumPrerequisiteCount;
        }

        public SubsystemSlot(JObject? json) {
            if (json == null) return;
            Element = (string?)(json["element"] ?? "") ?? "";
            State = (string?)(json["state"] ?? "") ?? "";
            Source = (string?)(json["source"] ?? "") ?? "";
            if (json["slot"] is JObject slotObj) {
                GrantSlot = new ProgressionSlotKey(slotObj);
            }
            if (json["level"] != null && json["level"]!.Type != JTokenType.Null) {
                Level = (int)json["level"]!;
            }
            MinimumPrerequisiteCount = (int?)json["minimum_prerequisite_count"] ?? 0;
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("element", Element),
                new JProperty("state", State),
                new JProperty("source", Source)
            );
            if (GrantSlot != null) {
                json["slot"] = GrantSlot.ToJson();
            }
            if (Level.HasValue) {
                json["level"] = Level.Value;
            }
            if (MinimumPrerequisiteCount != 0) {
                json["minimum_prerequisite_count"] = MinimumPrerequisiteCount;
            }
            return json;
        }

        public bool Equals(SubsystemSlot? other) {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return string.Equals(Element, other.Element, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(State, other.State, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(Source, other.Source, StringComparison.OrdinalIgnoreCase) &&
                   Equals(GrantSlot, other.GrantSlot) &&
                   Level == other.Level &&
                   MinimumPrerequisiteCount == other.MinimumPrerequisiteCount;
        }

        public override bool Equals(object? obj) {
            return Equals(obj as SubsystemSlot);
        }

        public override int GetHashCode() {
            unchecked {
                int hash = (Element != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Element) : 0);
                hash = (hash * 397) ^ (State != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(State) : 0);
                hash = (hash * 397) ^ (Source != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Source) : 0);
                hash = (hash * 397) ^ (GrantSlot != null ? GrantSlot.GetHashCode() : 0);
                hash = (hash * 397) ^ Level.GetHashCode();
                hash = (hash * 397) ^ MinimumPrerequisiteCount;
                return hash;
            }
        }
    }

    public class SubsystemTarget {
        public string? SlotGroup { get; set; }
        public int? SlotIndex { get; set; }
        public string? Element { get; set; }
        public string? Source { get; set; }
        public List<int>? SelectedIndices { get; set; }
        public int? Level { get; set; }

        public SubsystemTarget(string? slotGroup = null, int? slotIndex = null, string? element = null, string? source = null, List<int>? selectedIndices = null, int? level = null) {
            SlotGroup = slotGroup;
            SlotIndex = slotIndex;
            Element = element;
            Source = source;
            SelectedIndices = selectedIndices;
            Level = level;
        }
    }

    public class SubsystemSlotGrant : IJsonable, IEquatable<SubsystemSlotGrant> {
        public string Subsystem { get; set; } = "";
        public string SlotGroup { get; set; } = "";
        public string Element { get; set; } = "";
        public string Source { get; set; } = "";

        public SubsystemSlotGrant(string? subsystem, string? slotGroup, string? element, string? source) {
            Subsystem = subsystem ?? "";
            SlotGroup = slotGroup ?? "";
            Element = element ?? "";
            Source = source ?? "";
        }

        public SubsystemSlotGrant(JObject? json) {
            if (json == null) return;
            Subsystem = (string?)(json["subsystem"] ?? "") ?? "";
            SlotGroup = (string?)(json["slot_group"] ?? "") ?? "";
            Element = (string?)(json["element"] ?? "") ?? "";
            Source = (string?)(json["source"] ?? "") ?? "";
        }

        public JToken ToJson() {
            return new JObject(
                new JProperty("subsystem", Subsystem),
                new JProperty("slot_group", SlotGroup),
                new JProperty("element", Element),
                new JProperty("source", Source)
            );
        }

        public SubsystemSlotGrant ApplyChoices(string[] choices) {
            return new SubsystemSlotGrant(
                PlayMore35.Effects.Effect.ExpandChoices(Subsystem, choices),
                PlayMore35.Effects.Effect.ExpandChoices(SlotGroup, choices),
                PlayMore35.Effects.Effect.ExpandChoices(Element, choices),
                PlayMore35.Effects.Effect.ExpandChoices(Source, choices)
            );
        }

        public SubsystemSlotGrant ApplyBindings(ChoiceBindingIndex bindings, ChoiceBindingScope? originScope) {
            if (bindings == null) return this;
            return new SubsystemSlotGrant(
                bindings.ExpandTemplate(Subsystem, originScope),
                bindings.ExpandTemplate(SlotGroup, originScope),
                bindings.ExpandTemplate(Element, originScope),
                bindings.ExpandTemplate(Source, originScope)
            );
        }

        public bool Equals(SubsystemSlotGrant? other) {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return string.Equals(Subsystem, other.Subsystem, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(SlotGroup, other.SlotGroup, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(Element, other.Element, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(Source, other.Source, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object? obj) => Equals(obj as SubsystemSlotGrant);

        public override int GetHashCode() {
            unchecked {
                int hash = Subsystem != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Subsystem) : 0;
                hash = (hash * 397) ^ (SlotGroup != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(SlotGroup) : 0);
                hash = (hash * 397) ^ (Element != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Element) : 0);
                hash = (hash * 397) ^ (Source != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Source) : 0);
                return hash;
            }
        }
    }

    /// <summary>
    /// Content-agnostic descriptor for a class-granted subsystem progression strip at a specific character level.
    /// </summary>
    public class SubsystemProgressionSlotDescriptor {
        public string SubsystemId { get; }
        public string SlotGroup { get; }
        public string Label { get; }
        public string Source { get; }
        public string ElementType { get; }
        public string? Filter { get; }
        public ProgressionSlotKey GrantKey { get; }
        public int SlotCount { get; }
        public bool CanSwap { get; }
        public IReadOnlyList<string> SelectedElements { get; }
        public string SwappedOutElement { get; }
        public string SwappedInElement { get; }

        public SubsystemProgressionSlotDescriptor(
            string subsystemId,
            string slotGroup,
            string label,
            string source,
            string elementType,
            string? filter,
            ProgressionSlotKey grantKey,
            int slotCount,
            bool canSwap,
            IReadOnlyList<string> selectedElements,
            string swappedOutElement = "",
            string swappedInElement = "") {
            SubsystemId = subsystemId ?? "";
            SlotGroup = slotGroup ?? "";
            Label = label ?? "";
            Source = source ?? "";
            ElementType = elementType ?? "";
            Filter = filter;
            GrantKey = grantKey ?? throw new ArgumentNullException(nameof(grantKey));
            SlotCount = Math.Max(0, slotCount);
            CanSwap = canSwap;
            SelectedElements = selectedElements ?? Array.Empty<string>();
            SwappedOutElement = swappedOutElement ?? "";
            SwappedInElement = swappedInElement ?? "";
        }
    }
}
