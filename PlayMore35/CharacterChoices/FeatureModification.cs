using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Global;

namespace PlayMore35.CharacterChoices {
    /// <summary>
    /// Persisted assignment of an Alternative Class Feature (Stage 3) or Class Feature Variant (Stage 4)
    /// at a specific class progression slot, preserving iterative selection order.
    /// </summary>
    public sealed class FeatureModificationAssignment : IJsonable {
        public ProgressionSlotKey Slot { get; }
        public string ModificationId { get; }

        public FeatureModificationAssignment(ProgressionSlotKey slot, string modificationId) {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
            ModificationId = modificationId ?? throw new ArgumentNullException(nameof(modificationId));
        }

        public FeatureModificationAssignment(JObject json)
            : this(
                slot: new ProgressionSlotKey((JObject)json["slot"]!),
                modificationId: (string)json["id"]!) {
        }

        public JToken ToJson() {
            return new JObject(
                new JProperty("slot", Slot.ToJson()),
                new JProperty("id", ModificationId)
            );
        }
    }

    /// <summary>
    /// Unified catalog definition for Alternative Class Features (Stage 3, is_feature_variant = false)
    /// and Class Feature Variants (Stage 4, is_feature_variant = true).
    /// </summary>
    public sealed class FeatureModification : IJsonable {
        public string Id { get; }
        public string Name { get; }
        public bool IsFeatureVariant { get; }
        public IReadOnlyList<string> Classes { get; }
        public IReadOnlyList<int> Levels { get; }
        public string Prerequisites { get; }
        public string Description { get; }
        public IReadOnlyList<string> ReplacesFeatures { get; }
        public IReadOnlyList<ClassFeature> AddsFeatures { get; }

        public FeatureModification(
            string id,
            string name,
            bool isFeatureVariant = false,
            IEnumerable<string>? classes = null,
            IEnumerable<int>? levels = null,
            string? prerequisites = null,
            string? description = null,
            IEnumerable<string>? replacesFeatures = null,
            IEnumerable<ClassFeature>? addsFeatures = null) {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = string.IsNullOrWhiteSpace(name) ? id : name;
            IsFeatureVariant = isFeatureVariant;
            Classes = (classes ?? Array.Empty<string>())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .ToList()
                .AsReadOnly();
            Levels = (levels ?? Array.Empty<int>())
                .Where(l => l >= 1)
                .ToList()
                .AsReadOnly();
            Prerequisites = prerequisites ?? "";
            Description = description ?? "";
            ReplacesFeatures = (replacesFeatures ?? Array.Empty<string>())
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .ToList()
                .AsReadOnly();
            AddsFeatures = (addsFeatures ?? Array.Empty<ClassFeature>())
                .Where(f => f != null)
                .ToList()
                .AsReadOnly();
        }

        public FeatureModification(JObject json)
            : this(
                id: (string)json["id"]!,
                name: (string?)json["name"] ?? "",
                isFeatureVariant: (bool?)json["is_feature_variant"] ?? false,
                classes: json["classes"]?.Select(x => (string?)x ?? ""),
                levels: json["levels"]?.Select(x => (int)x),
                prerequisites: (string?)json["prerequisites"],
                description: (string?)json["description"],
                replacesFeatures: json["replaces_features"]?.Select(x => (string?)x ?? ""),
                addsFeatures: json["adds_features"] is JArray addArr
                    ? addArr.OfType<JObject>().Select(o => new ClassFeature(o))
                    : null) {
        }

        public bool MatchesClassAndLevel(string? baseClassName, int classLevel) {
            if (string.IsNullOrWhiteSpace(baseClassName) || classLevel < 1) {
                return false;
            }
            if (Classes.Count > 0 && !Classes.Any(c => string.Equals(c, baseClassName, StringComparison.OrdinalIgnoreCase))) {
                return false;
            }
            if (Levels.Count > 0 && !Levels.Contains(classLevel)) {
                return false;
            }
            return true;
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("id", Id),
                new JProperty("name", Name)
            );
            if (IsFeatureVariant) {
                json["is_feature_variant"] = true;
            }
            if (Classes.Count > 0) {
                json["classes"] = new JArray(Classes);
            }
            if (Levels.Count > 0) {
                json["levels"] = new JArray(Levels);
            }
            if (!string.IsNullOrWhiteSpace(Prerequisites)) {
                json["prerequisites"] = Prerequisites;
            }
            if (!string.IsNullOrWhiteSpace(Description)) {
                json["description"] = Description;
            }
            if (ReplacesFeatures.Count > 0) {
                json["replaces_features"] = new JArray(ReplacesFeatures);
            }
            if (AddsFeatures.Count > 0) {
                json["adds_features"] = new JArray(AddsFeatures.Select(f => f.ToJson()));
            }
            return json;
        }
    }
}
