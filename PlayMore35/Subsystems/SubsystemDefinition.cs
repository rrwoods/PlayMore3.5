using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;

namespace PlayMore35.Subsystems {
    public class SubsystemStep : IJsonable, IEquatable<SubsystemStep> {
        public string Type { get; } = "";
        public string SlotGroup { get; } = "";
        public string Selector { get; } = "invoked";
        public string? FromState { get; } = null;
        public string ToState { get; } = "";
        public string CountExpression { get; } = "1";
        public string OnEmptyVerb { get; } = "";
        public string Verb { get; } = "";
        public SheetAction? Action { get; } = null;
        public string PoolId { get; } = "";
        public string Op { get; } = "consume";
        public int Amount { get; } = 0;
        public string? Source { get; } = null;
        public int? Level { get; } = null;

        public bool IsTransition => string.Equals(Type, "transition", StringComparison.OrdinalIgnoreCase);

        public static SubsystemStep Transition(
            string slotGroup,
            string toState,
            string? fromState = null,
            string selector = "invoked",
            string countExpression = "1",
            string onEmptyVerb = "") =>
            new SubsystemStep(
                type: "transition",
                slotGroup: slotGroup,
                selector: selector,
                fromState: fromState,
                toState: toState,
                countExpression: countExpression,
                onEmptyVerb: onEmptyVerb);

        public static SubsystemStep Pool(string pool, string op = "consume", int amount = 0, string? source = null, int? level = null) =>
            new SubsystemStep(type: "pool", pool: pool, op: op, amount: amount, source: source, level: level);

        public static SubsystemStep ElementVerb(string verb) =>
            new SubsystemStep(type: "invoke_element_verb", verb: verb);

        public static SubsystemStep Assign(string slotGroup = "", string toState = "assigned") =>
            new SubsystemStep(type: "assign", slotGroup: slotGroup, toState: toState);

        public SubsystemStep(
            string type = "",
            string slotGroup = "",
            string selector = "invoked",
            string? fromState = null,
            string toState = "",
            string countExpression = "1",
            string onEmptyVerb = "",
            string verb = "",
            SheetAction? action = null,
            string pool = "",
            string op = "consume",
            int amount = 0,
            string? source = null,
            int? level = null) {
            Type = type ?? "";
            SlotGroup = slotGroup ?? "";
            Selector = selector ?? "invoked";
            FromState = fromState;
            ToState = toState ?? "";
            CountExpression = countExpression ?? "1";
            OnEmptyVerb = onEmptyVerb ?? "";
            Verb = verb ?? "";
            Action = action;
            PoolId = pool ?? "";
            Op = op ?? "consume";
            Amount = amount;
            Source = source;
            Level = level;
        }

        public SubsystemStep(JObject json)
            : this(
                (string?)(json?["type"]) ?? "",
                (string?)(json?["slot_group"]) ?? "",
                (string?)(json?["selector"]) ?? "invoked",
                (string?)json?["from"],
                (string?)(json?["to"]) ?? "",
                (string?)(json?["count"]) ?? "1",
                (string?)(json?["on_empty_verb"]) ?? "",
                (string?)(json?["verb"]) ?? "",
                json?["action"] is JObject actionObj ? SheetAction.FromJson(actionObj) : null,
                (string?)(json?["pool"]) ?? "",
                (string?)(json?["op"]) ?? "consume",
                (int?)(json?["amount"]) ?? 0,
                (string?)json?["source"],
                (int?)json?["level"]) {
        }

        public JToken ToJson() {
            var json = new JObject(new JProperty("type", Type));
            if (!string.IsNullOrEmpty(SlotGroup)) json["slot_group"] = SlotGroup;
            if (!string.IsNullOrEmpty(Selector)) json["selector"] = Selector;
            if (FromState != null) json["from"] = FromState;
            if (!string.IsNullOrEmpty(ToState)) json["to"] = ToState;
            if (!string.IsNullOrEmpty(CountExpression)) json["count"] = CountExpression;
            if (!string.IsNullOrEmpty(OnEmptyVerb)) json["on_empty_verb"] = OnEmptyVerb;
            if (!string.IsNullOrEmpty(Verb)) json["verb"] = Verb;
            if (Action != null) json["action"] = Action.ToJson();
            if (!string.IsNullOrEmpty(PoolId)) json["pool"] = PoolId;
            if (!string.IsNullOrEmpty(Op)) json["op"] = Op;
            if (Amount != 0) json["amount"] = Amount;
            if (!string.IsNullOrEmpty(Source)) json["source"] = Source;
            if (Level.HasValue) json["level"] = Level.Value;
            return json;
        }

        public bool Equals(SubsystemStep? other) {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return string.Equals(Type, other.Type, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(SlotGroup, other.SlotGroup, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(Selector, other.Selector, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(FromState, other.FromState, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(ToState, other.ToState, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(CountExpression, other.CountExpression, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(OnEmptyVerb, other.OnEmptyVerb, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(Verb, other.Verb, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(PoolId, other.PoolId, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(Op, other.Op, StringComparison.OrdinalIgnoreCase) &&
                   Amount == other.Amount &&
                   string.Equals(Source, other.Source, StringComparison.OrdinalIgnoreCase) &&
                   Level == other.Level &&
                   Equals(Action, other.Action);
        }

        public override bool Equals(object? obj) => Equals(obj as SubsystemStep);

        public override int GetHashCode() {
            unchecked {
                int hash = (Type != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Type) : 0);
                hash = (hash * 397) ^ (SlotGroup != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(SlotGroup) : 0);
                hash = (hash * 397) ^ (Selector != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Selector) : 0);
                hash = (hash * 397) ^ (FromState != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(FromState) : 0);
                hash = (hash * 397) ^ (ToState != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(ToState) : 0);
                hash = (hash * 397) ^ (CountExpression != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(CountExpression) : 0);
                hash = (hash * 397) ^ (OnEmptyVerb != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(OnEmptyVerb) : 0);
                hash = (hash * 397) ^ (Verb != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Verb) : 0);
                hash = (hash * 397) ^ (PoolId != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(PoolId) : 0);
                hash = (hash * 397) ^ (Op != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Op) : 0);
                hash = (hash * 397) ^ Amount;
                hash = (hash * 397) ^ (Source != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Source) : 0);
                hash = (hash * 397) ^ (Level.HasValue ? Level.Value : 0);
                return hash;
            }
        }
    }

    public class MaxLevelDefinition : IJsonable {
        public string Stat { get; set; } = "";
        public int Base { get; set; } = 0;

        public MaxLevelDefinition(string stat = "", int baseValue = 0) {
            Stat = stat ?? "";
            Base = baseValue;
        }

        public MaxLevelDefinition(JObject json)
            : this(
                (string?)(json?["stat"]) ?? "",
                (int?)(json?["base"]) ?? 0) {
        }

        public JToken ToJson() {
            var json = new JObject();
            if (!string.IsNullOrEmpty(Stat)) json["stat"] = Stat;
            if (Base != 0) json["base"] = Base;
            return json;
        }
    }

    public class LevelGatingDefinition : IJsonable {
        public static readonly LevelGatingDefinition None = new LevelGatingDefinition();
        public bool IsEnabled => !string.IsNullOrEmpty(ElementStatistic);

        public string ElementStatistic { get; set; } = "";
        public string? MaxLevelLabel { get; set; } = null;

        public LevelGatingDefinition(string elementStatistic = "", string? maxLevelLabel = null) {
            ElementStatistic = elementStatistic ?? "";
            MaxLevelLabel = maxLevelLabel;
        }

        public LevelGatingDefinition(JObject json)
            : this(
                (string?)(json?["element_statistic"]) ?? "",
                (string?)json?["max_level_label"]) {
        }

        public JToken ToJson() {
            var json = new JObject();
            if (!string.IsNullOrEmpty(ElementStatistic)) json["element_statistic"] = ElementStatistic;
            if (!string.IsNullOrEmpty(MaxLevelLabel)) json["max_level_label"] = MaxLevelLabel;
            return json;
        }
    }

    public class StateCapacityDefinition : IJsonable {
        public IReadOnlyList<string> States { get; }
        public string Stat { get; }
        public string Label { get; }

        public StateCapacityDefinition(
            IEnumerable<string>? states = null,
            string stat = "",
            string label = "") {
            States = states != null ? states.Where(x => x != null).ToList() : new List<string>();
            Stat = stat ?? string.Empty;
            Label = label ?? string.Empty;
        }

        public StateCapacityDefinition(JObject json)
            : this(
                json?["states"] is JArray arr
                    ? arr.Select(x => (string?)x).OfType<string>().ToList()
                    : null,
                (string?)json?["stat"] ?? string.Empty,
                (string?)json?["label"] ?? string.Empty) {
        }

        public JObject ToJson() {
            var json = new JObject();
            if (States.Count > 0) json["states"] = new JArray(States);
            if (!string.IsNullOrEmpty(Stat)) json["stat"] = Stat;
            if (!string.IsNullOrEmpty(Label)) json["label"] = Label;
            return json;
        }

        JToken IJsonable.ToJson() => ToJson();
    }

    public class SlotGroupDefinition : IJsonable {
        public string Name { get; set; } = "";
        public string? Filter { get; set; }
        public string? CapacityStat { get; set; }
        public string? OccupiedStat { get; set; }
        public Dictionary<string, string> StateStats { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<StateCapacityDefinition> StateCapacities { get; } = new List<StateCapacityDefinition>();
        public int FixedCapacity { get; set; } = 0;
        public MaxLevelDefinition? MaxLevel { get; set; }
        public List<Effect> Effects { get; } = new List<Effect>();
        private readonly List<JObject> _rawEffectJson = new List<JObject>();
        private readonly Dictionary<string, List<Effect>> _effectsBySourceCache = new Dictionary<string, List<Effect>>(StringComparer.OrdinalIgnoreCase);
        public List<string> States { get; } = new List<string>();
        public string DefaultState { get; set; } = "";
        public bool AllowDuplicates { get; set; }
        public IReadOnlyList<int> Levels { get; set; }
        public List<SubsystemPullFilter> IncludeFilters { get; } = new List<SubsystemPullFilter>();
        public List<SubsystemPullFilter> ExcludeFilters { get; } = new List<SubsystemPullFilter>();

        public SlotGroupDefinition(
            string name = "",
            string? filter = null,
            string? capacityStat = null,
            IEnumerable<StateCapacityDefinition>? stateCapacities = null,
            int fixedCapacity = 0,
            MaxLevelDefinition? maxLevel = null,
            IEnumerable<Effect>? effects = null,
            IEnumerable<string>? states = null,
            string? defaultState = null,
            bool allowDuplicates = false,
            IEnumerable<int>? levels = null,
            string? occupiedStat = null,
            IDictionary<string, string>? stateStats = null,
            IEnumerable<SubsystemPullFilter>? includeFilters = null,
            IEnumerable<SubsystemPullFilter>? excludeFilters = null) {
            Name = name ?? "";
            Filter = filter;
            CapacityStat = capacityStat;
            OccupiedStat = occupiedStat;
            if (stateStats != null) {
                foreach (var kvp in stateStats) {
                    if (!string.IsNullOrWhiteSpace(kvp.Key) && !string.IsNullOrWhiteSpace(kvp.Value)) {
                        StateStats[kvp.Key] = kvp.Value;
                    }
                }
            }
            if (stateCapacities != null) {
                StateCapacities.AddRange(stateCapacities);
            }
            FixedCapacity = fixedCapacity;
            MaxLevel = maxLevel;
            if (effects != null) {
                foreach (var eff in effects) {
                    Effects.Add(eff);
                    _rawEffectJson.Add((JObject)eff.ToJson());
                }
            }
            if (states != null) {
                States.AddRange(states);
            }
            DefaultState = defaultState ?? (States.Count > 0 ? States[0] : "");
            AllowDuplicates = allowDuplicates;
            Levels = levels != null ? levels.ToList().AsReadOnly() : Array.Empty<int>();
            if (includeFilters != null) {
                IncludeFilters.AddRange(includeFilters);
            }
            if (excludeFilters != null) {
                ExcludeFilters.AddRange(excludeFilters);
            }
        }

        private static bool RequireAllowDuplicates(JObject json) {
            if (json == null || json["allow_duplicates"] == null || json["allow_duplicates"]!.Type != JTokenType.Boolean) {
                throw new InvalidOperationException("SlotGroupDefinition requires explicit boolean 'allow_duplicates' in JSON.");
            }
            return json["allow_duplicates"]!.Value<bool>();
        }

        public SlotGroupDefinition(JObject json)
            : this(
                (string?)(json?["name"]) ?? "",
                (string?)json?["filter"],
                (string?)json?["capacity_stat"],
                json?["state_capacities"] is JArray scArr ? scArr.OfType<JObject>().Select(x => new StateCapacityDefinition(x)) : null,
                (int?)(json?["fixed_capacity"]) ?? 0,
                json?["max_level"] is JObject mlObj ? new MaxLevelDefinition(mlObj) : null,
                json?["effects"] is JArray effArr ? effArr.OfType<JObject>().Select(x => new Effect(x)) : null,
                json?["states"] is JArray arr ? arr.Select(x => (string?)x).OfType<string>() : null,
                (string?)json?["default_state"],
                RequireAllowDuplicates(json!),
                json?["levels"] is JArray lvlArr ? lvlArr.Select(x => (int)x) : null,
                (string?)json?["occupied_stat"],
                ParseStateStats(json?["state_stats"] as JObject),
                json?["include"] is JArray incArr ? incArr.OfType<JObject>().Select(x => new SubsystemPullFilter(x)) : null,
                json?["exclude"] is JArray excArr ? excArr.OfType<JObject>().Select(x => new SubsystemPullFilter(x)) : null) {
            if (json?["effects"] is JArray rawEffArr) {
                _rawEffectJson.Clear();
                foreach (var x in rawEffArr.OfType<JObject>()) {
                    _rawEffectJson.Add((JObject)x.DeepClone());
                }
            }
        }

        public List<Effect> GetEffectsForSource(string? source) {
            if (string.IsNullOrEmpty(source)) return new List<Effect>(Effects);
            var norm = source!.Trim().ToLowerInvariant();
            if (_effectsBySourceCache.TryGetValue(norm, out var cached) && cached.Count == Effects.Count) {
                return cached;
            }
            List<Effect> resolved;
            if (_rawEffectJson.Count > 0) {
                resolved = _rawEffectJson
                    .Select(j => new Effect(JObject.Parse(j.ToString().Replace("{source}", norm))))
                    .ToList();
            } else {
                resolved = Effects
                    .Select(e => new Effect(JObject.Parse(e.ToJson().ToString().Replace("{source}", norm))))
                    .ToList();
            }
            _effectsBySourceCache[norm] = resolved;
            return resolved;
        }

        private static Dictionary<string, string>? ParseStateStats(JObject? obj) {
            if (obj == null) return null;
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in obj.Properties()) {
                string? statName = (string?)prop.Value;
                if (!string.IsNullOrWhiteSpace(prop.Name) && !string.IsNullOrWhiteSpace(statName)) {
                    result[prop.Name] = statName!;
                }
            }
            return result;
        }

        public JToken ToJson() {
            var json = new JObject();
            if (!string.IsNullOrEmpty(Name)) json["name"] = Name;
            if (!string.IsNullOrEmpty(Filter)) json["filter"] = Filter;
            if (!string.IsNullOrEmpty(CapacityStat)) json["capacity_stat"] = CapacityStat;
            if (!string.IsNullOrEmpty(OccupiedStat)) json["occupied_stat"] = OccupiedStat;
            if (StateStats.Count > 0) {
                var stateStatsObj = new JObject();
                foreach (var kvp in StateStats) {
                    stateStatsObj[kvp.Key] = kvp.Value;
                }
                json["state_stats"] = stateStatsObj;
            }
            if (StateCapacities.Count > 0) json["state_capacities"] = new JArray(StateCapacities.Select(x => x.ToJson()));
            if (FixedCapacity > 0) json["fixed_capacity"] = FixedCapacity;
            if (MaxLevel != null) json["max_level"] = MaxLevel.ToJson();
            if (Effects.Count > 0) json["effects"] = new JArray(Effects.Select(x => x.ToJson()));
            if (States.Count > 0) json["states"] = new JArray(States);
            if (!string.IsNullOrEmpty(DefaultState)) json["default_state"] = DefaultState;
            json["allow_duplicates"] = AllowDuplicates;
            if (Levels.Count > 0) json["levels"] = new JArray(Levels);
            if (IncludeFilters.Count > 0) json["include"] = new JArray(IncludeFilters.Select(x => x.ToJson()));
            if (ExcludeFilters.Count > 0) json["exclude"] = new JArray(ExcludeFilters.Select(x => x.ToJson()));
            return json;
        }
    }

    public class PoolDefinition : IJsonable {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? CapacityStat { get; set; }
        public int DefaultCapacity { get; set; } = 0;
        public IReadOnlyList<int> Levels { get; set; }

        public PoolDefinition(
            string id = "",
            string? name = null,
            string? capacityStat = null,
            int defaultCapacity = 0,
            IEnumerable<int>? levels = null) {
            Id = id ?? "";
            Name = name ?? Id;
            CapacityStat = capacityStat;
            DefaultCapacity = defaultCapacity;
            Levels = levels != null ? levels.ToList().AsReadOnly() : Array.Empty<int>();
        }

        public PoolDefinition(JObject json)
            : this(
                (string?)(json?["id"]) ?? "",
                (string?)json?["name"],
                (string?)json?["capacity_stat"],
                (int?)(json?["default_capacity"]) ?? 0,
                json?["levels"] is JArray arr ? arr.Select(x => (int)x) : null) {
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("id", Id),
                new JProperty("name", Name)
            );
            if (!string.IsNullOrEmpty(CapacityStat)) json["capacity_stat"] = CapacityStat;
            if (DefaultCapacity > 0) json["default_capacity"] = DefaultCapacity;
            if (Levels.Count > 0) json["levels"] = new JArray(Levels);
            return json;
        }
    }

    public class EffectProjectionRule : IJsonable {
        public string SlotGroup { get; set; } = "";
        public string State { get; set; } = "";
        public List<string> Effects { get; } = new List<string>();

        public EffectProjectionRule(
            string slotGroup = "",
            string state = "",
            IEnumerable<string>? effects = null) {
            SlotGroup = slotGroup ?? "";
            State = state ?? "";
            if (effects != null) {
                Effects.AddRange(effects);
            }
        }

        public EffectProjectionRule(JObject json)
            : this(
                (string?)(json?["slot_group"]) ?? "",
                (string?)(json?["state"]) ?? "",
                json?["effects"] is JArray arr ? arr.Select(x => (string?)x).OfType<string>() : null) {
        }

        public JToken ToJson() {
            return new JObject(
                new JProperty("slot_group", SlotGroup),
                new JProperty("state", State),
                new JProperty("effects", new JArray(Effects))
            );
        }
    }

    public class SystemEffectRule : IJsonable {
        public string SlotGroup { get; set; } = "";
        public string State { get; set; } = "";
        public Dictionary<string, List<string>> Filter { get; } = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        public string ActionTypeProperty { get; set; } = "";
        public string Category { get; set; } = "";
        public string Name { get; set; } = "";
        public string Text { get; set; } = "";

        public SystemEffectRule(
            string slotGroup = "",
            string state = "",
            IDictionary<string, List<string>>? filter = null,
            string actionTypeProperty = "",
            string category = "",
            string name = "",
            string text = "") {
            SlotGroup = slotGroup ?? "";
            State = state ?? "";
            if (filter != null) {
                foreach (var kvp in filter) {
                    if (string.IsNullOrEmpty(kvp.Key) || kvp.Value == null) continue;
                    Filter[kvp.Key] = new List<string>(kvp.Value.Where(v => v != null));
                }
            }
            ActionTypeProperty = actionTypeProperty ?? "";
            Category = category ?? "";
            Name = name ?? "";
            Text = text ?? "";
        }

        public SystemEffectRule(JObject json)
            : this(
                (string?)(json?["slot_group"]) ?? "",
                (string?)(json?["state"]) ?? "",
                ParseFilter(json?["filter"] as JObject),
                (string?)(json?["action_type_property"]) ?? "",
                (string?)(json?["category"]) ?? "",
                (string?)(json?["name"]) ?? "",
                (string?)(json?["text"]) ?? "") {
        }

        private static Dictionary<string, List<string>>? ParseFilter(JObject? filterObj) {
            if (filterObj == null) return null;
            var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in filterObj.Properties()) {
                var values = new List<string>();
                if (prop.Value is JArray arr) {
                    foreach (var item in arr) {
                        var s = item?.ToString();
                        if (s != null && s.Length > 0) values.Add(s);
                    }
                } else if (prop.Value != null && prop.Value.Type != JTokenType.Null) {
                    var s = prop.Value.ToString();
                    if (!string.IsNullOrEmpty(s)) values.Add(s);
                }
                if (values.Count > 0) {
                    result[prop.Name] = values;
                }
            }
            return result;
        }

        public JToken ToJson() {
            var json = new JObject(
                new JProperty("slot_group", SlotGroup),
                new JProperty("state", State)
            );
            if (Filter.Count > 0) {
                var filterObj = new JObject();
                foreach (var kvp in Filter) {
                    filterObj[kvp.Key] = new JArray(kvp.Value);
                }
                json["filter"] = filterObj;
            }
            if (!string.IsNullOrEmpty(ActionTypeProperty)) {
                json["action_type_property"] = ActionTypeProperty;
            }
            json["category"] = Category;
            json["name"] = Name;
            json["text"] = Text;
            return json;
        }
    }

    public class TaxonomyEntry : IJsonable, IPropertyProvider {
        private readonly Dictionary<string, object> _properties = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        public string Name {
            get => _properties.TryGetValue("name", out var v) ? v?.ToString() ?? "" : "";
            set => _properties["name"] = value;
        }

        public IReadOnlyDictionary<string, object> Properties => _properties;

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

        public TaxonomyEntry(
            string name = "",
            IDictionary<string, object>? properties = null) {
            Name = name ?? "";
            if (properties != null) {
                foreach (var kvp in properties) {
                    _properties[kvp.Key] = kvp.Value;
                }
            }
            if (!_properties.ContainsKey("name")) {
                _properties["name"] = Name;
            }
        }

        public TaxonomyEntry(string name, JObject json)
            : this(name, ParseJsonProperties(json)) {
        }

        private static Dictionary<string, object>? ParseJsonProperties(JObject? json) {
            if (json == null) return null;
            var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in json.Properties()) {
                if (prop.Value is JValue jv) {
                    if (jv.Value != null) {
                        dict[prop.Name] = jv.Value;
                    }
                } else if (prop.Value is JArray ja) {
                    dict[prop.Name] = ja.Select(t => t is JValue v ? v.Value : (object)t).ToList();
                } else if (prop.Value is JObject jo) {
                    dict[prop.Name] = jo;
                }
            }
            return dict;
        }

        public JToken ToJson() {
            var json = new JObject();
            foreach (var kvp in _properties) {
                if (string.Equals(kvp.Key, "name", StringComparison.OrdinalIgnoreCase)) continue;
                if (kvp.Value != null) {
                    if (kvp.Value is IPropertyProvider) {
                        json[kvp.Key] = kvp.Value.ToString();
                    } else {
                        json[kvp.Key] = JToken.FromObject(kvp.Value);
                    }
                }
            }
            return json;
        }

        public override string ToString() => Name;
    }

    public class SubsystemDefinition : IJsonable {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? ElementType { get; set; } = null;
        public string? PrerequisiteUnit { get; set; } = null;
        public string? PrerequisiteProperty { get; set; } = null;
        public string? AcquisitionVerb { get; set; } = null;
        public Dictionary<string, string> SourceDisplayNames { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, SlotGroupDefinition> SlotGroups { get; } = new Dictionary<string, SlotGroupDefinition>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<SubsystemStep>> Verbs { get; } = new Dictionary<string, List<SubsystemStep>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Lifecycle { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<SubsystemStep>> DefaultElementVerbs { get; } = new Dictionary<string, List<SubsystemStep>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, PoolDefinition> Pools { get; } = new Dictionary<string, PoolDefinition>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, JObject> EffectTemplates { get; } = new Dictionary<string, JObject>(StringComparer.OrdinalIgnoreCase);
        public List<EffectProjectionRule> Projections { get; } = new List<EffectProjectionRule>();
        public List<SystemEffectRule> SystemEffects { get; } = new List<SystemEffectRule>();
        public List<string> RequiredElementProperties { get; } = new List<string>();
        public Dictionary<string, List<string>> ElementStatistics { get; } = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        public LevelGatingDefinition LevelGating { get; set; } = LevelGatingDefinition.None;
        public Dictionary<string, Dictionary<string, TaxonomyEntry>> Taxonomies { get; } = new Dictionary<string, Dictionary<string, TaxonomyEntry>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, SubsystemElement> Elements { get; } = new Dictionary<string, SubsystemElement>(StringComparer.OrdinalIgnoreCase);
        public ElementDetailsDisplayDefinition DetailsDisplay { get; set; } = ElementDetailsDisplayDefinition.Default;

        public SubsystemDefinition(string id) : this(id, null) { }

        public SubsystemDefinition(string id, string? name = null) {
            Id = id ?? "";
            Name = name ?? Id;
        }

        public SubsystemDefinition(JObject json) {
            if (json == null) return;
            var subJson = json["subsystem"] as JObject;
            if (subJson == null) return;

            Id = (string?)subJson["id"] ?? "";
            Name = (string?)subJson["name"] ?? Id;
            ElementType = (string?)subJson["element_type"];
            PrerequisiteUnit = (string?)subJson["prerequisite_unit"];
            PrerequisiteProperty = (string?)subJson["prerequisite_property"];
            AcquisitionVerb = (string?)subJson["acquisition_verb"];

            if (subJson["source_display_names"] is JObject sourceDisplayNamesObj) {
                foreach (var prop in sourceDisplayNamesObj.Properties()) {
                    var label = (string?)prop.Value;
                    if (!string.IsNullOrEmpty(label)) {
                        SourceDisplayNames[prop.Name] = label!;
                    }
                }
            }

            if (subJson["level_gating"] is JObject lgObj) {
                LevelGating = new LevelGatingDefinition(lgObj);
            }

            if (subJson["taxonomies"] is JObject taxObj) {
                foreach (var taxProp in taxObj.Properties()) {
                    if (taxProp.Value is JObject entriesObj) {
                        var taxMap = new Dictionary<string, TaxonomyEntry>(StringComparer.OrdinalIgnoreCase);
                        foreach (var entryProp in entriesObj.Properties()) {
                            if (entryProp.Value is JObject entryJson) {
                                taxMap[entryProp.Name] = new TaxonomyEntry(entryProp.Name, entryJson);
                            }
                        }
                        Taxonomies[taxProp.Name] = taxMap;
                    }
                }
            }

            if (subJson["slot_groups"] is JObject slotsObj) {
                foreach (var prop in slotsObj.Properties()) {
                    if (prop.Value is JObject groupObj) {
                        var def = new SlotGroupDefinition(groupObj);
                        if (string.IsNullOrEmpty(def.Name)) def.Name = prop.Name;
                        SlotGroups[prop.Name] = def;
                    }
                }
            }

            if (subJson["verbs"] is JObject verbsObj) {
                foreach (var prop in verbsObj.Properties()) {
                    if (prop.Value is JArray stepsArr) {
                        Verbs[prop.Name] = stepsArr.OfType<JObject>().Select(x => new SubsystemStep(x)).ToList();
                    }
                }
            }

            if (subJson["lifecycle"] is JObject lifecycleObj) {
                foreach (var prop in lifecycleObj.Properties()) {
                    var verb = (string?)prop.Value;
                    if (!string.IsNullOrEmpty(verb)) {
                        Lifecycle[prop.Name] = verb!;
                    }
                }
            }

            if (subJson["default_element_verbs"] is JObject defVerbsObj) {
                foreach (var prop in defVerbsObj.Properties()) {
                    if (prop.Value is JArray stepsArr) {
                        DefaultElementVerbs[prop.Name] = stepsArr.OfType<JObject>().Select(x => new SubsystemStep(x)).ToList();
                    }
                }
            }

            if (subJson["pools"] is JObject poolsObj) {
                foreach (var prop in poolsObj.Properties()) {
                    if (prop.Value is JObject poolObj) {
                        var poolDef = new PoolDefinition(poolObj);
                        if (string.IsNullOrEmpty(poolDef.Id)) poolDef.Id = prop.Name;
                        Pools[prop.Name] = poolDef;
                    }
                }
            }

            if (subJson["effect_templates"] is JObject effTemplatesObj) {
                foreach (var prop in effTemplatesObj.Properties()) {
                    if (prop.Value is JObject templateObj) {
                        EffectTemplates[prop.Name] = (JObject)templateObj.DeepClone();
                    }
                }
            }

            if (subJson["projections"] is JArray projArr) {
                Projections.AddRange(projArr.OfType<JObject>().Select(x => new EffectProjectionRule(x)));
            }

            if (subJson["system_effects"] is JArray sysEffectsArr) {
                SystemEffects.AddRange(sysEffectsArr.OfType<JObject>().Select(x => new SystemEffectRule(x)));
            }

            if (subJson["required_element_properties"] is JArray reqPropsArr) {
                RequiredElementProperties.AddRange(reqPropsArr.Select(x => x.ToString()));
            }

            if (subJson["element_statistics"] is JObject statObj) {
                foreach (var prop in statObj.Properties()) {
                    var tags = new List<string>();
                    if (prop.Value is JArray tagsArr) {
                        tags.AddRange(tagsArr.Select(x => (string?)x).OfType<string>());
                    }
                    ElementStatistics[prop.Name] = tags;
                }
            }

            if (LevelGating != LevelGatingDefinition.None) {
                if (!LevelGating.IsEnabled || !ElementStatistics.ContainsKey(LevelGating.ElementStatistic)) {
                    throw new InvalidOperationException($"Subsystem '{Id}' level gating references element statistic '{LevelGating.ElementStatistic}' which is not defined in element_statistics.");
                }
            }

            if (subJson["details_display"] is JObject detailsDisplayObj) {
                DetailsDisplay = new ElementDetailsDisplayDefinition(detailsDisplayObj);
            } else {
                DetailsDisplay = ElementDetailsDisplayDefinition.SynthesizeDefault(this);
            }

            if (json["elements"] is JArray elemArr) {
                foreach (var elemToken in elemArr) {
                    if (elemToken is JObject elemObj) {
                        var elem = new SubsystemElement(elemObj);
                        if (!string.IsNullOrEmpty(elem.Name)) {
                            foreach (var reqProp in RequiredElementProperties) {
                                if (!elem.Properties.ContainsKey(reqProp) || elem.Properties[reqProp] == null) {
                                    throw new InvalidOperationException($"Subsystem '{Id}' element '{elem.Name}' is missing required property '{reqProp}'.");
                                }
                            }
                            foreach (var statProp in ElementStatistics.Keys) {
                                if (!elem.Properties.TryGetValue(statProp, out var val) || val == null) {
                                    throw new InvalidOperationException($"Subsystem '{Id}' element '{elem.Name}' is missing required element statistic '{statProp}'.");
                                }
                                try {
                                    Convert.ToInt32(val);
                                } catch {
                                    throw new InvalidOperationException($"Subsystem '{Id}' element '{elem.Name}' statistic '{statProp}' must be numeric, but was '{val}'.");
                                }
                            }
                            if (Taxonomies.Count > 0) {
                                foreach (var taxKvp in Taxonomies) {
                                    if (elem.Properties.TryGetValue(taxKvp.Key, out var propVal) && propVal != null) {
                                        var entryName = propVal.ToString();
                                        if (taxKvp.Value.TryGetValue(entryName, out var entryDef)) {
                                            elem.SetProperty(taxKvp.Key, entryDef);
                                        }
                                    }
                                }
                            }
                            Elements[elem.Name] = elem;
                        }
                    }
                }
            }
        }

        public JToken ToJson() {
            var subJson = new JObject(
                new JProperty("id", Id),
                new JProperty("name", Name)
            );
            if (!string.IsNullOrEmpty(ElementType)) subJson["element_type"] = ElementType;

            if (!string.IsNullOrEmpty(PrerequisiteUnit)) {
                subJson["prerequisite_unit"] = PrerequisiteUnit;
            }

            if (!string.IsNullOrEmpty(PrerequisiteProperty)) {
                subJson["prerequisite_property"] = PrerequisiteProperty;
            }

            if (SourceDisplayNames.Count > 0) {
                var displayNamesObj = new JObject();
                foreach (var kvp in SourceDisplayNames) {
                    displayNamesObj[kvp.Key] = kvp.Value;
                }
                subJson["source_display_names"] = displayNamesObj;
            }

            if (Taxonomies.Count > 0) {
                var taxObj = new JObject();
                foreach (var taxKvp in Taxonomies) {
                    var entriesObj = new JObject();
                    foreach (var entryKvp in taxKvp.Value) {
                        entriesObj[entryKvp.Key] = entryKvp.Value.ToJson();
                    }
                    taxObj[taxKvp.Key] = entriesObj;
                }
                subJson["taxonomies"] = taxObj;
            }

            if (SlotGroups.Count > 0) {
                var slotsObj = new JObject();
                foreach (var kvp in SlotGroups) slotsObj[kvp.Key] = kvp.Value.ToJson();
                subJson["slot_groups"] = slotsObj;
            }

            if (Verbs.Count > 0) {
                var verbsObj = new JObject();
                foreach (var kvp in Verbs) verbsObj[kvp.Key] = new JArray(kvp.Value.Select(x => x.ToJson()));
                subJson["verbs"] = verbsObj;
            }

            if (DefaultElementVerbs.Count > 0) {
                var defVerbsObj = new JObject();
                foreach (var kvp in DefaultElementVerbs) defVerbsObj[kvp.Key] = new JArray(kvp.Value.Select(x => x.ToJson()));
                subJson["default_element_verbs"] = defVerbsObj;
            }

            if (Pools.Count > 0) {
                var poolsObj = new JObject();
                foreach (var kvp in Pools) poolsObj[kvp.Key] = kvp.Value.ToJson();
                subJson["pools"] = poolsObj;
            }

            if (EffectTemplates.Count > 0) {
                var templatesObj = new JObject();
                foreach (var kvp in EffectTemplates) {
                    templatesObj[kvp.Key] = (JObject)kvp.Value.DeepClone();
                }
                subJson["effect_templates"] = templatesObj;
            }

            if (Projections.Count > 0) {
                subJson["projections"] = new JArray(Projections.Select(x => x.ToJson()));
            }

            if (SystemEffects.Count > 0) {
                subJson["system_effects"] = new JArray(SystemEffects.Select(x => x.ToJson()));
            }

            if (RequiredElementProperties.Count > 0) {
                subJson["required_element_properties"] = new JArray(RequiredElementProperties);
            }

            if (LevelGating.IsEnabled) {
                subJson["level_gating"] = LevelGating.ToJson();
            }

            if (ElementStatistics.Count > 0) {
                var statObj = new JObject();
                foreach (var kvp in ElementStatistics) {
                    statObj[kvp.Key] = new JArray(kvp.Value);
                }
                subJson["element_statistics"] = statObj;
            }

            if (DetailsDisplay != null && DetailsDisplay.IsExplicit) {
                subJson["details_display"] = DetailsDisplay.ToJson();
            }

            var root = new JObject(new JProperty("subsystem", subJson));
            if (Elements.Count > 0) {
                root["elements"] = new JArray(Elements.Values.Select(x => x.ToJson()));
            }
            return root;
        }

        public Effect? ResolveEffectTemplate(string templateKey, SubsystemElement element) {
            if (string.IsNullOrEmpty(templateKey) || element == null) return null;
            if (!EffectTemplates.TryGetValue(templateKey, out var templateJson)) return null;

            string elemName = element.Name ?? "";
            string resolvedJson = templateJson.ToString().Replace("${element}", elemName);

            var effect = new Effect(JObject.Parse(resolvedJson));
            var declaredEffects = element.GetEffects(templateKey);
            if (declaredEffects != null) {
                foreach (var declared in declaredEffects) {
                    if (declared.Text != null) {
                        foreach (var t in declared.Text) {
                            effect.Text.Add(new Text(t));
                        }
                    }
                }
            }
            return effect;
        }

        public IReadOnlyList<Effect> GetElementEffects(SubsystemElement element, string category, string? normalizedSource = null) {
            if (element == null || string.IsNullOrEmpty(category)) return new List<Effect>();
            if (EffectTemplates.ContainsKey(category)) {
                var templateEffect = ResolveEffectTemplate(category, element);
                return templateEffect != null ? new List<Effect> { templateEffect } : new List<Effect>();
            }
            var effects = element.GetEffects(category);
            if (string.IsNullOrEmpty(normalizedSource) || effects.Count == 0) {
                return effects;
            }
            var resolved = new List<Effect>(effects.Count);
            foreach (var eff in effects) {
                string jsonStr = eff.ToJson().ToString();
                if (jsonStr.IndexOf("{source}", StringComparison.Ordinal) >= 0) {
                    resolved.Add(new Effect(JObject.Parse(jsonStr.Replace("{source}", normalizedSource))));
                } else {
                    resolved.Add(eff);
                }
            }
            return resolved;
        }

        public HashSet<string> GetProjectedCategories(string slotGroup, string state) {
            var categories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Projections != null) {
                foreach (var rule in Projections) {
                    if (string.Equals(rule.SlotGroup, slotGroup, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(rule.State, state, StringComparison.OrdinalIgnoreCase)) {
                        foreach (var eff in rule.Effects) {
                            categories.Add(eff);
                        }
                    }
                }
            }
            return categories;
        }

        public IEnumerable<string> GetCategoryParameterNames(SubsystemElement element, string category) {
            if (element == null || string.IsNullOrEmpty(category)) yield break;
            var yielded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (EffectTemplates.TryGetValue(category, out var templateJson)) {
                var eff = ResolveEffectTemplate(category, element);
                if (eff != null && !string.IsNullOrEmpty(eff.ParameterName) && yielded.Add(eff.ParameterName)) {
                    yield return eff.ParameterName;
                }
            }

            if (element.Effects.TryGetValue(category, out var effectList)) {
                foreach (var eff in effectList) {
                    if (!string.IsNullOrEmpty(eff.ParameterName) && yielded.Add(eff.ParameterName)) {
                        yield return eff.ParameterName;
                    }
                }
            }
        }

        public IEnumerable<string> GetElementParameterNames(SubsystemElement element) {
            if (element == null) yield break;
            var categories = new HashSet<string>(EffectTemplates.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (var cat in element.Effects.Keys) {
                categories.Add(cat);
            }
            var yielded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var cat in categories) {
                foreach (var name in GetCategoryParameterNames(element, cat)) {
                    if (yielded.Add(name)) {
                        yield return name;
                    }
                }
            }
        }
    }
}
