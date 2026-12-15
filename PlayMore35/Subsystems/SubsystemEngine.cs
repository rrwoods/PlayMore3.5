using System;
using System.Collections.Generic;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Subsystems {
    public class SubsystemEngine {
        private readonly Dictionary<string, SubsystemSlotGroup<SubsystemSlot>> slotGroups = new Dictionary<string, SubsystemSlotGroup<SubsystemSlot>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> poolValues = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly List<SubsystemSlot> activeSlotOrder = new List<SubsystemSlot>();
        private readonly List<SubsystemSwap> swaps = new List<SubsystemSwap>();
        private readonly ICharacterContext context;
        private readonly SubsystemVerbPipeline _verbPipeline;

        public SubsystemVerbPipeline VerbPipeline => _verbPipeline;
        public ICharacterContext Context => context;
        public IReadOnlyDictionary<string, SubsystemSlotGroup<SubsystemSlot>> SlotGroups => slotGroups;
        internal IList<SubsystemSlot> ActiveSlotOrder => activeSlotOrder;

        public SubsystemDefinition Definition { get; }
        public string Id => Definition.Id;
        public string Name => Definition.Name;
        public IReadOnlyList<SubsystemSwap> Swaps => swaps.AsReadOnly();
        public bool IsActive {
            get {
                if (slotGroups.Values.Any(g => g.Capacity > 0)) return true;
                if (Definition.SlotGroups.Keys.Any(k => GetSlotCapacity(k) > 0)) return true;
                if (slotGroups.Values.Any(g => g.RawSlots.Any(s => !string.IsNullOrEmpty(s.Element)))) return true;
                if (Definition.Pools.Any(kvp => GetPoolCapacity(kvp.Key) > 0 || kvp.Value.Levels.Any(l => GetPoolCapacity(kvp.Key, null, l) > 0))) return true;
                if (poolValues.Keys.Any(k => k.IndexOf('|') >= 0)) return true;
                if (GetActiveSources().Count > 0) return true;
                return false;
            }
        }
        public Random Rng { get; private set; }

        public SubsystemEngine(SubsystemDefinition definition, ICharacterContext context, Random? rng = null) {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            this.context = context ?? throw new ArgumentNullException(nameof(context));
            Rng = rng ?? new Random();
            InitializeStorage();
            _verbPipeline = new SubsystemVerbPipeline(this);

            if (this.context.Character != null) {
                if (this.context.Character.Subsystems.TryGetValue(Id, out var state) && state != null) {
                    LoadState(state);
                }
            }
            foreach (var kvp in Definition.Pools) {
                if (!poolValues.ContainsKey(kvp.Key)) {
                    int cap = GetPoolCapacity(kvp.Key);
                    poolValues[kvp.Key] = cap;
                }
            }
            if (this.context.Character != null && (IsActive || this.context.Character.Subsystems.ContainsKey(Id))) {
                SyncState();
            }
        }

        public SubsystemEngine(SubsystemDefinition definition, ICharacterContext context)
            : this(definition, context, new Random()) { }

        public void SetRandom(Random rng) {
            Rng = rng ?? new Random();
        }

        private void InitializeStorage() {
            slotGroups.Clear();
            activeSlotOrder.Clear();
            foreach (var kvp in Definition.SlotGroups) {
                var groupDef = kvp.Value;
                string groupKey = kvp.Key;
                var group = new SubsystemSlotGroup<SubsystemSlot>(
                    capacityProvider: () => ResolveCapacity(groupDef, null),
                    slotFactory: () => new SubsystemSlot("", "", "")
                );
                slotGroups[groupKey] = group;
            }

            poolValues.Clear();
            foreach (var kvp in Definition.Pools) {
                var poolDef = kvp.Value;
                int cap = poolDef.DefaultCapacity;
                poolValues[kvp.Key] = cap;
            }
        }

        public List<string> GetActiveSources(EffectPool? pool = null) {
            var sources = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddSource(string? src) {
                if (string.IsNullOrWhiteSpace(src)) return;
                string trimmed = src!.Trim();
                if (seen.Add(trimmed)) {
                    sources.Add(trimmed);
                }
            }

            if (context.Catalog != null) {
                var candidateClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (context.Character != null) {
                    foreach (var c in context.Character.classLevels) candidateClasses.Add(c);
                }
                var effPool = pool ?? context.Effects;
                if (effPool != null) {
                    foreach (var cls in context.Catalog.Classes.Values) {
                        if (effPool.GetStatValue($"{cls.Name} level", null, 0) > 0) {
                            candidateClasses.Add(cls.Name);
                        }
                    }
                }

                foreach (var clsName in candidateClasses) {
                    if (context.Catalog.TryGetClass(clsName, out var cls) && cls.Subsystems != null && cls.Subsystems.ContainsKey(Id)) {
                        AddSource(cls.Name);
                    }
                }

                if (context.Character != null) {
                    foreach (var fa in context.Character.feats) {
                        ProgressionSlotKey featSlot = fa.Slot;
                        string featName = fa.Feat;
                        if (!string.IsNullOrWhiteSpace(featName) && context.Catalog.TryGetFeat(featName, out var feat) && feat.Subsystems != null && feat.Subsystems.Contains(Id)) {
                            string src = ResolveFeatTargetSource(featSlot);
                            AddSource(src);
                        }
                    }
                }
            }

            return sources;
        }

        private static string ExpandTokens(string template, string? source, int? level) {
            string result = template;
            if (!string.IsNullOrWhiteSpace(source) && result.Contains("{source}")) {
                result = result.Replace("{source}", source!.Trim().ToLowerInvariant());
            }
            if (level.HasValue && result.Contains("{level}")) {
                result = result.Replace("{level}", level.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            return result;
        }

        private int ResolveCapacity(SlotGroupDefinition? def, string? source = null, int? level = null) {
            if (def == null) return 0;
            if (!level.HasValue && def.Levels.Count > 0 && !string.IsNullOrEmpty(def.CapacityStat) && def.CapacityStat!.Contains("{level}")) {
                return def.Levels.Sum(lvl => ResolveCapacity(def, source, lvl));
            }
            if (!string.IsNullOrEmpty(def.CapacityStat)) {
                string statTemplate = ExpandTokens(def.CapacityStat!, null, level);
                if (statTemplate.Contains("{source}")) {
                    if (!string.IsNullOrEmpty(source)) {
                        string statName = ExpandTokens(statTemplate, source, null);
                        return ResolveStatOrParam(statName, def.FixedCapacity);
                    }
                    var sources = GetActiveSources(null);
                    if (sources.Count > 0) {
                        return sources.Sum(s => ResolveStatOrParam(ExpandTokens(statTemplate, s, null), 0));
                    }
                    if (context?.Effects != null) {
                        int prefixIdx = statTemplate.IndexOf("{source}", StringComparison.OrdinalIgnoreCase);
                        if (prefixIdx > 0) {
                            string prefix = statTemplate.Substring(0, prefixIdx);
                            return context.Effects.stats.Keys
                                .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                                .Sum(k => ResolveStatOrParam(k, 0));
                        }
                    }
                    return def.FixedCapacity;
                }
                return ResolveStatOrParam(statTemplate, def.FixedCapacity);
            }
            return def.FixedCapacity;
        }

        private int ResolveMaxLevel(SlotGroupDefinition? def, string? source = null, int? level = null) {
            if (def?.MaxLevel == null || string.IsNullOrEmpty(def.MaxLevel.Stat)) {
                return def?.MaxLevel != null ? def.MaxLevel.Base : int.MaxValue;
            }
            if (!level.HasValue && def.Levels.Count > 0 && def.MaxLevel.Stat.Contains("{level}")) {
                return def.Levels.Max(lvl => ResolveMaxLevel(def, source, lvl));
            }

            if (def.MaxLevel.Stat.Contains("{source}")) {
                if (!string.IsNullOrEmpty(source)) {
                    string statName = ExpandTokens(def.MaxLevel.Stat, source, level);
                    return EvaluateMaxLevelStat(def, statName, source!);
                }
                var sources = GetActiveSources(null);
                if (sources.Count == 0) return def.MaxLevel.Base;
                return sources.Max(s => ResolveMaxLevel(def, s, level));
            }

            return EvaluateMaxLevelStat(def, ExpandTokens(def.MaxLevel.Stat, null, level), null);
        }

        private int EvaluateMaxLevelStat(SlotGroupDefinition def, string statName, string? source) {
            bool hasDirectStat = context.Effects != null && context.Effects.stats.ContainsKey(statName);
            if (hasDirectStat) {
                return ResolveStatOrParam(statName, def.MaxLevel.Base);
            }

            var allEffects = new List<Effect>();
            foreach (var g in Definition.SlotGroups.Values) {
                allEffects.AddRange(g.GetEffectsForSource(source));
            }
            if (context.Catalog != null) {
                foreach (var featDef in context.Catalog.Feats.Values) {
                    if (featDef.Subsystems != null && featDef.Subsystems.Contains(Id)) {
                        foreach (var passiveEffect in featDef.GetEffects("passive")) {
                            if (passiveEffect != null) {
                                allEffects.Add(passiveEffect.ApplyChoice(source ?? "Feats"));
                            }
                        }
                    }
                }
            }

            if (allEffects.Count > 0) {
                var tempPool = new EffectPool(context.Character ?? new Character());
                tempPool.AddStat(new Statistic(statName));
                tempPool.AddEffect(new Effect($"{statName} Base")
                    .AddModifier(statName, new Modifier(def.MaxLevel.Base, ModifierTypes.BASE)));

                var allStats = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { statName };
                foreach (var eff in allEffects) {
                    var json = eff.ToJson();
                    foreach (var token in json.SelectTokens("$..['stat value']")) {
                        string s = (string)token!;
                        if (!string.IsNullOrEmpty(s)) allStats.Add(s);
                    }
                    foreach (var token in json.SelectTokens("$..affects")) {
                        string s = (string)token!;
                        if (!string.IsNullOrEmpty(s)) allStats.Add(s);
                    }
                }

                foreach (var s in allStats) {
                    if (!tempPool.stats.ContainsKey(s)) {
                        int refVal = ResolveStatOrParam(s, 0);
                        if (s.Equals("character level", StringComparison.OrdinalIgnoreCase) && refVal == 0) {
                            refVal = context.Character?.classLevels.Count ?? 0;
                        }
                        tempPool.AddStat(new Statistic(s));
                        if (refVal != 0) {
                            tempPool.AddEffect(new Effect($"{s} Base")
                                .AddModifier(s, new Modifier(refVal, ModifierTypes.BASE)));
                        }
                    }
                }

                foreach (var eff in allEffects) {
                    tempPool.AddEffect(eff);
                }
                return tempPool.GetStatistic(statName, context.EquippedItems)?.Value ?? def.MaxLevel.Base;
            }

            return ResolveStatOrParam(statName, def.MaxLevel.Base);
        }

        public int GetMaxLevel(string groupName, string? source = null, int? level = null) {
            if (string.IsNullOrEmpty(groupName) || !Definition.SlotGroups.TryGetValue(groupName, out var def)) return int.MaxValue;
            return ResolveMaxLevel(def, source, level);
        }

        internal int ResolveStatOrParam(string? name, int defaultValue) {
            if (string.IsNullOrEmpty(name)) return defaultValue;
            if (context.Effects != null && context.Effects.stats.ContainsKey(name)) {
                return context.GetStatValue(name, defaultValue);
            }
            if (context.Effects != null && context.Effects.controllableParameters.TryGetValue(name, out var p)) {
                return p.Value;
            }
            if (context.Character != null && context.Character.paramValues.TryGetValue(name, out var pv)) {
                return pv;
            }
            return context.GetStatValue(name, defaultValue);
        }

        public SubsystemElement? GetElement(string elementName) {
            if (string.IsNullOrEmpty(elementName)) return null;
            if (Definition.Elements.TryGetValue(elementName, out var elem)) {
                return elem;
            }
            if (context.Catalog is Rules.IRulesCatalog cat) {
                if (cat.TryGetSubsystem(Id, out var subDef) && subDef.Elements.TryGetValue(elementName, out var catalogElem)) {
                    return catalogElem;
                }
            }
            return null;
        }

        public void LoadState(SubsystemState state) {
            if (state == null) return;
            activeSlotOrder.Clear();
            swaps.Clear();

            foreach (var kvp in state.Slots) {
                var group = GetSlotGroup(kvp.Key);
                if (group != null) {
                    group.ClearAll();
                    for (int i = 0; i < kvp.Value.Count; i++) {
                        var s = kvp.Value[i];
                        if (s != null) {
                            var copy = new SubsystemSlot(s.Element, s.State, s.Source, s.GrantSlot, s.Level);
                            group[i] = copy;
                            if (string.Equals(copy.State, "active", StringComparison.OrdinalIgnoreCase)) {
                                activeSlotOrder.Add(copy);
                            }
                        }
                    }
                }
            }

            foreach (var kvp in state.Pools) {
                poolValues[kvp.Key] = kvp.Value;
            }

            foreach (var swap in state.Swaps) {
                if (swap != null) {
                    swaps.Add(new SubsystemSwap(swap.SlotGroup, swap.Source, swap.ClassLevel, swap.OldElement, swap.NewElement));
                }
            }
        }

        public SubsystemState ExportState() {
            var state = new SubsystemState();
            foreach (var kvp in slotGroups) {
                var groupKey = kvp.Key;
                var group = kvp.Value;
                var slots = group.RawSlots;
                int lastIndex = -1;
                for (int i = slots.Count - 1; i >= 0; i--) {
                    var s = slots[i];
                    if (!string.IsNullOrEmpty(s.Element) || !string.IsNullOrEmpty(s.State) || !string.IsNullOrEmpty(s.Source) || s.Level.HasValue) {
                        lastIndex = i;
                        break;
                    }
                }
                var list = new List<SubsystemSlot>();
                for (int i = 0; i <= lastIndex; i++) {
                    var s = slots[i];
                    list.Add(new SubsystemSlot(s.Element, s.State, s.Source, s.GrantSlot, s.Level));
                }
                state.Slots[groupKey] = list;
            }

            foreach (var kvp in Definition.Pools) {
                state.Pools[kvp.Key] = GetPoolValue(kvp.Key);
            }
            foreach (var kvp in poolValues) {
                if (!state.Pools.ContainsKey(kvp.Key)) {
                    state.Pools[kvp.Key] = kvp.Value;
                }
            }

            foreach (var swap in swaps) {
                state.Swaps.Add(new SubsystemSwap(swap.SlotGroup, swap.Source, swap.ClassLevel, swap.OldElement, swap.NewElement));
            }

            return state;
        }

        public void SyncState() {
            if (context?.Character != null) {
                if (IsActive || context.Character.Subsystems.ContainsKey(Id)) {
                    context.Character.Subsystems[Id] = ExportState();
                }
            }
        }

        public void TrimSlotsToCapacity() {
            foreach (var kvp in slotGroups) {
                string groupKey = kvp.Key;
                var group = kvp.Value;
                var sourceCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                int unpartitionedCount = 0;
                int totalCap = GetSlotCapacity(groupKey, null);
                var slotsToKeep = new List<SubsystemSlot>();

                foreach (var slot in group.RawSlots) {
                    if (slot.IsFeatBound) {
                        slotsToKeep.Add(slot);
                    } else if (!string.IsNullOrEmpty(slot.Source)) {
                        int cap = GetSlotCapacity(groupKey, slot.Source);
                        sourceCounts.TryGetValue(slot.Source, out int count);
                        if (count < cap) {
                            slotsToKeep.Add(slot);
                            sourceCounts[slot.Source] = count + 1;
                        }
                    } else {
                        if (unpartitionedCount < totalCap) {
                            slotsToKeep.Add(slot);
                            unpartitionedCount++;
                        }
                    }
                }

                group.ClearAll();
                for (int i = 0; i < slotsToKeep.Count; i++) {
                    group[i] = slotsToKeep[i];
                }
            }
            SyncState();
        }

        private string GetDefaultState(string groupName) {
            if (!string.IsNullOrEmpty(groupName) && Definition.SlotGroups.TryGetValue(groupName, out var def) && !string.IsNullOrEmpty(def.DefaultState)) {
                return def.DefaultState;
            }
            return "available";
        }

        private List<int> EnsureSourceSlots(string groupName, string? source, int minCount = 0, int? level = null) {
            var group = GetSlotGroup(groupName);
            if (group == null) return new List<int>();
            if (string.IsNullOrEmpty(source) && !level.HasValue) return new List<int>();

            var indices = new List<int>();
            var currentSlots = group.RawSlots;
            for (int i = 0; i < currentSlots.Count; i++) {
                var s = currentSlots[i];
                bool sourceMatches = string.IsNullOrEmpty(source)
                    ? string.IsNullOrEmpty(s.Source)
                    : string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase);
                bool levelMatches = !level.HasValue || s.Level == level.Value;
                if (sourceMatches && levelMatches) {
                    indices.Add(i);
                }
            }

            int targetCount = Math.Max(minCount, GetSlotCapacity(groupName, source, level));
            string defaultState = GetDefaultState(groupName);
            string slotSource = source ?? "";

            while (indices.Count < targetCount) {
                int flatIdx = -1;
                var slots = group.RawSlots;
                for (int i = 0; i < slots.Count; i++) {
                    if (string.IsNullOrEmpty(slots[i].Element) && string.IsNullOrEmpty(slots[i].Source) && !slots[i].Level.HasValue) {
                        flatIdx = i;
                        break;
                    }
                }
                if (flatIdx == -1) {
                    flatIdx = slots.Count;
                }
                group[flatIdx] = new SubsystemSlot("", defaultState, slotSource, level: level);
                indices.Add(flatIdx);
            }

            return indices;
        }

        private bool IsSourcePartitionedGroup(string groupName) {
            return !string.IsNullOrEmpty(groupName) &&
                   Definition.SlotGroups.TryGetValue(groupName, out var def) &&
                   !string.IsNullOrEmpty(def.CapacityStat) &&
                   def.CapacityStat.Contains("{source}");
        }

        private bool IsLevelPartitionedGroup(string groupName) {
            return !string.IsNullOrEmpty(groupName) &&
                   Definition.SlotGroups.TryGetValue(groupName, out var def) &&
                   (def.Levels.Count > 0 || (!string.IsNullOrEmpty(def.CapacityStat) && def.CapacityStat!.Contains("{level}")));
        }

        internal int ResolveFlatSlotIndex(string groupName, int index, string? source, bool createIfMissing, int? level = null) {
            if (index < 0) return -1;
            var group = GetSlotGroup(groupName);
            if (group == null) return -1;
            bool sourcePartitioned = !string.IsNullOrEmpty(source) && IsSourcePartitionedGroup(groupName);
            bool levelPartitioned = level.HasValue && IsLevelPartitionedGroup(groupName);
            if (!sourcePartitioned && !levelPartitioned) {
                return index;
            }
            string? effectiveSource = sourcePartitioned ? source : null;
            int? effectiveLevel = levelPartitioned ? level : null;
            var indices = EnsureSourceSlots(groupName, effectiveSource, createIfMissing ? index + 1 : 0, effectiveLevel);
            if (index < indices.Count) {
                return indices[index];
            }
            // Fallback if slots were assigned without source tag in single-source setup
            if (indices.Count == 0 && !levelPartitioned && index < group.Slots.Count) {
                var s = group.Slots[index];
                if (string.IsNullOrEmpty(s.Source)) {
                    return index;
                }
            }
            return -1;
        }

        public void SetSlotState(string groupName, int index, string state, string? source = null) {
            var slot = GetSlot(groupName, index, source);
            if (slot != null) {
                string priorState = slot.State;
                slot.State = state ?? "";
                if (string.Equals(slot.State, "empty", StringComparison.OrdinalIgnoreCase)) {
                    ResetElementParameters(slot.Element);
                    slot.Element = "";
                } else if (!string.Equals(priorState, slot.State, StringComparison.OrdinalIgnoreCase)) {
                    ResetDeactivatedParameters(slot.Element, groupName, priorState, slot.State);
                }
                SyncState();
            }
        }

        public SubsystemSlotGroup<SubsystemSlot>? GetSlotGroup(string groupName) {
            if (string.IsNullOrEmpty(groupName)) return null;
            return slotGroups.TryGetValue(groupName, out var group) ? group : null;
        }

        public IReadOnlyList<SubsystemSlot> GetSlots(string groupName, string? source = null, int? level = null) {
            var group = GetSlotGroup(groupName);
            if (group == null) return new List<SubsystemSlot>();
            Definition.SlotGroups.TryGetValue(groupName, out var def);
            if (level.HasValue) {
                var indices = EnsureSourceSlots(groupName, source, 0, level);
                return indices.Select(i => group[i]).ToList();
            }
            if (!string.IsNullOrEmpty(source)) {
                if (def != null && def.Levels.Count > 0) {
                    var allIndices = new List<int>();
                    foreach (var lvl in def.Levels) {
                        allIndices.AddRange(EnsureSourceSlots(groupName, source, 0, lvl));
                    }
                    return allIndices.Select(i => group[i]).ToList();
                }
                var indices = EnsureSourceSlots(groupName, source);
                return indices.Select(i => group[i]).ToList();
            }
            if (def != null && !string.IsNullOrEmpty(def.CapacityStat) && def.CapacityStat.Contains("{source}")) {
                foreach (var src in GetActiveSources(null)) {
                    if (def.Levels.Count > 0) {
                        foreach (var lvl in def.Levels) {
                            EnsureSourceSlots(groupName, src, 0, lvl);
                        }
                    } else {
                        EnsureSourceSlots(groupName, src);
                    }
                }
            } else if (def != null && def.Levels.Count > 0) {
                foreach (var lvl in def.Levels) {
                    EnsureSourceSlots(groupName, null, 0, lvl);
                }
            }
            return group.Slots;
        }

        public SubsystemSlot? GetSlot(string groupName, int index, string? source = null, int? level = null) {
            var group = GetSlotGroup(groupName);
            if (group == null || index < 0) return null;
            int flatIndex = ResolveFlatSlotIndex(groupName, index, source, createIfMissing: false, level: level);
            if (flatIndex < 0 || flatIndex >= group.Slots.Count) return null;
            return group[flatIndex];
        }

        public int GetSlotCapacity(string groupName, string? source = null, int? level = null) {
            if (string.IsNullOrEmpty(groupName) || !Definition.SlotGroups.TryGetValue(groupName, out var def)) return 0;
            if (!level.HasValue && string.IsNullOrEmpty(source) &&
                (string.IsNullOrEmpty(def.CapacityStat) || (!def.CapacityStat!.Contains("{source}") && !def.CapacityStat!.Contains("{level}")))) {
                return GetSlotGroup(groupName)?.Capacity ?? 0;
            }
            return Math.Max(0, ResolveCapacity(def, source, level));
        }

        public string? GetSlotElement(string groupName, int index, string? source = null) {
            var slot = GetSlot(groupName, index, source);
            return string.IsNullOrEmpty(slot?.Element) ? null : slot.Element;
        }

        public string GetSlotState(string groupName, int index, string? source = null) {
            var slot = GetSlot(groupName, index, source);
            return string.IsNullOrEmpty(slot?.State) ? "empty" : slot.State;
        }

        public void ResetElementParameters(string elementName) {
            if (string.IsNullOrEmpty(elementName)) return;
            var elem = GetElement(elementName);
            if (elem == null) return;
            foreach (var paramKey in Definition.GetElementParameterNames(elem)) {
                if (context?.Character != null) {
                    context.Character.paramValues[paramKey] = 0;
                }
                if (context?.Effects?.controllableParameters != null &&
                    context.Effects.controllableParameters.TryGetValue(paramKey, out var param)) {
                    param.Value = 0;
                }
            }
        }

        public void ResetCategoryParameters(string elementName, string category) {
            if (string.IsNullOrEmpty(elementName) || string.IsNullOrEmpty(category)) return;
            var elem = GetElement(elementName);
            if (elem == null) return;
            foreach (var paramKey in Definition.GetCategoryParameterNames(elem, category)) {
                if (context?.Character != null) {
                    context.Character.paramValues[paramKey] = 0;
                }
                if (context?.Effects?.controllableParameters != null &&
                    context.Effects.controllableParameters.TryGetValue(paramKey, out var param)) {
                    param.Value = 0;
                }
            }
        }

        internal void ResetDeactivatedParameters(string elementName, string slotGroup, string priorState, string newState) {
            if (string.IsNullOrEmpty(elementName)) return;
            var priorCategories = Definition.GetProjectedCategories(slotGroup, priorState);
            var newCategories = Definition.GetProjectedCategories(slotGroup, newState);
            foreach (var cat in priorCategories) {
                if (!newCategories.Contains(cat)) {
                    ResetCategoryParameters(elementName, cat);
                }
            }
        }

        public void AssignSlot(string groupName, int index, string element, string? state = null, string? source = null, ProgressionSlotKey? grantSlot = null, int? level = null) {
            var group = GetSlotGroup(groupName);
            if (group == null) throw new ArgumentException($"Slot group '{groupName}' not found in subsystem '{Id}'.");
            string targetState = !string.IsNullOrEmpty(state) ? state : GetDefaultState(groupName);

            int flatIndex = ResolveFlatSlotIndex(groupName, index, source, createIfMissing: true, level: level);
            var existing = (flatIndex >= 0 && flatIndex < group.Slots.Count) ? group[flatIndex] : null;
            if (existing != null && existing.IsFeatBound && grantSlot == null) {
                throw new InvalidOperationException($"Cannot overwrite feat-bound slot at index {index} (bound to feat '{existing.GrantSlot}').");
            }
            if (existing != null && !string.IsNullOrEmpty(existing.Element)) {
                ResetElementParameters(existing.Element);
                activeSlotOrder.Remove(existing);
            }
            ResetElementParameters(element);
            var newSlot = new SubsystemSlot(element, targetState, source ?? existing?.Source, grantSlot, level ?? existing?.Level);
            group[flatIndex] = newSlot;
            if (string.Equals(targetState, "active", StringComparison.OrdinalIgnoreCase)) {
                activeSlotOrder.Add(newSlot);
            }
            SyncState();
        }

        public void ClearSlot(string groupName, int index, string? source = null, int? level = null) {
            var group = GetSlotGroup(groupName);
            if (group == null || index < 0) return;
            int flatIndex = ResolveFlatSlotIndex(groupName, index, source, createIfMissing: false, level: level);
            if (flatIndex >= 0 && flatIndex < group.Slots.Count) {
                var existing = group[flatIndex];
                if (existing != null) {
                    if (existing.IsFeatBound) {
                        throw new InvalidOperationException($"Cannot clear feat-bound slot at index {index} (bound to feat '{existing.GrantSlot}').");
                    }
                    if (!string.IsNullOrEmpty(existing.Element)) {
                        ResetElementParameters(existing.Element);
                    }
                    activeSlotOrder.Remove(existing);
                    if ((!string.IsNullOrEmpty(existing.Source) && IsSourcePartitionedGroup(groupName)) ||
                        (existing.Level.HasValue && IsLevelPartitionedGroup(groupName))) {
                        group[flatIndex] = new SubsystemSlot("", GetDefaultState(groupName), existing.Source, level: existing.Level);
                        SyncState();
                        return;
                    }
                }
                group.ClearSlot(flatIndex);
            }
            SyncState();
        }

        public void SetProgressionSlot(string groupName, string source, ProgressionSlotKey grantKey, int ordinal, string element) {
            if (grantKey == null) throw new ArgumentNullException(nameof(grantKey));
            if (ordinal < 0) throw new ArgumentOutOfRangeException(nameof(ordinal));
            var group = GetSlotGroup(groupName);
            if (group == null) throw new ArgumentException($"Slot group '{groupName}' not found in subsystem '{Id}'.");

            string defaultState = GetDefaultState(groupName);
            var matchingIndices = FindProgressionSlotIndices(group, source, grantKey);

            while (matchingIndices.Count <= ordinal) {
                int targetIdx = -1;
                for (int i = 0; i < group.RawSlots.Count; i++) {
                    var s = group.RawSlots[i];
                    if (s != null && string.IsNullOrEmpty(s.Element) && s.GrantSlot == null &&
                        (string.IsNullOrEmpty(s.Source) || string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase))) {
                        targetIdx = i;
                        break;
                    }
                }
                if (targetIdx == -1) {
                    targetIdx = group.RawSlots.Count;
                }
                group[targetIdx] = new SubsystemSlot("", defaultState, source, grantKey);
                matchingIndices.Add(targetIdx);
            }

            int flatIndex = matchingIndices[ordinal];
            var existing = group[flatIndex];
            if (existing != null && !string.IsNullOrEmpty(existing.Element)) {
                ResetElementParameters(existing.Element);
                activeSlotOrder.Remove(existing);
            }
            ResetElementParameters(element);
            string targetState = !string.IsNullOrEmpty(existing?.State) ? existing!.State : defaultState;
            var newSlot = new SubsystemSlot(element, targetState, source, grantKey);
            group[flatIndex] = newSlot;
            if (string.Equals(targetState, "active", StringComparison.OrdinalIgnoreCase)) {
                activeSlotOrder.Add(newSlot);
            }
            SyncState();
        }

        public void ClearProgressionSlot(string groupName, string source, ProgressionSlotKey grantKey, int ordinal) {
            if (grantKey == null || ordinal < 0) return;
            var group = GetSlotGroup(groupName);
            if (group == null) return;

            var matchingIndices = FindProgressionSlotIndices(group, source, grantKey);

            if (ordinal < matchingIndices.Count) {
                int flatIndex = matchingIndices[ordinal];
                var existing = group[flatIndex];
                if (existing != null && !string.IsNullOrEmpty(existing.Element)) {
                    ResetElementParameters(existing.Element);
                }
                if (existing != null) {
                    activeSlotOrder.Remove(existing);
                }
                group[flatIndex] = new SubsystemSlot("", GetDefaultState(groupName), source, grantKey);
                SyncState();
            }
        }

        public bool ClearLaterProgressionSlots(string elementName, int afterLevel, Func<ProgressionSlotKey, int> getSlotLevel) {
            if (string.IsNullOrWhiteSpace(elementName) || getSlotLevel == null) return false;
            bool changed = false;

            for (int i = swaps.Count - 1; i >= 0; i--) {
                var swap = swaps[i];
                int swapLevel = getSlotLevel(ProgressionSlotKey.Class(swap.Source, swap.ClassLevel));
                if (swapLevel > afterLevel && string.Equals(swap.NewElement, elementName, StringComparison.OrdinalIgnoreCase)) {
                    RevertSwapCore(swap);
                    swaps.RemoveAt(i);
                    changed = true;
                }
            }

            foreach (var kvp in slotGroups) {
                string groupName = kvp.Key;
                var group = kvp.Value;
                string defaultState = GetDefaultState(groupName);
                for (int i = 0; i < group.RawSlots.Count; i++) {
                    var s = group.RawSlots[i];
                    if (s == null || s.GrantSlot == null) continue;
                    if (!string.Equals(s.Element, elementName, StringComparison.OrdinalIgnoreCase)) continue;
                    if (getSlotLevel(s.GrantSlot) <= afterLevel) continue;

                    ResetElementParameters(s.Element);
                    activeSlotOrder.Remove(s);
                    group[i] = new SubsystemSlot("", defaultState, s.Source, s.GrantSlot);
                    changed = true;
                }
            }

            if (changed) {
                SyncState();
            }
            return changed;
        }

        public void SetProgressionSwap(string groupName, string source, int classLevel, string oldElement, string newElement) {
            if (string.IsNullOrWhiteSpace(oldElement) || string.IsNullOrWhiteSpace(newElement)) {
                ClearProgressionSwap(groupName, source, classLevel);
                return;
            }

            var group = GetSlotGroup(groupName);
            if (group == null) throw new ArgumentException($"Slot group '{groupName}' not found in subsystem '{Id}'.");

            var existingSwap = FindSwap(groupName, source, classLevel);
            if (existingSwap != null) {
                RevertSwapCore(existingSwap);
                swaps.Remove(existingSwap);
            }

            int targetIndex = FindPriorClassSlotIndex(group, source, classLevel, oldElement);
            if (targetIndex < 0) {
                if (existingSwap != null) SyncState();
                throw new InvalidOperationException($"Cannot swap out '{oldElement}': no prior class-granted slot found for '{source}' before class level {classLevel}.");
            }

            var targetSlot = group[targetIndex];
            ResetElementParameters(targetSlot.Element);
            activeSlotOrder.Remove(targetSlot);
            ResetElementParameters(newElement);
            group[targetIndex] = new SubsystemSlot(newElement, GetDefaultState(groupName), targetSlot.Source, targetSlot.GrantSlot);
            swaps.Add(new SubsystemSwap(groupName, source, classLevel, oldElement, newElement));
            SyncState();
        }

        public void ClearProgressionSwap(string groupName, string source, int classLevel) {
            var existingSwap = FindSwap(groupName, source, classLevel);
            if (existingSwap == null) return;

            RevertSwapCore(existingSwap);
            swaps.Remove(existingSwap);
            SyncState();
        }

        public void PruneOrphanedSwaps(IReadOnlyDictionary<string, int> classLevelCounts) {
            if (swaps.Count == 0) return;

            var orphaned = new List<SubsystemSwap>();
            for (int i = swaps.Count - 1; i >= 0; i--) {
                var swap = swaps[i];
                int currentLevel = classLevelCounts.TryGetValue(swap.Source, out int lvl) ? lvl : 0;
                if (swap.ClassLevel > currentLevel) {
                    orphaned.Add(swap);
                }
            }

            if (orphaned.Count == 0) return;

            foreach (var swap in orphaned.OrderByDescending(s => s.ClassLevel)) {
                RevertSwapCore(swap);
                swaps.Remove(swap);
            }
            SyncState();
        }

        private SubsystemSwap? FindSwap(string groupName, string source, int classLevel) {
            return swaps.FirstOrDefault(s =>
                string.Equals(s.SlotGroup, groupName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase) &&
                s.ClassLevel == classLevel);
        }

        private void RevertSwapCore(SubsystemSwap swap) {
            var group = GetSlotGroup(swap.SlotGroup);
            if (group == null) return;

            int targetIndex = FindPriorClassSlotIndex(group, swap.Source, swap.ClassLevel, swap.NewElement);
            if (targetIndex < 0) {
                // If a later swap replaced swap.NewElement with C (laterSwap.OldElement == swap.NewElement),
                // re-link laterSwap.OldElement to swap.OldElement so the chain remains consistent when swap is removed.
                for (int i = 0; i < swaps.Count; i++) {
                    var laterSwap = swaps[i];
                    if (laterSwap.ClassLevel > swap.ClassLevel &&
                        string.Equals(laterSwap.SlotGroup, swap.SlotGroup, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(laterSwap.Source, swap.Source, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(laterSwap.OldElement, swap.NewElement, StringComparison.OrdinalIgnoreCase)) {
                        swaps[i] = new SubsystemSwap(laterSwap.SlotGroup, laterSwap.Source, laterSwap.ClassLevel, swap.OldElement, laterSwap.NewElement);
                        break;
                    }
                }
                return;
            }

            var currentSlot = group[targetIndex];
            ResetElementParameters(currentSlot.Element);
            activeSlotOrder.Remove(currentSlot);
            ResetElementParameters(swap.OldElement);
            group[targetIndex] = new SubsystemSlot(swap.OldElement, GetDefaultState(swap.SlotGroup), currentSlot.Source, currentSlot.GrantSlot);
        }

        private static List<int> FindProgressionSlotIndices(
            SubsystemSlotGroup<SubsystemSlot> group,
            string source,
            ProgressionSlotKey grantKey) {
            var matchingIndices = new List<int>();
            for (int i = 0; i < group.RawSlots.Count; i++) {
                var s = group.RawSlots[i];
                if (s != null && s.GrantSlot != null && s.GrantSlot.Equals(grantKey) &&
                    string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase)) {
                    matchingIndices.Add(i);
                }
            }
            return matchingIndices;
        }

        private static int FindPriorClassSlotIndex(SubsystemSlotGroup<SubsystemSlot> group, string source, int classLevel, string elementName) {
            for (int i = 0; i < group.RawSlots.Count; i++) {
                var s = group.RawSlots[i];
                if (s != null &&
                    s.GrantSlot != null &&
                    s.GrantSlot.Kind == SlotKind.Class &&
                    string.Equals(s.GrantSlot.Source, source, StringComparison.OrdinalIgnoreCase) &&
                    s.GrantSlot.Level < classLevel &&
                    string.Equals(s.Element, elementName, StringComparison.OrdinalIgnoreCase)) {
                    return i;
                }
            }
            return -1;
        }

        private static string FormatPoolKey(string poolId, string? source, int? level) {
            bool hasSource = !string.IsNullOrWhiteSpace(source);
            if (!hasSource && !level.HasValue) return poolId;
            string srcPart = hasSource ? source!.Trim() : "";
            return level.HasValue ? $"{poolId}|{srcPart}|{level.Value}" : $"{poolId}|{srcPart}";
        }

        private static string ResolvePoolCapacityStat(string capacityStat, string? source, int? level) {
            return ExpandTokens(capacityStat, source, level);
        }

        public int GetPoolCapacity(string poolId, string? source = null, int? level = null) {
            if (string.IsNullOrEmpty(poolId) || !Definition.Pools.TryGetValue(poolId, out var def)) return 0;
            if (context != null && !string.IsNullOrEmpty(def.CapacityStat)) {
                string statName = ResolvePoolCapacityStat(def.CapacityStat, source, level);
                return ResolveStatOrParam(statName, def.DefaultCapacity);
            }
            return def.DefaultCapacity;
        }

        public int GetPoolValue(string poolId, string? source = null, int? level = null) {
            if (string.IsNullOrEmpty(poolId)) return 0;
            int cap = GetPoolCapacity(poolId, source, level);
            string key = FormatPoolKey(poolId, source, level);
            int current = poolValues.TryGetValue(key, out var val) ? val : cap;
            return Math.Min(current, cap);
        }

        public void SetPoolValue(string poolId, int value, string? source = null, int? level = null) {
            if (string.IsNullOrEmpty(poolId)) return;
            int cap = GetPoolCapacity(poolId, source, level);
            string key = FormatPoolKey(poolId, source, level);
            poolValues[key] = Math.Max(0, Math.Min(value, cap));
            SyncState();
        }

        public void ConsumePool(string poolId, int amount, string? source = null, int? level = null) {
            if (string.IsNullOrEmpty(poolId) || amount <= 0) return;
            int current = GetPoolValue(poolId, source, level);
            SetPoolValue(poolId, current - amount, source, level);
        }

        public void RechargePool(string poolId, int amount, string? source = null, int? level = null) {
            if (string.IsNullOrEmpty(poolId) || amount <= 0) return;
            int current = GetPoolValue(poolId, source, level);
            SetPoolValue(poolId, current + amount, source, level);
        }

        public TimelineRefreshRequirement ExecuteStep(SubsystemStep step, SubsystemTarget? target = null) =>
            _verbPipeline.ExecuteStep(step, target);

        public TimelineRefreshRequirement InvokeElementVerb(string verbName, SubsystemSlot slot) =>
            _verbPipeline.InvokeElementVerb(verbName, slot);

        public TimelineRefreshRequirement ExecuteVerb(string verbName, SubsystemTarget? target) =>
            _verbPipeline.ExecuteVerb(verbName, target);

        public TimelineRefreshRequirement ExecuteVerb(string verbName, string? slotGroup = null, int? slotIndex = null, string? elementName = null, string? source = null, List<int>? selectedIndices = null) =>
            _verbPipeline.ExecuteVerb(verbName, slotGroup, slotIndex, elementName, source, selectedIndices);

        public TimelineRefreshRequirement DispatchLifecycle(string eventName) {
            if (string.IsNullOrEmpty(eventName) || !IsActive) {
                return TimelineRefreshRequirement.None;
            }

            var sources = GetActiveSources();
            if (sources.Count == 0) {
                if (Definition.Lifecycle.TryGetValue(eventName, out var defVerb) && !string.IsNullOrEmpty(defVerb)) {
                    return ExecuteVerb(defVerb);
                }
                return TimelineRefreshRequirement.None;
            }

            TimelineRefreshRequirement highest = TimelineRefreshRequirement.None;
            foreach (var source in sources) {
                string? verb = ResolveLifecycleVerb(eventName, source);
                if (!string.IsNullOrEmpty(verb)) {
                    var req = ExecuteVerb(verb!, source: source);
                    if (req > highest) {
                        highest = req;
                    }
                }
            }
            return highest;
        }

        public SubsystemFeature? GetSourceFeature(string? source) {
            if (string.IsNullOrEmpty(source) || context?.Catalog == null) {
                return null;
            }
            if (context.Catalog.TryGetClass(source!, out var cls) &&
                cls.Subsystems != null &&
                cls.Subsystems.TryGetValue(Id, out var feature)) {
                return feature;
            }
            return null;
        }

        public string? ResolveLifecycleVerb(string eventName, string? source = null) {
            if (string.IsNullOrEmpty(eventName)) {
                return null;
            }

            var feature = GetSourceFeature(source);
            if (feature != null &&
                feature.Lifecycle.TryGetValue(eventName, out var classVerb) &&
                !string.IsNullOrEmpty(classVerb)) {
                return classVerb;
            }

            if (Definition.Lifecycle.TryGetValue(eventName, out var defVerb) && !string.IsNullOrEmpty(defVerb)) {
                return defVerb;
            }

            return null;
        }

        public string? GetVerbSelector(string verbName, string slotGroup, string? source = null) {
            if (string.IsNullOrEmpty(verbName) || string.IsNullOrEmpty(slotGroup)) {
                return null;
            }

            var feature = GetSourceFeature(source);
            if (feature != null && feature.Verbs.TryGetValue(verbName, out var featureSteps)) {
                return featureSteps.FirstOrDefault(s => string.Equals(s.SlotGroup, slotGroup, StringComparison.OrdinalIgnoreCase))?.Selector;
            }

            if (Definition.Verbs.TryGetValue(verbName, out var defSteps)) {
                return defSteps.FirstOrDefault(s => string.Equals(s.SlotGroup, slotGroup, StringComparison.OrdinalIgnoreCase))?.Selector;
            }

            return null;
        }

        private string ResolveFeatTargetSource(ProgressionSlotKey? featSlot = null) {
            if (context is ICharacterSession session && featSlot != null) {
                return session.ResolveFeatTargetSource(featSlot);
            }
            if (context?.Character != null && context?.Catalog != null) {
                var adept = context.Character.classLevels.FirstOrDefault(c => {
                    return context.Catalog.TryGetClass(c, out var classDef) &&
                        classDef.Subsystems != null &&
                        classDef.Subsystems.ContainsKey(Id);
                });
                if (!string.IsNullOrEmpty(adept)) return adept;
            }
            return "Feats";
        }

        public void GrantSlot(string slotGroup, string element, string source, ProgressionSlotKey? grantSlot = null) {
            if (string.IsNullOrEmpty(slotGroup) || string.IsNullOrEmpty(element) || string.IsNullOrEmpty(source)) return;
            var group = GetSlotGroup(slotGroup);
            if (group == null) return;
            if (GetElement(element) == null) return;

            if (IsSourcePartitionedGroup(slotGroup)) {
                int totalCap = GetSlotCapacity(slotGroup, source);
                int totalGrantedForSource = group.RawSlots.Count(s =>
                    s != null &&
                    string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase) &&
                    s.IsFeatBound);

                bool isNew = !group.RawSlots.Any(s =>
                    s != null &&
                    grantSlot != null && s.GrantSlot != null && s.GrantSlot.Equals(grantSlot) &&
                    string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase));

                if (isNew) {
                    totalGrantedForSource++;
                }

                int baseClassCapacity = Math.Max(0, totalCap - totalGrantedForSource);

                var sourceIndices = EnsureSourceSlots(slotGroup, source, baseClassCapacity);
                SubsystemSlot? existingSlot = null;
                int existingSourceIdx = -1;
                for (int idx = 0; idx < sourceIndices.Count; idx++) {
                    var s = group[sourceIndices[idx]];
                    if (grantSlot != null && s.GrantSlot != null && s.GrantSlot.Equals(grantSlot)) {
                        existingSlot = s;
                        existingSourceIdx = idx;
                        break;
                    }
                }

                if (existingSlot != null) {
                    existingSlot.Element = element;
                    if (existingSourceIdx < baseClassCapacity) {
                        string defState = GetDefaultState(slotGroup);
                        group[sourceIndices[existingSourceIdx]] = new SubsystemSlot("", defState, source);
                        var updatedIndices = EnsureSourceSlots(slotGroup, source, Math.Max(baseClassCapacity + 1, sourceIndices.Count));
                        int targetFlat = -1;
                        for (int idx = baseClassCapacity; idx < updatedIndices.Count; idx++) {
                            var candidate = group[updatedIndices[idx]];
                            if (string.IsNullOrEmpty(candidate.Element)) {
                                targetFlat = updatedIndices[idx];
                                break;
                            }
                        }
                        if (targetFlat == -1) {
                            var more = EnsureSourceSlots(slotGroup, source, updatedIndices.Count + 1);
                            targetFlat = more.Last();
                        }
                        group[targetFlat] = existingSlot;
                    }
                } else {
                    var updatedIndices = EnsureSourceSlots(slotGroup, source, Math.Max(baseClassCapacity + 1, sourceIndices.Count));
                    int targetFlat = -1;
                    for (int idx = baseClassCapacity; idx < updatedIndices.Count; idx++) {
                        var candidate = group[updatedIndices[idx]];
                        if (string.IsNullOrEmpty(candidate.Element) && !candidate.IsFeatBound) {
                            targetFlat = updatedIndices[idx];
                            break;
                        }
                    }
                    if (targetFlat == -1) {
                        var more = EnsureSourceSlots(slotGroup, source, updatedIndices.Count + 1);
                        targetFlat = more.Last();
                    }
                    group[targetFlat] = new SubsystemSlot(element, GetDefaultState(slotGroup), source, grantSlot);
                }
            } else {
                SubsystemSlot? existingSlot = null;
                for (int idx = 0; idx < group.RawSlots.Count; idx++) {
                    var s = group.RawSlots[idx];
                    if (s != null && grantSlot != null && s.GrantSlot != null && s.GrantSlot.Equals(grantSlot)) {
                        existingSlot = s;
                        break;
                    }
                }
                if (existingSlot != null) {
                    existingSlot.Element = element;
                } else {
                    int targetIdx = -1;
                    for (int idx = 0; idx < group.RawSlots.Count; idx++) {
                        var s = group.RawSlots[idx];
                        if (s == null || (string.IsNullOrEmpty(s.Element) && !s.IsFeatBound)) {
                            targetIdx = idx;
                            break;
                        }
                    }
                    if (targetIdx == -1) {
                        targetIdx = group.RawSlots.Count;
                    }
                    group[targetIdx] = new SubsystemSlot(element, GetDefaultState(slotGroup), source, grantSlot);
                }
            }

            SyncState();
        }

        public void PruneStaleGrantedSlots(IEnumerable<(string SlotGroup, string Source, ProgressionSlotKey GrantSlot)> activeGrants) {
            bool hasAnyGrantSlots = slotGroups.Values.Any(g => g.RawSlots.Any(s => s != null && s.GrantSlot != null));
            if (!hasAnyGrantSlots) return;

            var activeSet = new HashSet<(string SlotGroup, string Source, ProgressionSlotKey GrantSlot)>(
                activeGrants.Select(g => (g.SlotGroup.ToLowerInvariant(), g.Source.ToLowerInvariant(), g.GrantSlot))
            );

            bool anyRemoved = false;
            foreach (var kvp in slotGroups) {
                var groupKey = kvp.Key;
                var group = kvp.Value;
                var kept = new List<SubsystemSlot>();
                bool removedAny = false;
                for (int i = 0; i < group.RawSlots.Count; i++) {
                    var s = group.RawSlots[i];
                    if (s == null) continue;
                    if (s.GrantSlot != null) {
                        var key = (groupKey.ToLowerInvariant(), (s.Source ?? "").ToLowerInvariant(), s.GrantSlot);
                        if (!activeSet.Contains(key)) {
                            activeSlotOrder.Remove(s);
                            removedAny = true;
                            anyRemoved = true;
                            continue;
                        }
                    }
                    if (!string.IsNullOrEmpty(s.Element) || !string.IsNullOrEmpty(s.Source)) {
                        kept.Add(s);
                    }
                }
                if (removedAny) {
                    group.ClearAll();
                    for (int i = 0; i < kept.Count; i++) {
                        group[i] = kept[i];
                    }
                }
            }
            if (anyRemoved) {
                SyncState();
            }
        }

        public void ContributeEffects(EffectPool pool) {
            if (pool == null) return;

            var activeSources = GetActiveSources(pool);

            if ((activeSources.Count > 0 || IsActive) && Definition.ElementStatistics != null && Definition.Elements != null) {
                var baseEffect = new Effect($"{Definition.Id} Element Statistics Base");
                bool hasBaseModifiers = false;
                foreach (var elem in Definition.Elements.Values) {
                    if (string.IsNullOrEmpty(elem.Name)) continue;
                    foreach (var kvp in Definition.ElementStatistics) {
                        string statProp = kvp.Key;
                        int baseVal = elem.GetProperty<int>(statProp);
                        string statName = elem.GetStatisticName(statProp);
                        var stat = new Statistic(statName);
                        if (kvp.Value != null) {
                            foreach (var tag in kvp.Value) {
                                stat.AddTag(tag);
                            }
                        }
                        pool.AddStat(stat);
                        baseEffect.AddModifier(statName, new Modifier(baseVal, ModifierTypes.BASE));
                        hasBaseModifiers = true;
                    }
                }
                if (hasBaseModifiers) {
                    pool.AddEffect(baseEffect);
                }
            }

            if (Definition.SlotGroups != null) {
                foreach (var groupDef in Definition.SlotGroups.Values) {
                    if (groupDef.MaxLevel != null && !string.IsNullOrEmpty(groupDef.MaxLevel.Stat)) {
                        var levelsToRegister = groupDef.MaxLevel.Stat.Contains("{level}") && groupDef.Levels.Count > 0
                            ? groupDef.Levels.Select(l => (int?)l)
                            : new int?[] { null };
                        if (groupDef.MaxLevel.Stat.Contains("{source}")) {
                            foreach (var src in activeSources) {
                                string normSrc = src.Trim().ToLowerInvariant();
                                foreach (var lvl in levelsToRegister) {
                                    string statName = ExpandTokens(groupDef.MaxLevel.Stat, normSrc, lvl);
                                    pool.AddStat(new Statistic(statName));
                                    pool.AddEffect(new Effect($"{statName} Base")
                                        .AddModifier(statName, new Modifier(groupDef.MaxLevel.Base, ModifierTypes.BASE)));
                                }
                                foreach (var effect in groupDef.GetEffectsForSource(normSrc)) {
                                    pool.AddEffect(effect);
                                }
                            }
                        } else {
                            foreach (var lvl in levelsToRegister) {
                                string statName = ExpandTokens(groupDef.MaxLevel.Stat, null, lvl);
                                pool.AddStat(new Statistic(statName));
                                pool.AddEffect(new Effect($"{statName} Base")
                                    .AddModifier(statName, new Modifier(groupDef.MaxLevel.Base, ModifierTypes.BASE)));
                            }
                            if (groupDef.Effects != null) {
                                foreach (var effect in groupDef.Effects) {
                                    pool.AddEffect(effect);
                                }
                            }
                        }
                    } else if (groupDef.Effects != null) {
                        foreach (var effect in groupDef.Effects) {
                            pool.AddEffect(effect);
                        }
                    }
                }
            }

            if (Definition.Projections != null) {
                foreach (var rule in Definition.Projections) {
                    if (string.IsNullOrEmpty(rule.SlotGroup)) continue;
                    var group = GetSlotGroup(rule.SlotGroup);
                    if (group == null) continue;

                    for (int i = 0; i < group.RawSlots.Count; i++) {
                        var slot = group.RawSlots[i];
                        if (string.IsNullOrEmpty(slot.Element)) continue;
                        if (!string.Equals(slot.State, rule.State, StringComparison.OrdinalIgnoreCase)) continue;

                        var elem = GetElement(slot.Element);
                        if (elem == null) continue;

                        foreach (var effectKey in rule.Effects) {
                            var effects = Definition.GetElementEffects(elem, effectKey);
                            if (effects != null) {
                                foreach (var eff in effects) {
                                    pool.AddEffect(eff);
                                }
                            }
                        }
                    }
                }
            }

            if (context?.Timeline != null) {
                foreach (var action in context.Timeline.ActiveActions) {
                    if (action == null) continue;
                    if (!string.IsNullOrEmpty(action.Subsystem) && !string.Equals(action.Subsystem, Id, StringComparison.OrdinalIgnoreCase)) {
                        continue;
                    }
                    string elemName = !string.IsNullOrEmpty(action.Element) ? action.Element : action.Name;
                    if (string.IsNullOrEmpty(elemName)) continue;
                    var elem = GetElement(elemName);
                    if (elem != null) {
                        foreach (var eff in elem.GetEffects("benefits")) {
                            pool.AddEffect(eff);
                        }
                    }
                }
            }
        }

        private bool MatchesFilter(SubsystemElement elem, string filter) {
            if (string.IsNullOrEmpty(filter)) return true;
            if (elem == null) return false;
            if (string.Equals(Id, filter, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Name, filter, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            return elem.MatchesFilter(filter, Definition);
        }

        private int? GetMaxAllowedElementLevel(string? targetSource = null, string? slotGroup = null, int? slotLevel = null) {
            if (!Definition.LevelGating.IsEnabled) return null;
            if (!string.IsNullOrEmpty(slotGroup) &&
                Definition.SlotGroups.TryGetValue(slotGroup!, out var targetGroup) &&
                targetGroup.MaxLevel != null &&
                !string.IsNullOrEmpty(targetGroup.MaxLevel.Stat)) {
                return ResolveMaxLevel(targetGroup, targetSource, slotLevel);
            }
            var gatedSlotGroups = Definition.SlotGroups.Values
                .Where(g => g.MaxLevel != null && !string.IsNullOrEmpty(g.MaxLevel.Stat))
                .ToList();
            if (gatedSlotGroups.Count == 0) return null;

            return gatedSlotGroups.Select(g => ResolveMaxLevel(g, targetSource, slotLevel)).Max();
        }

        public int CountSamePropertyKnown(string? propertyName, string? propertyValue, string? excludeElementName = null, ProgressionSlotKey? excludeSlot = null) {
            var distinctKnown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in slotGroups.Values.SelectMany(g => g.Slots)) {
                if (string.IsNullOrEmpty(s.Element)) continue;
                if (excludeSlot != null && s.GrantSlot != null && s.GrantSlot.Equals(excludeSlot)) {
                    continue;
                }
                if (!string.IsNullOrEmpty(excludeElementName) && string.Equals(s.Element, excludeElementName, StringComparison.OrdinalIgnoreCase)) continue;

                var elem = GetElement(s.Element);
                if (elem == null) continue;

                if (string.IsNullOrEmpty(propertyName)) {
                    distinctKnown.Add(elem.Name);
                } else {
                    string? val = elem.GetProperty<string>(propertyName);
                    if (string.Equals(val, propertyValue, StringComparison.OrdinalIgnoreCase)) {
                        distinctKnown.Add(elem.Name);
                    }
                }
            }

            return distinctKnown.Count;
        }

        private static bool IsExcludedSlot(
            SubsystemSlot slot,
            string groupKey,
            ref int grantMatchIndex,
            ProgressionSlotKey? excludeSlot,
            string? excludeSlotGroup,
            int? excludeSlotIndex) {
            if (excludeSlot == null || slot.GrantSlot == null || !slot.GrantSlot.Equals(excludeSlot)) {
                return false;
            }
            if (excludeSlotIndex.HasValue) {
                bool isTargetGroup = string.IsNullOrEmpty(excludeSlotGroup) || string.Equals(groupKey, excludeSlotGroup, StringComparison.OrdinalIgnoreCase);
                bool isExactSlot = isTargetGroup && grantMatchIndex == excludeSlotIndex.Value;
                grantMatchIndex++;
                return isExactSlot;
            }
            return excludeSlot.Kind != SlotKind.Class;
        }

        private int CountBuildableSamePropertyKnown(
            string? propertyName,
            string? propertyValue,
            string? excludeElementName = null,
            ProgressionSlotKey? excludeSlot = null,
            string? excludeSlotGroup = null,
            int? excludeSlotIndex = null) {
            var candidates = new List<(SubsystemElement Elem, int PrereqCount)>();
            foreach (var kvp in slotGroups) {
                string groupKey = kvp.Key;
                int grantMatchIndex = 0;
                foreach (var s in kvp.Value.Slots) {
                    if (IsExcludedSlot(s, groupKey, ref grantMatchIndex, excludeSlot, excludeSlotGroup, excludeSlotIndex)) {
                        continue;
                    }
                    if (string.IsNullOrEmpty(s.Element)) continue;
                    if (!string.IsNullOrEmpty(excludeElementName) && string.Equals(s.Element, excludeElementName, StringComparison.OrdinalIgnoreCase)) {
                        continue;
                    }

                    var elem = GetElement(s.Element);
                    if (elem == null) continue;

                    if (!string.IsNullOrEmpty(propertyName)) {
                        string? val = elem.GetProperty<string>(propertyName);
                        if (!string.Equals(val, propertyValue, StringComparison.OrdinalIgnoreCase)) {
                            continue;
                        }
                    }

                    int grantPrereq = s.MinimumPrerequisiteCount > 0
                        ? s.MinimumPrerequisiteCount
                        : (s.GrantSlot != null && s.GrantSlot.Kind != SlotKind.Class
                            ? context.GetGrantMinimumPrerequisite(s.GrantSlot)
                            : 0);
                    int elemPrereq = Math.Max(grantPrereq, elem.GetProperty<int>("prerequisiteCount", 0));
                    candidates.Add((elem, elemPrereq));
                }
            }

            var resolvedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool added;
            do {
                added = false;
                foreach (var (elem, prereqCount) in candidates) {
                    if (resolvedNames.Contains(elem.Name)) continue;
                    if (resolvedNames.Count >= prereqCount) {
                        resolvedNames.Add(elem.Name);
                        added = true;
                    }
                }
            } while (added);

            return resolvedNames.Count;
        }

        public IReadOnlyList<ValidationWarning> ValidateChoice(ChoiceDescriptor? descriptor, string choiceValue, string? targetSource = null, ProgressionSlotKey? excludeSlot = null, int? excludeSlotIndex = null, int? slotLevel = null) {
            if (string.IsNullOrWhiteSpace(choiceValue)) return Array.Empty<ValidationWarning>();
            if (descriptor != null) {
                if (!string.Equals(descriptor.Domain, "SubsystemElements", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(descriptor.Domain, Id, StringComparison.OrdinalIgnoreCase)) {
                    return Array.Empty<ValidationWarning>();
                }
                if (!string.IsNullOrEmpty(descriptor.Filter)) {
                    bool hasFilterMatches = Definition.Elements.Values.Any(e => MatchesFilter(e, descriptor.Filter));
                    if (!hasFilterMatches) {
                        return Array.Empty<ValidationWarning>();
                    }
                } else {
                    if (GetElement(choiceValue) == null) {
                        return Array.Empty<ValidationWarning>();
                    }
                }
            }
            string? filter = descriptor?.Filter;
            var chosenElem = GetElement(choiceValue);
            if (chosenElem == null || !MatchesFilter(chosenElem, filter)) {
                string typeLabel = (!string.IsNullOrEmpty(filter) &&
                                    !string.Equals(filter, Id, StringComparison.OrdinalIgnoreCase) &&
                                    !string.Equals(filter, Name, StringComparison.OrdinalIgnoreCase))
                    ? filter
                    : "element";
                return new List<ValidationWarning> {
                    new ValidationWarning($"'{choiceValue}' is not a valid {typeLabel} in subsystem '{Name}'.", ValidationCategory.Invalid)
                };
            }

            string? effectiveSource = targetSource;
            if (string.IsNullOrWhiteSpace(effectiveSource) && excludeSlot != null) {
                effectiveSource = ResolveFeatTargetSource(excludeSlot);
            }
            if (!string.IsNullOrEmpty(effectiveSource) && (string.Equals(effectiveSource, Id, StringComparison.OrdinalIgnoreCase) || string.Equals(effectiveSource, Name, StringComparison.OrdinalIgnoreCase))) {
                effectiveSource = GetActiveSources().FirstOrDefault();
            }

            int? effectiveSlotLevel = slotLevel;
            if (!effectiveSlotLevel.HasValue && !string.IsNullOrEmpty(descriptor?.SlotGroup) && excludeSlotIndex.HasValue) {
                effectiveSlotLevel = GetSlot(descriptor!.SlotGroup!, excludeSlotIndex.Value, effectiveSource)?.Level;
            }

            var warnings = new List<ValidationWarning>();
            int? maxAllowed = GetMaxAllowedElementLevel(effectiveSource, descriptor?.SlotGroup, effectiveSlotLevel);
            if (Definition.LevelGating.IsEnabled && (maxAllowed.HasValue || effectiveSlotLevel.HasValue)) {
                int elemLevel = chosenElem.GetStatistic(Definition.LevelGating.ElementStatistic, context).Value;
                if (maxAllowed.HasValue && elemLevel > maxAllowed.Value) {
                    string srcSuffix = !string.IsNullOrWhiteSpace(effectiveSource) ? $" for {effectiveSource}" : "";
                    string maxLabel = !string.IsNullOrEmpty(Definition.LevelGating.MaxLevelLabel)
                        ? Definition.LevelGating.MaxLevelLabel
                        : "maximum";
                    warnings.Add(new ValidationWarning($"Level {elemLevel} exceeds {maxLabel} {maxAllowed.Value}{srcSuffix}.", ValidationCategory.LevelGate));
                }
                if (effectiveSlotLevel.HasValue && elemLevel > effectiveSlotLevel.Value) {
                    warnings.Add(new ValidationWarning($"Level {elemLevel} exceeds slot level {effectiveSlotLevel.Value}.", ValidationCategory.LevelGate));
                }
            }

            int prereqCount = chosenElem.GetProperty<int>("prerequisiteCount", 0);
            prereqCount = Math.Max(descriptor?.MinimumPrerequisiteCount ?? 0, prereqCount);
            if (prereqCount > 0) {
                string? prereqProp = Definition.PrerequisiteProperty;
                string? propVal = !string.IsNullOrEmpty(prereqProp) ? chosenElem.GetProperty<string>(prereqProp) : null;
                if (string.IsNullOrEmpty(prereqProp) || !string.IsNullOrEmpty(propVal)) {
                    int known = CountBuildableSamePropertyKnown(prereqProp, propVal, excludeElementName: chosenElem.Name, excludeSlot: excludeSlot, excludeSlotGroup: descriptor?.SlotGroup, excludeSlotIndex: excludeSlotIndex);
                    if (known < prereqCount) {
                        string targetDesc = FormatPrerequisiteDescription(prereqCount, propVal);
                        warnings.Add(new ValidationWarning($"Requires {prereqCount} {targetDesc}, but only {known} known.", ValidationCategory.Prerequisite));
                    }
                }
            }

            foreach (var kvp in slotGroups) {
                if (Definition.SlotGroups.TryGetValue(kvp.Key, out var slotGroupDef) && slotGroupDef.AllowDuplicates) {
                    continue;
                }
                foreach (var s in kvp.Value.RawSlots) {
                    if (s == null || !string.Equals(s.Element, chosenElem.Name, StringComparison.OrdinalIgnoreCase)) {
                        continue;
                    }
                    if (excludeSlot != null && s.GrantSlot != null && excludeSlot.Equals(s.GrantSlot)) {
                        continue;
                    }
                    string unit = Definition.PrerequisiteUnit ?? "element";
                    string titleUnit = char.ToUpperInvariant(unit[0]) + unit.Substring(1);
                    string verb = Definition.AcquisitionVerb ?? "learned";
                    if (!string.IsNullOrEmpty(s.Source) &&
                        !string.IsNullOrEmpty(effectiveSource) &&
                        !string.Equals(s.Source, effectiveSource, StringComparison.OrdinalIgnoreCase)) {
                        warnings.Add(new ValidationWarning($"{titleUnit} '{chosenElem.Name}' is already {verb} under source '{s.Source}'.", ValidationCategory.SourceConflict));
                    } else if (!s.IsGrantedByEquippedItem) {
                        warnings.Add(new ValidationWarning($"{titleUnit} '{chosenElem.Name}' is already {verb} at an earlier level.", ValidationCategory.SourceConflict));
                    }
                }
            }

            if (!string.IsNullOrEmpty(descriptor?.SlotGroup) &&
                Definition.SlotGroups.TryGetValue(descriptor!.SlotGroup!, out var groupDef) &&
                !string.IsNullOrEmpty(groupDef.CapacityStat)) {
                int maxCapacity = ResolveCapacity(groupDef, effectiveSource, effectiveSlotLevel);
                var group = GetSlotGroup(descriptor.SlotGroup!);
                int currentAssignedCount = 0;
                if (group != null) {
                    currentAssignedCount = group.Slots.Count(s =>
                        !string.IsNullOrEmpty(s.Element) &&
                        (string.IsNullOrEmpty(effectiveSource) || string.Equals(s.Source, effectiveSource, StringComparison.OrdinalIgnoreCase)) &&
                        (!effectiveSlotLevel.HasValue || s.Level == effectiveSlotLevel.Value) &&
                        (excludeSlot == null || s.GrantSlot == null || !s.GrantSlot.Equals(excludeSlot)));
                }
                if (currentAssignedCount >= maxCapacity) {
                    string forSource = !string.IsNullOrEmpty(effectiveSource) ? $" for {effectiveSource}" : "";
                    warnings.Add(new ValidationWarning($"Selection exceeds {groupDef.Name} capacity ({maxCapacity}){forSource}.", ValidationCategory.Capacity));
                }
            }

            return warnings;
        }

        private string FormatPrerequisiteDescription(int count, string? propertyValue) {
            string elemUnit = Definition.PrerequisiteUnit ?? "element";
            string plural = count == 1 ? elemUnit : $"{elemUnit}s";
            return !string.IsNullOrEmpty(propertyValue) ? $"{propertyValue} {plural}" : plural;
        }

        public List<string> Validate() {
            var warnings = new List<string>();
            var seenElements = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var kvp in slotGroups) {
                string groupKey = kvp.Key;
                var group = kvp.Value;
                Definition.SlotGroups.TryGetValue(groupKey, out var groupDef);

                for (int i = 0; i < group.Slots.Count; i++) {
                    var slot = group.Slots[i];
                    if (string.IsNullOrEmpty(slot.Element)) continue;

                    if (!(groupDef?.AllowDuplicates ?? false) && !seenElements.Add(slot.Element)) {
                        warnings.Add($"Duplicate element '{slot.Element}' in slot group '{groupKey}'.");
                    }

                    var elem = GetElement(slot.Element);
                    if (elem == null) {
                        warnings.Add($"Unknown element '{slot.Element}' in slot group '{groupKey}'.");
                        continue;
                    }

                    if (groupDef != null && !string.IsNullOrEmpty(groupDef.Filter)) {
                        if (!MatchesFilter(elem, groupDef.Filter)) {
                            warnings.Add($"Element '{elem.Name}' does not match filter '{groupDef.Filter}' for slot group '{groupKey}'.");
                        }
                    }

                    if (Definition.LevelGating.IsEnabled && (groupDef?.MaxLevel != null || slot.Level.HasValue)) {
                        int elemLevel = elem.GetStatistic(Definition.LevelGating.ElementStatistic, context).Value;
                        if (groupDef?.MaxLevel != null) {
                            int maxLevel = ResolveMaxLevel(groupDef, slot.Source, slot.Level);
                            if (elemLevel > maxLevel) {
                                warnings.Add($"{elem.Name} (level {elemLevel}) exceeds maximum level {maxLevel} for {slot.Source ?? groupKey}.");
                            }
                        }
                        if (slot.Level.HasValue && elemLevel > slot.Level.Value) {
                            warnings.Add($"{elem.Name} (level {elemLevel}) exceeds slot level {slot.Level.Value} for {slot.Source ?? groupKey}.");
                        }
                    }

                    int prereqCount = elem.GetProperty<int>("prerequisiteCount", 0);
                    if (prereqCount > 0) {
                        string? prereqProp = Definition.PrerequisiteProperty;
                        string? propVal = !string.IsNullOrEmpty(prereqProp) ? elem.GetProperty<string>(prereqProp) : null;
                        if (string.IsNullOrEmpty(prereqProp) || !string.IsNullOrEmpty(propVal)) {
                            int totalKnown = CountBuildableSamePropertyKnown(prereqProp, propVal, excludeElementName: elem.Name);
                            if (totalKnown < prereqCount) {
                                string targetDesc = FormatPrerequisiteDescription(prereqCount, propVal);
                                warnings.Add($"{elem.Name} requires {prereqCount} {targetDesc}, but only {totalKnown} known.");
                            }
                        }
                    }
                }

                if (groupDef != null && groupDef.StateCapacities.Count > 0) {
                    foreach (var cap in groupDef.StateCapacities) {
                        if (!cap.Stat.Contains("{source}")) {
                            var matchingSlots = group.Slots
                                .Where(s => !string.IsNullOrEmpty(s.Element) && cap.States.Any(st => string.Equals(st, s.State, StringComparison.OrdinalIgnoreCase)))
                                .ToList();
                            int totalCount = matchingSlots.Count;
                            int max = ResolveStatOrParam(cap.Stat, 0);
                            if (totalCount > max) {
                                var distinctSources = matchingSlots
                                    .Where(s => !string.IsNullOrEmpty(s.Source))
                                    .Select(s => s.Source!)
                                    .Distinct(StringComparer.OrdinalIgnoreCase)
                                    .ToList();
                                string displaySrc = distinctSources.Count == 1 ? distinctSources[0] : "Character";
                                string warningMsg = $"{displaySrc} has {totalCount} {cap.Label} {groupDef.Name}, exceeding maximum of {max}.";
                                if (!warnings.Contains(warningMsg)) {
                                    warnings.Add(warningMsg);
                                }
                            }
                        } else {
                            var slotsBySource = group.Slots
                                .Where(s => !string.IsNullOrEmpty(s.Element))
                                .GroupBy(s => s.Source ?? string.Empty, StringComparer.OrdinalIgnoreCase);

                            foreach (var srcGroup in slotsBySource) {
                                string src = srcGroup.Key;
                                int count = srcGroup.Count(s => cap.States.Any(st => string.Equals(st, s.State, StringComparison.OrdinalIgnoreCase)));
                                string statName = cap.Stat.Replace("{source}", src.Trim().ToLowerInvariant());
                                int max = ResolveStatOrParam(statName, 0);
                                if (count > max) {
                                    string displaySrc = !string.IsNullOrEmpty(src) ? src : groupDef.Name;
                                    warnings.Add($"{displaySrc} has {count} {cap.Label} {groupDef.Name}, exceeding maximum of {max}.");
                                }
                            }
                        }
                    }
                }
            }

            return warnings;
        }
    }
}
