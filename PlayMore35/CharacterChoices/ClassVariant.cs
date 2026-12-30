using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Effects;
using PlayMore35.Items;
using PlayMore35.Prerequisites;

namespace PlayMore35.CharacterChoices {
    /// <summary>
    /// Sparse delta/patch definition for a Class Variant targeting a canonical base class (Stage 1).
    /// </summary>
    public sealed class ClassVariant : IJsonable {
        public string Id { get; }
        public string Name { get; }
        public string BaseClass { get; }
        public PrerequisiteSet Prerequisites { get; }
        public string Description { get; }

        public int? HitDie { get; }
        public int? SkillPoints { get; }
        public CharacterClass.BonusProgression? BaseAttackBonus { get; }
        public CharacterClass.BonusProgression? BaseFortSave { get; }
        public CharacterClass.BonusProgression? BaseRefSave { get; }
        public CharacterClass.BonusProgression? BaseWillSave { get; }

        public IReadOnlyList<string> AddClassSkills { get; }
        public IReadOnlyList<string> RemoveClassSkills { get; }

        public IReadOnlyList<AttackMatcher>? WeaponProficiencies { get; }
        public IReadOnlyList<Armor.WeightCategory>? ArmorProficiencies { get; }
        public IReadOnlyList<bool>? ShieldProficiencies { get; }
        public IReadOnlyList<string>? ExoticShieldProficiencies { get; }

        public IReadOnlyDictionary<int, IReadOnlyList<string>> RemoveFeaturesByLevel { get; }
        public IReadOnlyDictionary<int, IReadOnlyList<ClassFeature>> AddFeaturesByLevel { get; }

        public ClassVariant(
            string id,
            string name,
            string baseClass,
            string? description = null,
            int? hitDie = null,
            int? skillPoints = null,
            CharacterClass.BonusProgression? baseAttackBonus = null,
            CharacterClass.BonusProgression? baseFortSave = null,
            CharacterClass.BonusProgression? baseRefSave = null,
            CharacterClass.BonusProgression? baseWillSave = null,
            IEnumerable<string>? addClassSkills = null,
            IEnumerable<string>? removeClassSkills = null,
            IEnumerable<AttackMatcher>? weaponProficiencies = null,
            IEnumerable<Armor.WeightCategory>? armorProficiencies = null,
            IEnumerable<bool>? shieldProficiencies = null,
            IEnumerable<string>? exoticShieldProficiencies = null,
            IDictionary<int, IEnumerable<string>>? removeFeaturesByLevel = null,
            IDictionary<int, IEnumerable<ClassFeature>>? addFeaturesByLevel = null,
            PrerequisiteSet? prerequisites = null) {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = string.IsNullOrWhiteSpace(name) ? id : name;
            BaseClass = baseClass ?? throw new ArgumentNullException(nameof(baseClass));
            Prerequisites = prerequisites ?? PrerequisiteSet.None;
            Description = description ?? "";

            HitDie = hitDie;
            SkillPoints = skillPoints;
            BaseAttackBonus = baseAttackBonus;
            BaseFortSave = baseFortSave;
            BaseRefSave = baseRefSave;
            BaseWillSave = baseWillSave;

            AddClassSkills = (addClassSkills ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList()
                .AsReadOnly();
            RemoveClassSkills = (removeClassSkills ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList()
                .AsReadOnly();

            WeaponProficiencies = weaponProficiencies?.Where(w => w != null).ToList().AsReadOnly();
            ArmorProficiencies = armorProficiencies?.ToList().AsReadOnly();
            ShieldProficiencies = shieldProficiencies?.ToList().AsReadOnly();
            ExoticShieldProficiencies = exoticShieldProficiencies?
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList()
                .AsReadOnly();

            var remMap = new Dictionary<int, IReadOnlyList<string>>();
            if (removeFeaturesByLevel != null) {
                foreach (var kvp in removeFeaturesByLevel) {
                    var list = (kvp.Value ?? Array.Empty<string>())
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .ToList()
                        .AsReadOnly();
                    if (list.Count > 0) {
                        remMap[kvp.Key] = list;
                    }
                }
            }
            RemoveFeaturesByLevel = new ReadOnlyDictionary<int, IReadOnlyList<string>>(remMap);

            var addMap = new Dictionary<int, IReadOnlyList<ClassFeature>>();
            if (addFeaturesByLevel != null) {
                foreach (var kvp in addFeaturesByLevel) {
                    var list = (kvp.Value ?? Array.Empty<ClassFeature>())
                        .Where(f => f != null)
                        .ToList()
                        .AsReadOnly();
                    if (list.Count > 0) {
                        addMap[kvp.Key] = list;
                    }
                }
            }
            AddFeaturesByLevel = new ReadOnlyDictionary<int, IReadOnlyList<ClassFeature>>(addMap);
        }

        public ClassVariant(JObject json)
            : this(
                id: (string)json["id"]!,
                name: (string?)json["name"] ?? "",
                baseClass: (string)json["base_class"]!,
                description: (string?)json["description"],
                hitDie: (int?)json["hit_die"],
                skillPoints: (int?)json["skill_points"],
                baseAttackBonus: ParseBonusProgression(json["base_attack_bonus"]),
                baseFortSave: ParseBonusProgression(json["base_fort_save"]),
                baseRefSave: ParseBonusProgression(json["base_ref_save"]),
                baseWillSave: ParseBonusProgression(json["base_will_save"]),
                addClassSkills: json["add_class_skills"]?.Select(x => (string?)x ?? ""),
                removeClassSkills: json["remove_class_skills"]?.Select(x => (string?)x ?? ""),
                weaponProficiencies: json["weapon_proficiencies"] is JArray wpArr
                    ? wpArr.Select(x => new AttackMatcher((JObject)x))
                    : null,
                armorProficiencies: json["armor_proficiencies"] is JArray apArr
                    ? apArr.Select(x => (Armor.WeightCategory)Enum.Parse(typeof(Armor.WeightCategory), (string)x!, false))
                    : null,
                shieldProficiencies: json["shield_proficiencies"] is JArray spArr
                    ? spArr.Select(x => string.Equals((string?)x, "tower", StringComparison.OrdinalIgnoreCase))
                    : null,
                exoticShieldProficiencies: json["exotic_shield_proficiencies"] is JArray espArr
                    ? espArr.Select(x => (string?)x ?? "")
                    : null,
                removeFeaturesByLevel: ParseRemoveFeatures(json["remove_features"] as JObject),
                addFeaturesByLevel: ParseAddFeatures(json["add_features"] as JObject),
                prerequisites: PrerequisiteSet.FromJson(json["prerequisites"])) {
        }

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
            if (HitDie.HasValue) {
                json["hit_die"] = HitDie.Value;
            }
            if (SkillPoints.HasValue) {
                json["skill_points"] = SkillPoints.Value;
            }
            if (BaseAttackBonus.HasValue) {
                json["base_attack_bonus"] = BaseAttackBonus.Value.ToString();
            }
            if (BaseFortSave.HasValue) {
                json["base_fort_save"] = BaseFortSave.Value.ToString();
            }
            if (BaseRefSave.HasValue) {
                json["base_ref_save"] = BaseRefSave.Value.ToString();
            }
            if (BaseWillSave.HasValue) {
                json["base_will_save"] = BaseWillSave.Value.ToString();
            }
            if (AddClassSkills.Count > 0) {
                json["add_class_skills"] = new JArray(AddClassSkills);
            }
            if (RemoveClassSkills.Count > 0) {
                json["remove_class_skills"] = new JArray(RemoveClassSkills);
            }
            if (WeaponProficiencies != null) {
                json["weapon_proficiencies"] = new JArray(WeaponProficiencies.Select(w => w.ToJson()));
            }
            if (ArmorProficiencies != null) {
                json["armor_proficiencies"] = new JArray(ArmorProficiencies.Select(a => a.ToString()));
            }
            if (ShieldProficiencies != null) {
                json["shield_proficiencies"] = new JArray(ShieldProficiencies.Select(s => s ? "tower" : "normal"));
            }
            if (ExoticShieldProficiencies != null) {
                json["exotic_shield_proficiencies"] = new JArray(ExoticShieldProficiencies);
            }
            if (RemoveFeaturesByLevel.Count > 0) {
                var remObj = new JObject();
                foreach (var kvp in RemoveFeaturesByLevel.OrderBy(k => k.Key)) {
                    remObj[kvp.Key.ToString()] = new JArray(kvp.Value);
                }
                json["remove_features"] = remObj;
            }
            if (AddFeaturesByLevel.Count > 0) {
                var addObj = new JObject();
                foreach (var kvp in AddFeaturesByLevel.OrderBy(k => k.Key)) {
                    addObj[kvp.Key.ToString()] = new JArray(kvp.Value.Select(f => f.ToJson()));
                }
                json["add_features"] = addObj;
            }
            return json;
        }

        private static CharacterClass.BonusProgression? ParseBonusProgression(JToken? token) {
            if (token == null || token.Type == JTokenType.Null) {
                return null;
            }
            string raw = (string)token!;
            return (CharacterClass.BonusProgression)Enum.Parse(typeof(CharacterClass.BonusProgression), raw, false);
        }

        private static Dictionary<int, IEnumerable<string>>? ParseRemoveFeatures(JObject? obj) {
            if (obj == null) {
                return null;
            }
            var result = new Dictionary<int, IEnumerable<string>>();
            foreach (var prop in obj.Properties()) {
                int level = int.Parse(prop.Name);
                if (prop.Value is JArray arr) {
                    result[level] = arr.Select(x => (string?)x ?? "").ToList();
                }
            }
            return result;
        }

        private static Dictionary<int, IEnumerable<ClassFeature>>? ParseAddFeatures(JObject? obj) {
            if (obj == null) {
                return null;
            }
            var result = new Dictionary<int, IEnumerable<ClassFeature>>();
            foreach (var prop in obj.Properties()) {
                int level = int.Parse(prop.Name);
                if (prop.Value is JArray arr) {
                    result[level] = arr.OfType<JObject>().Select(o => new ClassFeature(o)).ToList();
                }
            }
            return result;
        }
    }
}
