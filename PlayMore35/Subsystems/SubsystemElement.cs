using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Items;
using PlayMore35.Prerequisites;
using PlayMore35.Rules;

namespace PlayMore35.Subsystems {
    public class SubsystemElement : IJsonable, IPropertyProvider {
        private readonly Dictionary<string, object> _properties = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyDictionary<string, object> Properties => _properties;

        public string Name {
            get => _properties.TryGetValue("name", out var v) ? v?.ToString() ?? "" : "";
            set => _properties["name"] = value;
        }

        public string Type {
            get => _properties.TryGetValue("type", out var v) ? v?.ToString() ?? "" : "";
            set => _properties["type"] = value;
        }

        public override string ToString() => Name;

        public bool MatchesFilter(string? filter, SubsystemDefinition? definition = null) {
            if (string.IsNullOrEmpty(filter)) return true;

            if (definition != null) {
                if (string.Equals(definition.Id, filter, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(definition.Name, filter, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            if (string.Equals(Type, filter, StringComparison.OrdinalIgnoreCase)) return true;

            bool MatchesTaxonomyEntry(TaxonomyEntry entry) {
                if (entry == null) return false;
                if (string.Equals(entry.Name, filter, StringComparison.OrdinalIgnoreCase)) return true;
                foreach (var kvp in entry.Properties) {
                    if (kvp.Value == null) continue;
                    if (kvp.Value is System.Collections.IEnumerable enumerable && !(kvp.Value is string)) {
                        foreach (var item in enumerable) {
                            if (item != null && string.Equals(item.ToString(), filter, StringComparison.OrdinalIgnoreCase)) {
                                return true;
                            }
                        }
                    } else if (string.Equals(kvp.Value.ToString(), filter, StringComparison.OrdinalIgnoreCase)) {
                        return true;
                    }
                }
                return false;
            }

            foreach (var entry in _properties.Values.OfType<TaxonomyEntry>()) {
                if (MatchesTaxonomyEntry(entry)) {
                    return true;
                }
            }

            if (definition?.Taxonomies != null) {
                foreach (var taxKvp in definition.Taxonomies) {
                    if (_properties.TryGetValue(taxKvp.Key, out var propVal) && propVal != null) {
                        var entryName = propVal.ToString();
                        if (!string.IsNullOrEmpty(entryName) && taxKvp.Value.TryGetValue(entryName, out var entryDef)) {
                            if (MatchesTaxonomyEntry(entryDef)) {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        public T GetProperty<T>(string key, T defaultValue = default!) {
            if (string.IsNullOrEmpty(key)) return defaultValue;
            if (_properties.TryGetValue(key, out var val) && val != null) {
                if (val is T typedVal) return typedVal;
                if (typeof(T) == typeof(string)) return (T)(object)val.ToString();
                try {
                    var targetType = typeof(T);
                    var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
                    return (T)Convert.ChangeType(val, underlyingType);
                } catch {
                    return defaultValue;
                }
            }
            return defaultValue;
        }

        public void SetProperty(string key, object value) {
            if (string.IsNullOrEmpty(key)) return;
            _properties[key] = value;
        }

        public string GetStatisticName(string propertyName) => $"{propertyName}:{Name}";

        public StatView GetStatistic(string propertyName, EffectPool? effects, Equipped? equippedItems = null) {
            var statName = GetStatisticName(propertyName);
            if (effects != null && effects.stats.ContainsKey(statName)) {
                var stat = effects.GetStatistic(statName, equippedItems);
                if (stat != null && (stat.Value != 0 || (stat.Explanation != null && stat.Explanation.Count > 0))) {
                    return stat;
                }
            }
            return new StatView(statName, GetProperty<int>(propertyName));
        }

        public StatView GetStatistic(string propertyName) =>
            new StatView(GetStatisticName(propertyName), GetProperty<int>(propertyName));

        private static readonly HashSet<string> DedicatedJsonKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "verbs", "effects", "choices", "class skills", "subsystems", "flags", "parameters", "stats", "aspects", "prerequisites"
        };

        private PrerequisiteSet _prerequisites = PrerequisiteSet.None;
        public PrerequisiteSet Prerequisites {
            get => _prerequisites;
            set => _prerequisites = value ?? PrerequisiteSet.None;
        }

        public Dictionary<string, List<SubsystemStep>> Verbs { get; } = new Dictionary<string, List<SubsystemStep>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<Effect>> Effects { get; } = new Dictionary<string, List<Effect>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, SubsystemElementAspect> Aspects { get; } = new Dictionary<string, SubsystemElementAspect>(StringComparer.OrdinalIgnoreCase);
        public List<ChoiceDescriptor> Choices { get; } = new List<ChoiceDescriptor>();
        public List<string> ClassSkills { get; } = new List<string>();
        public List<string> Subsystems { get; } = new List<string>();
        public List<FlagDefinition> Flags { get; } = new List<FlagDefinition>();
        public List<ParameterDefinition> Parameters { get; } = new List<ParameterDefinition>();
        public List<Statistic> NewStats { get; } = new List<Statistic>();

        public SubsystemElement() { }

        public SubsystemElement(JObject json) {
            if (json == null) return;
            foreach (var prop in json.Properties()) {
                if (DedicatedJsonKeys.Contains(prop.Name)) {
                    continue;
                }

                _properties[prop.Name] = NormalizeJsonValue(prop.Value)!;
            }

            if (json["verbs"] is JObject verbsObj) {
                foreach (var prop in verbsObj.Properties()) {
                    if (prop.Value is JArray stepsArr) {
                        Verbs[prop.Name] = stepsArr.Select(s => new SubsystemStep((JObject)s)).ToList();
                    }
                }
            }

            if (json["effects"] is JObject effectsObj) {
                foreach (var prop in effectsObj.Properties()) {
                    if (prop.Value is JArray arr) {
                        Effects[prop.Name] = arr.Select(x => new Effect((JObject)x)).ToList();
                    }
                }
            }

            if (json["aspects"] is JObject aspectsObj) {
                foreach (var prop in aspectsObj.Properties()) {
                    if (prop.Value is JObject aspectObj) {
                        Aspects[prop.Name] = new SubsystemElementAspect(aspectObj);
                    }
                }
            }

            ClassSkills.ReadJson("class skills", json);
            Subsystems.ReadJson("subsystems", json);
            ReadJsonArray(json, "choices", Choices, x => new ChoiceDescriptor(x));
            ReadJsonArray(json, "flags", Flags, x => new FlagDefinition(x));
            ReadJsonArray(json, "parameters", Parameters, x => new ParameterDefinition(x));
            ReadJsonArray(json, "stats", NewStats, x => new Statistic(x));
            Prerequisites = PrerequisiteSet.FromJson(json["prerequisites"]);
        }

        private static object? NormalizeJsonValue(JToken token) {
            if (token is JValue jv) {
                return jv.Value;
            }
            if (token is JArray ja) {
                return ja.Select(t => NormalizeJsonValue(t)!).ToList();
            }
            if (token is JObject jo) {
                var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (var prop in jo.Properties()) {
                    dict[prop.Name] = NormalizeJsonValue(prop.Value)!;
                }
                return dict;
            }
            return token.ToObject<object>();
        }

        private static void ReadJsonArray<T>(JObject json, string key, List<T> target, Func<JObject, T> factory) {
            if (json.GetValue(key, StringComparison.OrdinalIgnoreCase) is JArray arr) {
                target.AddRange(arr.OfType<JObject>().Select(factory));
            }
        }

        public void AddEffect(string category, Effect effect) {
            if (string.IsNullOrEmpty(category) || effect == null) return;
            if (!Effects.TryGetValue(category, out var list)) {
                list = new List<Effect>();
                Effects[category] = list;
            }
            list.Add(effect);
        }

        public IReadOnlyList<Effect> GetEffects(string category) {
            if (string.IsNullOrEmpty(category)) return new List<Effect>();
            return Effects.TryGetValue(category, out var list) ? list : (IReadOnlyList<Effect>)new List<Effect>();
        }

        public bool TryGetAspect(string? aspectName, out SubsystemElementAspect? aspect) {
            aspect = null;
            if (string.IsNullOrWhiteSpace(aspectName)) {
                return false;
            }

            if (Aspects.TryGetValue(aspectName!, out var explicitAspect)) {
                aspect = explicitAspect;
                return true;
            }

            bool isPassive = string.Equals(aspectName, "passive", StringComparison.OrdinalIgnoreCase);
            Effects.TryGetValue(aspectName!, out var categoryEffects);
            bool hasCategoryEffects = categoryEffects != null && categoryEffects.Count > 0;
            bool hasPassiveTopLevel = isPassive && (ClassSkills.Count > 0 || Flags.Count > 0 || Choices.Count > 0);

            if (!hasCategoryEffects && !hasPassiveTopLevel) {
                return false;
            }

            var synthesized = new SubsystemElementAspect();
            if (categoryEffects != null) {
                synthesized.Effects.AddRange(categoryEffects);
            }
            if (isPassive) {
                synthesized.ClassSkills.AddRange(ClassSkills);
                synthesized.Flags.AddRange(Flags);
                synthesized.Choices.AddRange(Choices);
            }
            aspect = synthesized;
            return true;
        }

        public JToken ToJson() {
            var json = new JObject();
            foreach (var kvp in _properties) {
                if (DedicatedJsonKeys.Contains(kvp.Key)) {
                    continue;
                }
                if (kvp.Value != null) {
                    if (kvp.Value is IPropertyProvider) {
                        json[kvp.Key] = kvp.Value.ToString();
                    } else {
                        json[kvp.Key] = JToken.FromObject(kvp.Value);
                    }
                }
            }
            if (!json.ContainsKey("name")) json["name"] = Name;
            if (!string.IsNullOrEmpty(Type) && !json.ContainsKey("type")) json["type"] = Type;

            if (Verbs.Count > 0) {
                var verbsObj = new JObject();
                foreach (var kvp in Verbs) {
                    verbsObj[kvp.Key] = new JArray(kvp.Value.Select(x => x.ToJson()));
                }
                json["verbs"] = verbsObj;
            }

            if (Effects.Count > 0) {
                var effectsObj = new JObject();
                foreach (var kvp in Effects) {
                    effectsObj[kvp.Key] = new JArray(kvp.Value.Select(x => x.ToJson()));
                }
                json["effects"] = effectsObj;
            }

            if (Aspects.Count > 0) {
                var aspectsObj = new JObject();
                foreach (var kvp in Aspects) {
                    aspectsObj[kvp.Key] = kvp.Value.ToJson();
                }
                json["aspects"] = aspectsObj;
            }

            json.AddList("choices", Choices);
            json.AddList("class skills", ClassSkills);
            json.AddList("subsystems", Subsystems);
            json.AddList("flags", Flags);
            json.AddList("parameters", Parameters);
            json.AddList("stats", NewStats);
            if (!Prerequisites.IsEmpty) {
                json["prerequisites"] = Prerequisites.ToJson();
            }

            return json;
        }
    }
}
