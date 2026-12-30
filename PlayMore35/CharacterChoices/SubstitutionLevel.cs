using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Prerequisites;

namespace PlayMore35.CharacterChoices {
    /// <summary>
    /// Per-level override definition inside a SubstitutionLevelSet (Stage 2).
    /// Overrides Hit Die, skill points, class skills, and features for a single class level
    /// without altering BAB or base saves.
    /// </summary>
    public sealed class SubstitutionLevelEntry : IJsonable {
        public int Level { get; }
        public int? HitDie { get; }
        public int? SkillPoints { get; }
        public IReadOnlyList<string> AddClassSkills { get; }
        public IReadOnlyList<string> RemoveClassSkills { get; }
        public IReadOnlyList<string> RemoveFeatures { get; }
        public IReadOnlyList<ClassFeature> AddFeatures { get; }

        public SubstitutionLevelEntry(
            int level,
            int? hitDie = null,
            int? skillPoints = null,
            IEnumerable<string>? addClassSkills = null,
            IEnumerable<string>? removeClassSkills = null,
            IEnumerable<string>? removeFeatures = null,
            IEnumerable<ClassFeature>? addFeatures = null) {
            if (level < 1) {
                throw new ArgumentOutOfRangeException(nameof(level), "Substitution level must be at least 1.");
            }
            Level = level;
            HitDie = hitDie;
            SkillPoints = skillPoints;
            AddClassSkills = (addClassSkills ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList()
                .AsReadOnly();
            RemoveClassSkills = (removeClassSkills ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList()
                .AsReadOnly();
            RemoveFeatures = (removeFeatures ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList()
                .AsReadOnly();
            AddFeatures = (addFeatures ?? Array.Empty<ClassFeature>())
                .Where(f => f != null)
                .ToList()
                .AsReadOnly();
        }

        public SubstitutionLevelEntry(JObject json)
            : this(
                level: (int)json["level"]!,
                hitDie: (int?)json["hit_die"],
                skillPoints: (int?)json["skill_points"],
                addClassSkills: json["add_class_skills"]?.Select(x => (string?)x ?? ""),
                removeClassSkills: json["remove_class_skills"]?.Select(x => (string?)x ?? ""),
                removeFeatures: json["remove_features"]?.Select(x => (string?)x ?? ""),
                addFeatures: json["add_features"] is JArray addArr
                    ? addArr.OfType<JObject>().Select(o => new ClassFeature(o))
                    : null) {
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("level", Level)
            );
            if (HitDie.HasValue) {
                json["hit_die"] = HitDie.Value;
            }
            if (SkillPoints.HasValue) {
                json["skill_points"] = SkillPoints.Value;
            }
            if (AddClassSkills.Count > 0) {
                json["add_class_skills"] = new JArray(AddClassSkills);
            }
            if (RemoveClassSkills.Count > 0) {
                json["remove_class_skills"] = new JArray(RemoveClassSkills);
            }
            if (RemoveFeatures.Count > 0) {
                json["remove_features"] = new JArray(RemoveFeatures);
            }
            if (AddFeatures.Count > 0) {
                json["add_features"] = new JArray(AddFeatures.Select(f => f.ToJson()));
            }
            return json;
        }
    }

    /// <summary>
    /// Substitution level set targeting qualifying levels of a non-variant base class (Stage 2).
    /// </summary>
    public sealed class SubstitutionLevelSet : IJsonable {
        public string Id { get; }
        public string Name { get; }
        public string BaseClass { get; }
        public PrerequisiteSet Prerequisites { get; }
        public string Description { get; }
        public IReadOnlyDictionary<int, SubstitutionLevelEntry> Levels { get; }

        public SubstitutionLevelSet(
            string id,
            string name,
            string baseClass,
            PrerequisiteSet? prerequisites = null,
            string? description = null,
            IEnumerable<SubstitutionLevelEntry>? levels = null) {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = string.IsNullOrWhiteSpace(name) ? id : name;
            BaseClass = baseClass ?? throw new ArgumentNullException(nameof(baseClass));
            Prerequisites = prerequisites ?? PrerequisiteSet.None;
            Description = description ?? "";

            var levelMap = new Dictionary<int, SubstitutionLevelEntry>();
            if (levels != null) {
                foreach (var entry in levels) {
                    if (entry != null) {
                        levelMap[entry.Level] = entry;
                    }
                }
            }
            Levels = new ReadOnlyDictionary<int, SubstitutionLevelEntry>(levelMap);
        }

        public SubstitutionLevelSet(JObject json)
            : this(
                id: (string)json["id"]!,
                name: (string?)json["name"] ?? "",
                baseClass: (string)json["base_class"]!,
                prerequisites: PrerequisiteSet.FromJson(json["prerequisites"]),
                description: (string?)json["description"],
                levels: ParseLevels(json["levels"] as JArray)) {
        }

        public bool TryGetLevel(int classLevel, [NotNullWhen(true)] out SubstitutionLevelEntry? entry) =>
            Levels.TryGetValue(classLevel, out entry);

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("id", Id),
                new JProperty("name", Name),
                new JProperty("base_class", BaseClass)
            );
            if (!Prerequisites.IsEmpty) {
                json["prerequisites"] = Prerequisites.ToJson();
            }
            if (!string.IsNullOrWhiteSpace(Description)) {
                json["description"] = Description;
            }
            if (Levels.Count > 0) {
                json["levels"] = new JArray(Levels.Values.OrderBy(e => e.Level).Select(e => e.ToJson()));
            }
            return json;
        }

        private static IEnumerable<SubstitutionLevelEntry>? ParseLevels(JArray? arr) {
            if (arr == null) {
                return null;
            }
            return arr.OfType<JObject>().Select(o => new SubstitutionLevelEntry(o)).ToList();
        }
    }
}
