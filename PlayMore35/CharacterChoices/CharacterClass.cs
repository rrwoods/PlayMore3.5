using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Effects;
using PlayMore35.Items;
using PlayMore35.Prerequisites;
using PlayMore35.Subsystems;

namespace PlayMore35.CharacterChoices {
    public class CharacterClass : IJsonable {
        public enum BonusProgression { NONE, SLOW, MEDIUM, FAST };

        public string Name = "";
        public PrerequisiteSet Prerequisites { get; } = PrerequisiteSet.None;
        public int HitDie = 4;
        public List<string> Tags = new List<string>();
        public List<string> ClassSkills = new List<string>();
        public int SkillPoints = 2;

        public BonusProgression BaseAttackBonus = BonusProgression.SLOW;
        public BonusProgression BaseFortSave = BonusProgression.SLOW;
        public BonusProgression BaseRefSave = BonusProgression.SLOW;
        public BonusProgression BaseWillSave = BonusProgression.SLOW;

        public List<AttackMatcher> WeaponProficiencies = new List<AttackMatcher>();
        public List<Armor.WeightCategory> ArmorProficiencies = new List<Armor.WeightCategory>();
        public List<bool> ShieldProficiencies = new List<bool>();
        // once i have ACFs, this will go away, because the only class that gets an exotic shield proficiency
        // gets it via an ACF.  as far as i know.
        public List<string> ExoticShieldProficiencies = new List<string>();

        // level 1 at position 0
        // within each level, a list of named class features
        public List<List<ClassFeature>> ClassFeatures = new List<List<ClassFeature>>();
        public List<Statistic> NewStats = new List<Statistic>();

        // S U B S Y S T E M S .
        public Dictionary<string, SubsystemFeature> Subsystems = new Dictionary<string, SubsystemFeature>(StringComparer.OrdinalIgnoreCase);

        public bool IsSubsystemUnlocked(string subsystemId, int classLevel) {
            if (string.IsNullOrWhiteSpace(subsystemId) || classLevel <= 0) return false;
            if (!Subsystems.ContainsKey(subsystemId)) return false;
            for (int i = 0; i < classLevel && i < ClassFeatures.Count; i++) {
                foreach (var feature in ClassFeatures[i]) {
                    if (feature.Subsystems.Any(s => string.Equals(s, subsystemId, StringComparison.OrdinalIgnoreCase))) {
                        return true;
                    }
                }
            }
            return false;
        }

        public JToken ToJson() {
            JObject json = new JObject(
                new JProperty("name", Name),
                new JProperty("hit die", HitDie),
                new JProperty("class skills", new JArray(ClassSkills)),
                new JProperty("skill points", SkillPoints),
                new JProperty("base attack bonus", BaseAttackBonus.ToString()),
                new JProperty("base fort save", BaseFortSave.ToString()),
                new JProperty("base ref save", BaseRefSave.ToString()),
                new JProperty("base will save", BaseWillSave.ToString()),
                new JProperty("weapon proficiencies", new JArray(WeaponProficiencies.Select(x => x.ToJson()))),
                new JProperty("armor proficiencies", new JArray(ArmorProficiencies.Select(x => x.ToString()))),
                new JProperty("shield proficiencies", new JArray(ShieldProficiencies.Select(x => x ? "tower" : "normal"))),
                new JProperty("exotic shield proficiencies", new JArray(ExoticShieldProficiencies)),
                new JProperty("class features", new JArray(ClassFeatures.Select(level =>
                    new JArray(level.Select(feature => feature.ToJson()))
                )))
            );
            if (!Prerequisites.IsEmpty) {
                json["prerequisites"] = Prerequisites.ToJson();
            }
            if (Tags.Any()) {
                json["tags"] = new JArray(Tags);
            }
            json.AddList("stats", NewStats);

            var subsObj = new JObject();
            foreach (var kvp in Subsystems) {
                var subJson = new JObject(
                    new JProperty("stats", new JArray(kvp.Value.Stats)),
                    new JProperty("effects", new JArray(kvp.Value.Effects.Select(x => x.ToJson())))
                );
                if (kvp.Value.Verbs != null && kvp.Value.Verbs.Count > 0) {
                    var verbsObj = new JObject();
                    foreach (var vKvp in kvp.Value.Verbs) {
                        verbsObj[vKvp.Key] = new JArray(vKvp.Value.Select(s => s.ToJson()));
                    }
                    subJson["verbs"] = verbsObj;
                }
                if (kvp.Value.Lifecycle != null && kvp.Value.Lifecycle.Count > 0) {
                    var lifecycleObj = new JObject();
                    foreach (var lKvp in kvp.Value.Lifecycle) {
                        lifecycleObj[lKvp.Key] = lKvp.Value;
                    }
                    subJson["lifecycle"] = lifecycleObj;
                }
                if (kvp.Value.Progression != null && kvp.Value.Progression.Count > 0) {
                    subJson["progression"] = new JArray(kvp.Value.Progression.Select(p => p.ToJson()));
                }
                if (kvp.Value.AllowedProperties != null && kvp.Value.AllowedProperties.Count > 0) {
                    var allowedObj = new JObject();
                    foreach (var aKvp in kvp.Value.AllowedProperties) {
                        allowedObj[aKvp.Key] = new JArray(aKvp.Value);
                    }
                    subJson["allowed_properties"] = allowedObj;
                }
                if (kvp.Value.IncludeFilters != null && kvp.Value.IncludeFilters.Count > 0) {
                    subJson["include"] = new JArray(kvp.Value.IncludeFilters.Select(f => f.ToJson()));
                }
                if (kvp.Value.ExcludeFilters != null && kvp.Value.ExcludeFilters.Count > 0) {
                    subJson["exclude"] = new JArray(kvp.Value.ExcludeFilters.Select(f => f.ToJson()));
                }
                subsObj[kvp.Key] = subJson;
            }
            if (subsObj.Count > 0) {
                json["subsystems"] = subsObj;
            }

            return json;
        }

        public CharacterClass(
            string name = "",
            PrerequisiteSet? prerequisites = null,
            int hitDie = 4,
            int skillPoints = 2,
            BonusProgression baseAttackBonus = BonusProgression.SLOW,
            BonusProgression baseFortSave = BonusProgression.SLOW,
            BonusProgression baseRefSave = BonusProgression.SLOW,
            BonusProgression baseWillSave = BonusProgression.SLOW,
            IEnumerable<string>? classSkills = null,
            IEnumerable<AttackMatcher>? weaponProficiencies = null,
            IEnumerable<Armor.WeightCategory>? armorProficiencies = null,
            IEnumerable<bool>? shieldProficiencies = null,
            IEnumerable<string>? exoticShieldProficiencies = null,
            IEnumerable<IEnumerable<ClassFeature>>? classFeatures = null,
            IEnumerable<Statistic>? newStats = null,
            IEnumerable<string>? tags = null,
            IDictionary<string, SubsystemFeature>? subsystems = null) {
            Name = name ?? "";
            Prerequisites = prerequisites ?? PrerequisiteSet.None;
            HitDie = hitDie;
            SkillPoints = skillPoints;
            BaseAttackBonus = baseAttackBonus;
            BaseFortSave = baseFortSave;
            BaseRefSave = baseRefSave;
            BaseWillSave = baseWillSave;
            if (classSkills != null) ClassSkills.AddRange(classSkills);
            if (weaponProficiencies != null) WeaponProficiencies.AddRange(weaponProficiencies);
            if (armorProficiencies != null) ArmorProficiencies.AddRange(armorProficiencies);
            if (shieldProficiencies != null) ShieldProficiencies.AddRange(shieldProficiencies);
            if (exoticShieldProficiencies != null) ExoticShieldProficiencies.AddRange(exoticShieldProficiencies);
            if (classFeatures != null) {
                foreach (var lvl in classFeatures) {
                    ClassFeatures.Add(lvl != null ? lvl.ToList() : new List<ClassFeature>());
                }
            }
            if (newStats != null) NewStats.AddRange(newStats);
            if (tags != null) Tags.AddRange(tags);
            if (subsystems != null) {
                foreach (var kvp in subsystems) {
                    Subsystems[kvp.Key] = kvp.Value;
                }
            }
        }

        public CharacterClass(JObject json)
            : this(
                json.GetRequiredString("name"),
                PrerequisiteSet.FromJson(json["prerequisites"]),
                (int)json["hit die"]!,
                (int)json["skill points"]!,
                (BonusProgression)Enum.Parse(typeof(BonusProgression), json.GetRequiredString("base attack bonus"), false),
                (BonusProgression)Enum.Parse(typeof(BonusProgression), json.GetRequiredString("base fort save"), false),
                (BonusProgression)Enum.Parse(typeof(BonusProgression), json.GetRequiredString("base ref save"), false),
                (BonusProgression)Enum.Parse(typeof(BonusProgression), json.GetRequiredString("base will save"), false),
                json.GetOptionalArray("class skills")?.Select(x => x.GetRequiredStringValue("class skills")),
                json.GetOptionalArray("weapon proficiencies")?.Select(x => new AttackMatcher((JObject)x)),
                json.GetOptionalArray("armor proficiencies")?.Select(x => (Armor.WeightCategory)Enum.Parse(typeof(Armor.WeightCategory), x.GetRequiredStringValue("armor proficiencies"), false)),
                json.GetOptionalArray("shield proficiencies")?.Select(x => x.Equals("tower") || (string?)x == "tower"),
                json.GetOptionalArray("exotic shield proficiencies")?.Select(x => x.GetRequiredStringValue("exotic shield proficiencies")),
                json.GetOptionalArray("class features")?.Select(level => level.Select(feature => new ClassFeature((JObject)feature))),
                json.GetOptionalArray("stats")?.Select(x => new Statistic((JObject)x)),
                json.GetOptionalArray("tags")?.Select(x => x.GetRequiredStringValue("tags")),
                ParseSubsystems(json.GetOptionalObject("subsystems"))) {
        }

        private static Dictionary<string, SubsystemFeature>? ParseSubsystems(JObject? subsJson) {
            if (subsJson == null) return null;
            var result = new Dictionary<string, SubsystemFeature>();
            foreach (var prop in subsJson.Properties()) {
                if (prop.Value is JObject sObj) {
                    var feature = new SubsystemFeature {
                        Stats = sObj.GetOptionalArray("stats") is JArray statsArr
                            ? statsArr.Select(x => x.GetRequiredStringValue("stats")).ToList()
                            : new List<string>(),
                        Effects = sObj.GetOptionalArray("effects") is JArray effectsArr
                            ? effectsArr.Select(x => new Effect((JObject)x)).ToList()
                            : new List<Effect>()
                    };
                    if (sObj["verbs"] is JObject verbsObj) {
                        foreach (var vProp in verbsObj.Properties()) {
                            if (vProp.Value is JArray stepsArr) {
                                feature.Verbs[vProp.Name] = stepsArr.Select(x => new SubsystemStep((JObject)x)).ToList();
                            }
                        }
                    }
                    if (sObj["lifecycle"] is JObject lifecycleObj) {
                        foreach (var lProp in lifecycleObj.Properties()) {
                            var verb = (string?)lProp.Value;
                            if (!string.IsNullOrEmpty(verb)) {
                                feature.Lifecycle[lProp.Name] = verb!;
                            }
                        }
                    }
                    if (sObj["progression"] is JArray progArr) {
                        foreach (var item in progArr.OfType<JObject>()) {
                            var rule = new SubsystemProgressionRule(item);
                            if (!string.IsNullOrEmpty(rule.SlotGroup)) {
                                feature.Progression.Add(rule);
                            }
                        }
                    }
                    if (sObj["allowed_properties"] is JObject allowedObj) {
                        foreach (var aProp in allowedObj.Properties()) {
                            if (aProp.Value is JArray valsArr) {
                                feature.AllowedProperties[aProp.Name] = valsArr
                                    .Select(x => (string?)x ?? "")
                                    .Where(x => !string.IsNullOrEmpty(x))
                                    .ToList();
                            }
                        }
                    }
                    if (sObj["include"] is JArray includeArr) {
                        foreach (var item in includeArr.OfType<JObject>()) {
                            feature.IncludeFilters.Add(new SubsystemPullFilter(item));
                        }
                    }
                    if (sObj["exclude"] is JArray excludeArr) {
                        foreach (var item in excludeArr.OfType<JObject>()) {
                            feature.ExcludeFilters.Add(new SubsystemPullFilter(item));
                        }
                    }
                    result[prop.Name] = feature;
                }
            }
            return result;
        }
    }

    public class SubsystemProgressionRule : IJsonable {
        public string SlotGroup { get; }
        public string Label { get; }
        public IReadOnlyList<int> SwapLevels { get; }

        public SubsystemProgressionRule(JObject json) {
            SlotGroup = (string?)json?["slot_group"] ?? "";
            Label = (string?)json?["label"] ?? "";
            if (json?["swap_levels"] is JArray arr) {
                SwapLevels = arr.Select(x => (int)x).ToList().AsReadOnly();
            } else {
                SwapLevels = Array.Empty<int>();
            }
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("slot_group", SlotGroup)
            );
            if (!string.IsNullOrEmpty(Label)) {
                json["label"] = Label;
            }
            if (SwapLevels != null && SwapLevels.Count > 0) {
                json["swap_levels"] = new JArray(SwapLevels);
            }
            return json;
        }
    }

    public class SubsystemFeature {
        public List<string> Stats { get; set; } = new List<string>();
        public List<Effect> Effects { get; set; } = new List<Effect>();
        public Dictionary<string, List<SubsystemStep>> Verbs { get; } = new Dictionary<string, List<SubsystemStep>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Lifecycle { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<SubsystemProgressionRule> Progression { get; } = new List<SubsystemProgressionRule>();
        public Dictionary<string, List<string>> AllowedProperties { get; } = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        public List<SubsystemPullFilter> IncludeFilters { get; } = new List<SubsystemPullFilter>();
        public List<SubsystemPullFilter> ExcludeFilters { get; } = new List<SubsystemPullFilter>();
    }
}
