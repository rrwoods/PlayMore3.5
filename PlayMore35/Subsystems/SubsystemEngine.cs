using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PlayMore35.CharacterChoices;
using PlayMore35.Effects;
using PlayMore35.Global;
using PlayMore35.Rules;
using static PlayMore35.Effects.Constants;

namespace PlayMore35.Subsystems {
    public partial class SubsystemEngine {
        public SubsystemDefinition Definition { get; }
        public string Id => Definition.Id;
        public string Name => Definition.Name;
        public Random Rng { get; private set; }

        public SubsystemEngine(SubsystemDefinition definition, Random? rng = null) {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Rng = rng ?? new Random();
        }

        public SubsystemEngine(SubsystemDefinition definition)
            : this(definition, new Random()) { }

        public void SetRandom(Random rng) {
            Rng = rng ?? new Random();
        }

        public bool IsActive(SubsystemState? state, SubsystemEnvironment env = default) {
            if (Definition.SlotGroups.Keys.Any(k => GetSlotCapacity(k, null, null, env) > 0)) return true;
            if (state != null && state.Slots.Values.Any(list => list != null && list.Any(s => s != null && !string.IsNullOrEmpty(s.Element)))) return true;
            if (Definition.Pools.Any(kvp => GetPoolCapacity(kvp.Key, null, null, env) > 0 || kvp.Value.Levels.Any(l => GetPoolCapacity(kvp.Key, null, l, env) > 0))) return true;
            if (state != null && state.Pools.Keys.Any(k => k.IndexOf('|') >= 0)) return true;
            if (GetActiveSources(env).Count > 0) return true;
            return false;
        }

        public List<string> GetActiveSources(SubsystemEnvironment env = default) {
            var sources = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddSource(string? src) {
                if (string.IsNullOrWhiteSpace(src)) return;
                string trimmed = src!.Trim();
                if (seen.Add(trimmed)) {
                    sources.Add(trimmed);
                }
            }

            if (env.Catalog != null) {
                var candidateClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (env.Character != null) {
                    foreach (var c in env.Character.classLevels) candidateClasses.Add(c);
                }
                if (env.Effects != null) {
                    foreach (var cls in env.Catalog.Classes.Values) {
                        if (env.Effects.GetStatValue($"{cls.Name} level", env.EquippedItems, 0) > 0) {
                            candidateClasses.Add(cls.Name);
                        }
                    }
                }

                foreach (var clsName in candidateClasses) {
                    if (env.Catalog.TryGetClass(clsName, out var cls)) {
                        int classLevel = 0;
                        if (env.Character != null) {
                            classLevel = env.Character.classLevels.Count(c => string.Equals(c, cls.Name, StringComparison.OrdinalIgnoreCase));
                        }
                        if (classLevel == 0 && env.Effects != null) {
                            classLevel = (int)env.Effects.GetStatValue($"{cls.Name} level", env.EquippedItems, 0);
                        }
                        if (cls.IsSubsystemUnlocked(Id, classLevel)) {
                            AddSource(cls.Name);
                        }
                    }
                }

                if (env.Character != null) {
                    foreach (var fa in env.Character.feats) {
                        ProgressionSlotKey featSlot = fa.Slot;
                        string featName = fa.Feat;
                        if (!string.IsNullOrWhiteSpace(featName) && env.Catalog.TryGetFeat(featName, out var feat) && feat.Subsystems != null && feat.Subsystems.Contains(Id)) {
                            string src = ResolveFeatTargetSource(featSlot, env);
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

        private int ResolveCapacity(SlotGroupDefinition? def, string? source, int? level, SubsystemEnvironment env) {
            if (def == null) return 0;
            if (!level.HasValue && def.Levels.Count > 0 && !string.IsNullOrEmpty(def.CapacityStat) && def.CapacityStat!.Contains("{level}")) {
                return def.Levels.Sum(lvl => ResolveCapacity(def, source, lvl, env));
            }
            if (!string.IsNullOrEmpty(def.CapacityStat)) {
                string statTemplate = ExpandTokens(def.CapacityStat!, null, level);
                if (statTemplate.Contains("{source}")) {
                    if (!string.IsNullOrEmpty(source)) {
                        string statName = ExpandTokens(statTemplate, source, null);
                        return ResolveStatOrParam(statName, def.FixedCapacity, env);
                    }
                    var sources = GetActiveSources(env);
                    if (sources.Count > 0) {
                        return sources.Sum(s => ResolveStatOrParam(ExpandTokens(statTemplate, s, null), 0, env));
                    }
                    if (env.Effects != null) {
                        int prefixIdx = statTemplate.IndexOf("{source}", StringComparison.OrdinalIgnoreCase);
                        if (prefixIdx > 0) {
                            string prefix = statTemplate.Substring(0, prefixIdx);
                            return env.Effects.stats.Keys
                                .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                                .Sum(k => ResolveStatOrParam(k, 0, env));
                        }
                    }
                    return def.FixedCapacity;
                }
                return ResolveStatOrParam(statTemplate, def.FixedCapacity, env);
            }
            return def.FixedCapacity;
        }

        private int ResolveMaxLevel(SlotGroupDefinition? def, string? source, int? level, SubsystemEnvironment env) {
            if (def?.MaxLevel == null || string.IsNullOrEmpty(def.MaxLevel.Stat)) {
                return def?.MaxLevel != null ? def.MaxLevel.Base : int.MaxValue;
            }
            if (!level.HasValue && def.Levels.Count > 0 && def.MaxLevel.Stat.Contains("{level}")) {
                return def.Levels.Max(lvl => ResolveMaxLevel(def, source, lvl, env));
            }

            if (def.MaxLevel.Stat.Contains("{source}")) {
                if (!string.IsNullOrEmpty(source)) {
                    string statName = ExpandTokens(def.MaxLevel.Stat, source, level);
                    return EvaluateMaxLevelStat(def, statName, source!, env);
                }
                var sources = GetActiveSources(env);
                if (sources.Count == 0) return def.MaxLevel.Base;
                return sources.Max(s => ResolveMaxLevel(def, s, level, env));
            }

            return EvaluateMaxLevelStat(def, ExpandTokens(def.MaxLevel.Stat, null, level), null, env);
        }

        private int EvaluateMaxLevelStat(SlotGroupDefinition def, string statName, string? source, SubsystemEnvironment env) {
            if (env.Effects == null || env.Effects.stats.ContainsKey(statName)) {
                return ResolveStatOrParam(statName, def.MaxLevel!.Base, env);
            }

            var allEffects = new List<Effect>();
            foreach (var g in Definition.SlotGroups.Values) {
                allEffects.AddRange(g.GetEffectsForSource(source));
            }
            if (env.Catalog != null) {
                foreach (var featDef in env.Catalog.Feats.Values) {
                    if (featDef.Subsystems != null && featDef.Subsystems.Contains(Id)) {
                        foreach (var passiveEffect in featDef.GetEffects("passive")) {
                            if (passiveEffect != null) {
                                allEffects.Add(passiveEffect.ApplyChoices(new[] { source ?? "Feats" }));
                            }
                        }
                    }
                }
            }

            if (allEffects.Count > 0) {
                return env.Effects.EvaluateTransientStat(statName, def.MaxLevel!.Base, allEffects, env.EquippedItems);
            }

            return ResolveStatOrParam(statName, def.MaxLevel!.Base, env);
        }

        public int GetMaxLevel(string groupName, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (string.IsNullOrEmpty(groupName) || !Definition.SlotGroups.TryGetValue(groupName, out var def)) return int.MaxValue;
            return ResolveMaxLevel(def, source, level, env);
        }

        private int ResolveStatOrParam(string? name, int defaultValue, SubsystemEnvironment env) {
            if (string.IsNullOrEmpty(name)) return defaultValue;
            if (env.Effects != null && env.Effects.stats.ContainsKey(name)) {
                return env.GetStatValue(name, defaultValue);
            }
            if (env.Effects != null && env.Effects.controllableParameters.TryGetValue(name, out var p)) {
                return p.Value;
            }
            if (env.Character != null && env.Character.paramValues.TryGetValue(name, out var pv)) {
                return pv;
            }
            return env.GetStatValue(name, defaultValue);
        }

        public SubsystemElement? GetElement(string elementName, Rules.IRulesCatalog? catalog = null) {
            if (string.IsNullOrEmpty(elementName)) return null;
            if (Definition.Elements.TryGetValue(elementName, out var elem)) {
                return elem;
            }
            if (catalog != null && catalog.TryGetSubsystem(Id, out var subDef) && subDef.Elements.TryGetValue(elementName, out var catalogElem)) {
                return catalogElem;
            }
            return null;
        }

        private List<SubsystemSlot>? EnsureRawSlotList(SubsystemState state, string groupName) {
            if (state == null || string.IsNullOrEmpty(groupName) || !Definition.SlotGroups.ContainsKey(groupName)) {
                return null;
            }
            if (!state.Slots.TryGetValue(groupName, out var list) || list == null) {
                list = new List<SubsystemSlot>();
                state.Slots[groupName] = list;
            }
            return list;
        }

        private static void SetSlotAt(List<SubsystemSlot> list, int index, SubsystemSlot slot) {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), $"Slot index {index} must be non-negative.");
            while (list.Count <= index) {
                list.Add(new SubsystemSlot("", "", ""));
            }
            list[index] = slot;
        }

        private static SubsystemSlot GetOrPadSlotAt(List<SubsystemSlot> list, int index) {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), $"Slot index {index} must be non-negative.");
            while (list.Count <= index) {
                list.Add(new SubsystemSlot("", "", ""));
            }
            return list[index];
        }

        private IReadOnlyList<SubsystemSlot> GetPaddedSlots(SubsystemState state, string groupName, SubsystemEnvironment env) {
            var raw = EnsureRawSlotList(state, groupName);
            if (raw == null) return Array.Empty<SubsystemSlot>();
            int cap = GetSlotCapacity(groupName, null, null, env);
            int count = Math.Max(cap, raw.Count);
            if (raw.Count >= count) {
                return raw;
            }
            var result = new List<SubsystemSlot>(count);
            result.AddRange(raw);
            while (result.Count < count) {
                result.Add(new SubsystemSlot("", "", ""));
            }
            return result;
        }

        public void TrimSlotsToCapacity(SubsystemState state, SubsystemEnvironment env = default) {
            if (state == null) return;
            foreach (var groupKey in Definition.SlotGroups.Keys) {
                var raw = EnsureRawSlotList(state, groupKey);
                if (raw == null) continue;

                var sourceCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                int unpartitionedCount = 0;
                int totalCap = GetSlotCapacity(groupKey, null, null, env);
                var slotsToKeep = new List<SubsystemSlot>();

                foreach (var slot in raw) {
                    if (slot.IsFeatBound) {
                        slotsToKeep.Add(slot);
                    } else if (!string.IsNullOrEmpty(slot.Source)) {
                        int cap = GetSlotCapacity(groupKey, slot.Source, null, env);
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

                raw.Clear();
                raw.AddRange(slotsToKeep);
            }
        }

        private string GetDefaultState(string groupName) {
            if (!string.IsNullOrEmpty(groupName) && Definition.SlotGroups.TryGetValue(groupName, out var def) && !string.IsNullOrEmpty(def.DefaultState)) {
                return def.DefaultState;
            }
            return "available";
        }

        private List<int> EnsureSourceSlots(SubsystemState state, string groupName, string? source, int minCount = 0, int? level = null, SubsystemEnvironment env = default) {
            var raw = EnsureRawSlotList(state, groupName);
            if (raw == null) return new List<int>();
            if (string.IsNullOrEmpty(source) && !level.HasValue) return new List<int>();

            var indices = new List<int>();
            for (int i = 0; i < raw.Count; i++) {
                var s = raw[i];
                bool sourceMatches = string.IsNullOrEmpty(source)
                    ? string.IsNullOrEmpty(s.Source)
                    : string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase);
                bool levelMatches = !level.HasValue || s.Level == level.Value;
                if (sourceMatches && levelMatches) {
                    indices.Add(i);
                }
            }

            int targetCount = Math.Max(minCount, GetSlotCapacity(groupName, source, level, env));
            string defaultState = GetDefaultState(groupName);
            string slotSource = source ?? "";

            while (indices.Count < targetCount) {
                int flatIdx = -1;
                for (int i = 0; i < raw.Count; i++) {
                    if (string.IsNullOrEmpty(raw[i].Element) && string.IsNullOrEmpty(raw[i].Source) && !raw[i].Level.HasValue) {
                        flatIdx = i;
                        break;
                    }
                }
                if (flatIdx == -1) {
                    flatIdx = raw.Count;
                }
                SetSlotAt(raw, flatIdx, new SubsystemSlot("", defaultState, slotSource, level: level));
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

        private int ResolveFlatSlotIndex(SubsystemState state, string groupName, int index, string? source, bool createIfMissing, int? level = null, SubsystemEnvironment env = default) {
            if (index < 0) return -1;
            var raw = EnsureRawSlotList(state, groupName);
            if (raw == null) return -1;
            bool sourcePartitioned = !string.IsNullOrEmpty(source) && IsSourcePartitionedGroup(groupName);
            bool levelPartitioned = level.HasValue && IsLevelPartitionedGroup(groupName);
            if (!sourcePartitioned && !levelPartitioned) {
                return index;
            }
            string? effectiveSource = sourcePartitioned ? source : null;
            int? effectiveLevel = levelPartitioned ? level : null;
            var indices = EnsureSourceSlots(state, groupName, effectiveSource, createIfMissing ? index + 1 : 0, effectiveLevel, env);
            if (index < indices.Count) {
                return indices[index];
            }
            var padded = GetPaddedSlots(state, groupName, env);
            if (indices.Count == 0 && !levelPartitioned && index < padded.Count) {
                var s = padded[index];
                if (string.IsNullOrEmpty(s.Source)) {
                    return index;
                }
            }
            return -1;
        }

        public void SetSlotState(SubsystemState state, string groupName, int index, string slotState, string? source = null, SubsystemEnvironment env = default) {
            var slot = GetSlot(state, groupName, index, source, null, env);
            if (slot != null) {
                string priorState = slot.State;
                slot.State = slotState ?? "";
                if (string.Equals(slot.State, "empty", StringComparison.OrdinalIgnoreCase)) {
                    ResetElementParameters(slot.Element, env);
                    slot.Element = "";
                } else if (!string.Equals(priorState, slot.State, StringComparison.OrdinalIgnoreCase)) {
                    ResetDeactivatedParameters(slot.Element, groupName, priorState, slot.State, env);
                }
            }
        }

        public IReadOnlyList<SubsystemSlot> GetSlots(SubsystemState state, string groupName, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrEmpty(groupName) || !Definition.SlotGroups.TryGetValue(groupName, out var def)) {
                return Array.Empty<SubsystemSlot>();
            }
            var raw = EnsureRawSlotList(state, groupName)!;
            if (level.HasValue) {
                var indices = EnsureSourceSlots(state, groupName, source, 0, level, env);
                return indices.Select(i => raw[i]).ToList();
            }
            if (!string.IsNullOrEmpty(source)) {
                if (def.Levels.Count > 0) {
                    var allIndices = new List<int>();
                    foreach (var lvl in def.Levels) {
                        allIndices.AddRange(EnsureSourceSlots(state, groupName, source, 0, lvl, env));
                    }
                    return allIndices.Select(i => raw[i]).ToList();
                }
                var indices = EnsureSourceSlots(state, groupName, source, 0, null, env);
                return indices.Select(i => raw[i]).ToList();
            }
            if (!string.IsNullOrEmpty(def.CapacityStat) && def.CapacityStat.Contains("{source}")) {
                foreach (var src in GetActiveSources(env)) {
                    if (def.Levels.Count > 0) {
                        foreach (var lvl in def.Levels) {
                            EnsureSourceSlots(state, groupName, src, 0, lvl, env);
                        }
                    } else {
                        EnsureSourceSlots(state, groupName, src, 0, null, env);
                    }
                }
            } else if (def.Levels.Count > 0) {
                foreach (var lvl in def.Levels) {
                    EnsureSourceSlots(state, groupName, null, 0, lvl, env);
                }
            }
            return GetPaddedSlots(state, groupName, env);
        }

        public SubsystemSlot? GetSlot(SubsystemState state, string groupName, int index, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (state == null || index < 0 || !Definition.SlotGroups.ContainsKey(groupName)) return null;
            int flatIndex = ResolveFlatSlotIndex(state, groupName, index, source, createIfMissing: false, level: level, env: env);
            var padded = GetPaddedSlots(state, groupName, env);
            if (flatIndex < 0 || flatIndex >= padded.Count) return null;
            var raw = EnsureRawSlotList(state, groupName)!;
            return GetOrPadSlotAt(raw, flatIndex);
        }

        public int GetSlotCapacity(string groupName, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (string.IsNullOrEmpty(groupName) || !Definition.SlotGroups.TryGetValue(groupName, out var def)) return 0;
            return Math.Max(0, ResolveCapacity(def, source, level, env));
        }

        public string? GetSlotElement(SubsystemState state, string groupName, int index, string? source = null, SubsystemEnvironment env = default) {
            var slot = GetSlot(state, groupName, index, source, null, env);
            return string.IsNullOrEmpty(slot?.Element) ? null : slot!.Element;
        }

        public string GetSlotState(SubsystemState state, string groupName, int index, string? source = null, SubsystemEnvironment env = default) {
            var slot = GetSlot(state, groupName, index, source, null, env);
            return string.IsNullOrEmpty(slot?.State) ? "empty" : slot!.State;
        }

        private static void ResetParameterKeys(IEnumerable<string> paramKeys, SubsystemEnvironment env) {
            foreach (var paramKey in paramKeys) {
                if (env.Character != null) {
                    env.Character.paramValues[paramKey] = 0;
                }
                if (env.Effects?.controllableParameters != null &&
                    env.Effects.controllableParameters.TryGetValue(paramKey, out var param)) {
                    param.Value = 0;
                }
            }
        }

        public void ResetElementParameters(string elementName, SubsystemEnvironment env = default) {
            if (string.IsNullOrEmpty(elementName)) return;
            var elem = GetElement(elementName, env.Catalog);
            if (elem == null) return;
            ResetParameterKeys(Definition.GetElementParameterNames(elem), env);
        }

        public void ResetCategoryParameters(string elementName, string category, SubsystemEnvironment env = default) {
            if (string.IsNullOrEmpty(elementName) || string.IsNullOrEmpty(category)) return;
            var elem = GetElement(elementName, env.Catalog);
            if (elem == null) return;
            ResetParameterKeys(Definition.GetCategoryParameterNames(elem, category), env);
        }

        private void ResetDeactivatedParameters(string elementName, string slotGroup, string priorState, string newState, SubsystemEnvironment env = default) {
            if (string.IsNullOrEmpty(elementName)) return;
            var priorCategories = Definition.GetProjectedCategories(slotGroup, priorState);
            var newCategories = Definition.GetProjectedCategories(slotGroup, newState);
            foreach (var cat in priorCategories) {
                if (!newCategories.Contains(cat)) {
                    ResetCategoryParameters(elementName, cat, env);
                }
            }
        }

        public void AssignSlot(
            SubsystemState state,
            string groupName,
            int index,
            string element,
            string? stateName = null,
            string? source = null,
            ProgressionSlotKey? grantSlot = null,
            int? level = null,
            int minimumPrerequisiteCount = 0,
            SubsystemEnvironment env = default) {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var raw = EnsureRawSlotList(state, groupName);
            if (raw == null) throw new ArgumentException($"Slot group '{groupName}' not found in subsystem '{Id}'.");
            string targetState = !string.IsNullOrEmpty(stateName) ? stateName! : GetDefaultState(groupName);

            int flatIndex = ResolveFlatSlotIndex(state, groupName, index, source, createIfMissing: true, level: level, env: env);
            var existing = (flatIndex >= 0 && flatIndex < raw.Count) ? raw[flatIndex] : null;
            if (existing != null && existing.IsFeatBound && grantSlot == null) {
                throw new InvalidOperationException($"Cannot overwrite feat-bound slot at index {index} (bound to feat '{existing.GrantSlot}').");
            }
            var newSlot = new SubsystemSlot(element, targetState, source ?? existing?.Source, grantSlot, level ?? existing?.Level, minimumPrerequisiteCount);
            CommitSlotAssignment(state, raw, flatIndex, existing, newSlot, env);
        }

        public void ClearSlot(SubsystemState state, string groupName, int index, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (state == null || index < 0) return;
            var raw = EnsureRawSlotList(state, groupName);
            if (raw == null) return;
            int flatIndex = ResolveFlatSlotIndex(state, groupName, index, source, createIfMissing: false, level: level, env: env);
            if (flatIndex >= 0 && flatIndex < raw.Count) {
                var existing = raw[flatIndex];
                if (existing != null) {
                    if (existing.IsFeatBound) {
                        throw new InvalidOperationException($"Cannot clear feat-bound slot at index {index} (bound to feat '{existing.GrantSlot}').");
                    }
                    if (!string.IsNullOrEmpty(existing.Element)) {
                        ResetElementParameters(existing.Element, env);
                    }
                    state.ActiveSlotOrder.Remove(existing);
                    if ((!string.IsNullOrEmpty(existing.Source) && IsSourcePartitionedGroup(groupName)) ||
                        (existing.Level.HasValue && IsLevelPartitionedGroup(groupName))) {
                        raw[flatIndex] = new SubsystemSlot("", GetDefaultState(groupName), existing.Source, level: existing.Level);
                        return;
                    }
                }
                raw[flatIndex] = new SubsystemSlot("", "", "");
            }
        }

        public void SetProgressionSlot(SubsystemState state, string groupName, string source, ProgressionSlotKey grantKey, int ordinal, string element, SubsystemEnvironment env = default) {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (grantKey == null) throw new ArgumentNullException(nameof(grantKey));
            if (ordinal < 0) throw new ArgumentOutOfRangeException(nameof(ordinal));
            var raw = EnsureRawSlotList(state, groupName);
            if (raw == null) throw new ArgumentException($"Slot group '{groupName}' not found in subsystem '{Id}'.");

            string defaultState = GetDefaultState(groupName);
            var matchingIndices = FindProgressionSlotIndices(raw, source, grantKey);

            while (matchingIndices.Count <= ordinal) {
                int targetIdx = -1;
                for (int i = 0; i < raw.Count; i++) {
                    var s = raw[i];
                    if (s != null && string.IsNullOrEmpty(s.Element) && s.GrantSlot == null &&
                        (string.IsNullOrEmpty(s.Source) || string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase))) {
                        targetIdx = i;
                        break;
                    }
                }
                if (targetIdx == -1) {
                    targetIdx = raw.Count;
                }
                SetSlotAt(raw, targetIdx, new SubsystemSlot("", defaultState, source, grantKey));
                matchingIndices.Add(targetIdx);
            }

            int flatIndex = matchingIndices[ordinal];
            var existing = raw[flatIndex];
            string targetState = !string.IsNullOrEmpty(existing?.State) ? existing!.State : defaultState;
            var newSlot = new SubsystemSlot(element, targetState, source, grantKey);
            CommitSlotAssignment(state, raw, flatIndex, existing, newSlot, env);
        }

        private void CommitSlotAssignment(
            SubsystemState state,
            List<SubsystemSlot> raw,
            int flatIndex,
            SubsystemSlot? existing,
            SubsystemSlot newSlot,
            SubsystemEnvironment env) {
            if (existing != null && !string.IsNullOrEmpty(existing.Element)) {
                ResetElementParameters(existing.Element, env);
                state.ActiveSlotOrder.Remove(existing);
            }
            ResetElementParameters(newSlot.Element, env);
            SetSlotAt(raw, flatIndex, newSlot);
            if (string.Equals(newSlot.State, "active", StringComparison.OrdinalIgnoreCase)) {
                state.ActiveSlotOrder.Add(newSlot);
            }
        }

        public void ClearProgressionSlot(SubsystemState state, string groupName, string source, ProgressionSlotKey grantKey, int ordinal, SubsystemEnvironment env = default) {
            if (state == null || grantKey == null || ordinal < 0) return;
            var raw = EnsureRawSlotList(state, groupName);
            if (raw == null) return;

            var matchingIndices = FindProgressionSlotIndices(raw, source, grantKey);

            if (ordinal < matchingIndices.Count) {
                int flatIndex = matchingIndices[ordinal];
                var existing = raw[flatIndex];
                if (existing != null && !string.IsNullOrEmpty(existing.Element)) {
                    ResetElementParameters(existing.Element, env);
                }
                if (existing != null) {
                    state.ActiveSlotOrder.Remove(existing);
                }
                raw[flatIndex] = new SubsystemSlot("", GetDefaultState(groupName), source, grantKey);
            }
        }

        public bool ClearLaterProgressionSlots(SubsystemState state, string elementName, int afterLevel, Func<ProgressionSlotKey, int> getSlotLevel, SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrWhiteSpace(elementName) || getSlotLevel == null) return false;
            bool changed = false;

            for (int i = state.Swaps.Count - 1; i >= 0; i--) {
                var swap = state.Swaps[i];
                int swapLevel = getSlotLevel(ProgressionSlotKey.Class(swap.Source, swap.ClassLevel));
                if (swapLevel > afterLevel && string.Equals(swap.NewElement, elementName, StringComparison.OrdinalIgnoreCase)) {
                    RevertSwapCore(state, swap, env);
                    state.Swaps.RemoveAt(i);
                    changed = true;
                }
            }

            foreach (var kvp in state.Slots) {
                string groupName = kvp.Key;
                var raw = kvp.Value;
                if (raw == null) continue;
                string defaultState = GetDefaultState(groupName);
                for (int i = 0; i < raw.Count; i++) {
                    var s = raw[i];
                    if (s == null || s.GrantSlot == null) continue;
                    if (!string.Equals(s.Element, elementName, StringComparison.OrdinalIgnoreCase)) continue;
                    if (getSlotLevel(s.GrantSlot) <= afterLevel) continue;

                    ResetElementParameters(s.Element, env);
                    state.ActiveSlotOrder.Remove(s);
                    raw[i] = new SubsystemSlot("", defaultState, s.Source, s.GrantSlot);
                    changed = true;
                }
            }

            return changed;
        }

        public void SetProgressionSwap(SubsystemState state, string groupName, string source, int classLevel, string oldElement, string newElement, SubsystemEnvironment env = default) {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (string.IsNullOrWhiteSpace(oldElement) || string.IsNullOrWhiteSpace(newElement)) {
                ClearProgressionSwap(state, groupName, source, classLevel, env);
                return;
            }

            var raw = EnsureRawSlotList(state, groupName);
            if (raw == null) throw new ArgumentException($"Slot group '{groupName}' not found in subsystem '{Id}'.");

            var existingSwap = FindSwap(state, groupName, source, classLevel);
            if (existingSwap != null) {
                RevertSwapCore(state, existingSwap, env);
                state.Swaps.Remove(existingSwap);
            }

            int targetIndex = FindPriorClassSlotIndex(raw, source, classLevel, oldElement);
            if (targetIndex < 0) {
                throw new InvalidOperationException($"Cannot swap out '{oldElement}': no prior class-granted slot found for '{source}' before class level {classLevel}.");
            }

            var targetSlot = raw[targetIndex];
            ResetElementParameters(targetSlot.Element, env);
            state.ActiveSlotOrder.Remove(targetSlot);
            ResetElementParameters(newElement, env);
            raw[targetIndex] = new SubsystemSlot(newElement, GetDefaultState(groupName), targetSlot.Source, targetSlot.GrantSlot);
            state.Swaps.Add(new SubsystemSwap(groupName, source, classLevel, oldElement, newElement));
        }

        public void ClearProgressionSwap(SubsystemState state, string groupName, string source, int classLevel, SubsystemEnvironment env = default) {
            if (state == null) return;
            var existingSwap = FindSwap(state, groupName, source, classLevel);
            if (existingSwap == null) return;

            RevertSwapCore(state, existingSwap, env);
            state.Swaps.Remove(existingSwap);
        }

        public void PruneOrphanedSwaps(SubsystemState state, IReadOnlyDictionary<string, int> classLevelCounts, SubsystemEnvironment env = default) {
            if (state == null || state.Swaps.Count == 0) return;

            var orphaned = new List<SubsystemSwap>();
            for (int i = state.Swaps.Count - 1; i >= 0; i--) {
                var swap = state.Swaps[i];
                int currentLevel = classLevelCounts.TryGetValue(swap.Source, out int lvl) ? lvl : 0;
                if (swap.ClassLevel > currentLevel) {
                    orphaned.Add(swap);
                }
            }

            if (orphaned.Count == 0) return;

            foreach (var swap in orphaned.OrderByDescending(s => s.ClassLevel)) {
                RevertSwapCore(state, swap, env);
                state.Swaps.Remove(swap);
            }
        }

        private static SubsystemSwap? FindSwap(SubsystemState state, string groupName, string source, int classLevel) {
            return state.Swaps.FirstOrDefault(s =>
                string.Equals(s.SlotGroup, groupName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase) &&
                s.ClassLevel == classLevel);
        }

        private void RevertSwapCore(SubsystemState state, SubsystemSwap swap, SubsystemEnvironment env) {
            var raw = EnsureRawSlotList(state, swap.SlotGroup);
            if (raw == null) return;

            int targetIndex = FindPriorClassSlotIndex(raw, swap.Source, swap.ClassLevel, swap.NewElement);
            if (targetIndex < 0) {
                for (int i = 0; i < state.Swaps.Count; i++) {
                    var laterSwap = state.Swaps[i];
                    if (laterSwap.ClassLevel > swap.ClassLevel &&
                        string.Equals(laterSwap.SlotGroup, swap.SlotGroup, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(laterSwap.Source, swap.Source, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(laterSwap.OldElement, swap.NewElement, StringComparison.OrdinalIgnoreCase)) {
                        state.Swaps[i] = new SubsystemSwap(laterSwap.SlotGroup, laterSwap.Source, laterSwap.ClassLevel, swap.OldElement, laterSwap.NewElement);
                        break;
                    }
                }
                return;
            }

            var currentSlot = raw[targetIndex];
            ResetElementParameters(currentSlot.Element, env);
            state.ActiveSlotOrder.Remove(currentSlot);
            ResetElementParameters(swap.OldElement, env);
            raw[targetIndex] = new SubsystemSlot(swap.OldElement, GetDefaultState(swap.SlotGroup), currentSlot.Source, currentSlot.GrantSlot);
        }

        private static List<int> FindProgressionSlotIndices(
            List<SubsystemSlot> raw,
            string source,
            ProgressionSlotKey grantKey) {
            var matchingIndices = new List<int>();
            for (int i = 0; i < raw.Count; i++) {
                var s = raw[i];
                if (s != null && s.GrantSlot != null && s.GrantSlot.Equals(grantKey) &&
                    string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase)) {
                    matchingIndices.Add(i);
                }
            }
            return matchingIndices;
        }

        private static int FindPriorClassSlotIndex(List<SubsystemSlot> raw, string source, int classLevel, string elementName) {
            for (int i = 0; i < raw.Count; i++) {
                var s = raw[i];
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

        public int GetPoolCapacity(string poolId, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (string.IsNullOrEmpty(poolId) || !Definition.Pools.TryGetValue(poolId, out var def)) return 0;
            if (!string.IsNullOrEmpty(def.CapacityStat) && (env.Effects != null || env.Character != null)) {
                string statName = ExpandTokens(def.CapacityStat, source, level);
                return ResolveStatOrParam(statName, def.DefaultCapacity, env);
            }
            return def.DefaultCapacity;
        }

        public int GetPoolValue(SubsystemState state, string poolId, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrEmpty(poolId)) return 0;
            int cap = GetPoolCapacity(poolId, source, level, env);
            string key = FormatPoolKey(poolId, source, level);
            int current = state.Pools.TryGetValue(key, out var val) ? val : cap;
            return Math.Min(current, cap);
        }

        public void SetPoolValue(SubsystemState state, string poolId, int value, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrEmpty(poolId)) return;
            int cap = GetPoolCapacity(poolId, source, level, env);
            string key = FormatPoolKey(poolId, source, level);
            state.Pools[key] = Math.Max(0, Math.Min(value, cap));
        }

        public void ConsumePool(SubsystemState state, string poolId, int amount, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrEmpty(poolId) || amount <= 0) return;
            int current = GetPoolValue(state, poolId, source, level, env);
            SetPoolValue(state, poolId, current - amount, source, level, env);
        }

        public void RechargePool(SubsystemState state, string poolId, int amount, string? source = null, int? level = null, SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrEmpty(poolId) || amount <= 0) return;
            int current = GetPoolValue(state, poolId, source, level, env);
            SetPoolValue(state, poolId, current + amount, source, level, env);
        }

        public TimelineRefreshRequirement DispatchLifecycle(SubsystemState state, string eventName, SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrEmpty(eventName) || !IsActive(state, env)) {
                return TimelineRefreshRequirement.None;
            }

            var sources = GetActiveSources(env);
            if (sources.Count == 0) {
                if (Definition.Lifecycle.TryGetValue(eventName, out var defVerb) && !string.IsNullOrEmpty(defVerb)) {
                    return ExecuteVerb(state, defVerb, (SubsystemTarget?)null, env);
                }
                return TimelineRefreshRequirement.None;
            }

            TimelineRefreshRequirement highest = TimelineRefreshRequirement.None;
            foreach (var source in sources) {
                string? verb = ResolveLifecycleVerb(eventName, source, env.Catalog);
                if (!string.IsNullOrEmpty(verb)) {
                    var req = ExecuteVerb(state, verb!, source: source, env: env);
                    if (req > highest) {
                        highest = req;
                    }
                }
            }
            return highest;
        }

        public SubsystemFeature? GetSourceFeature(string? source, Rules.IRulesCatalog? catalog = null) {
            if (string.IsNullOrEmpty(source) || catalog == null) {
                return null;
            }
            if (catalog.TryGetClass(source!, out var cls) &&
                cls.Subsystems != null &&
                cls.Subsystems.TryGetValue(Id, out var feature)) {
                return feature;
            }
            return null;
        }

        public string? ResolveLifecycleVerb(string eventName, string? source = null, Rules.IRulesCatalog? catalog = null) {
            if (string.IsNullOrEmpty(eventName)) {
                return null;
            }

            var feature = GetSourceFeature(source, catalog);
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

        public string? GetVerbSelector(string verbName, string slotGroup, string? source = null, Rules.IRulesCatalog? catalog = null) {
            if (string.IsNullOrEmpty(verbName) || string.IsNullOrEmpty(slotGroup)) {
                return null;
            }

            var feature = GetSourceFeature(source, catalog);
            if (feature != null && feature.Verbs.TryGetValue(verbName, out var featureSteps)) {
                return featureSteps.FirstOrDefault(s => string.Equals(s.SlotGroup, slotGroup, StringComparison.OrdinalIgnoreCase))?.Selector;
            }

            if (Definition.Verbs.TryGetValue(verbName, out var defSteps)) {
                return defSteps.FirstOrDefault(s => string.Equals(s.SlotGroup, slotGroup, StringComparison.OrdinalIgnoreCase))?.Selector;
            }

            return null;
        }

        private string ResolveFeatTargetSource(ProgressionSlotKey? featSlot, SubsystemEnvironment env) {
            if (env.Session != null && featSlot != null) {
                return env.Session.ResolveFeatTargetSource(featSlot);
            }
            if (env.Character != null && env.Catalog != null) {
                if (featSlot != null) {
                    var assignment = env.Character.feats.FirstOrDefault(fa => fa.Slot.Equals(featSlot));
                    if (assignment != null && !string.IsNullOrWhiteSpace(assignment.Feat)) {
                        var featDef = env.Catalog.GetFeat(assignment.Feat);
                        var classChoice = featDef?.Choices?.FirstOrDefault(c => string.Equals(c.Domain, "CharacterClasses", StringComparison.OrdinalIgnoreCase));
                        if (classChoice != null) {
                            return DynamicState.ResolveClassChoice(env.Character, env.Catalog, featSlot, classChoice);
                        }
                    }
                }
                var adept = env.Character.classLevels.FirstOrDefault(c => {
                    return env.Catalog.TryGetClass(c, out var classDef) &&
                        classDef.Subsystems != null &&
                        classDef.Subsystems.ContainsKey(Id);
                });
                if (!string.IsNullOrEmpty(adept)) return adept;
            }
            return "Feats";
        }

        public void GrantSlot(SubsystemState state, string slotGroup, string element, string source, ProgressionSlotKey? grantSlot = null, int minimumPrerequisiteCount = 0, SubsystemEnvironment env = default) {
            if (state == null || string.IsNullOrEmpty(slotGroup) || string.IsNullOrEmpty(element) || string.IsNullOrEmpty(source)) return;
            var raw = EnsureRawSlotList(state, slotGroup);
            if (raw == null) return;
            if (GetElement(element, env.Catalog) == null) return;

            if (IsSourcePartitionedGroup(slotGroup)) {
                int totalCap = GetSlotCapacity(slotGroup, source, null, env);
                int totalGrantedForSource = raw.Count(s =>
                    s != null &&
                    string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase) &&
                    s.IsFeatBound);

                bool isNew = !raw.Any(s =>
                    s != null &&
                    grantSlot != null && s.GrantSlot != null && s.GrantSlot.Equals(grantSlot) &&
                    string.Equals(s.Source, source, StringComparison.OrdinalIgnoreCase));

                if (isNew) {
                    totalGrantedForSource++;
                }

                int baseClassCapacity = Math.Max(0, totalCap - totalGrantedForSource);

                var sourceIndices = EnsureSourceSlots(state, slotGroup, source, baseClassCapacity, null, env);
                SubsystemSlot? existingSlot = null;
                int existingSourceIdx = -1;
                for (int idx = 0; idx < sourceIndices.Count; idx++) {
                    var s = raw[sourceIndices[idx]];
                    if (grantSlot != null && s.GrantSlot != null && s.GrantSlot.Equals(grantSlot)) {
                        existingSlot = s;
                        existingSourceIdx = idx;
                        break;
                    }
                }

                if (existingSlot != null) {
                    existingSlot.Element = element;
                    existingSlot.MinimumPrerequisiteCount = minimumPrerequisiteCount;
                    if (existingSourceIdx < baseClassCapacity) {
                        string defState = GetDefaultState(slotGroup);
                        raw[sourceIndices[existingSourceIdx]] = new SubsystemSlot("", defState, source);
                        var updatedIndices = EnsureSourceSlots(state, slotGroup, source, Math.Max(baseClassCapacity + 1, sourceIndices.Count), null, env);
                        int targetFlat = -1;
                        for (int idx = baseClassCapacity; idx < updatedIndices.Count; idx++) {
                            var candidate = raw[updatedIndices[idx]];
                            if (string.IsNullOrEmpty(candidate.Element)) {
                                targetFlat = updatedIndices[idx];
                                break;
                            }
                        }
                        if (targetFlat == -1) {
                            var more = EnsureSourceSlots(state, slotGroup, source, updatedIndices.Count + 1, null, env);
                            targetFlat = more.Last();
                        }
                        SetSlotAt(raw, targetFlat, existingSlot);
                    }
                } else {
                    var updatedIndices = EnsureSourceSlots(state, slotGroup, source, Math.Max(baseClassCapacity + 1, sourceIndices.Count), null, env);
                    int targetFlat = -1;
                    for (int idx = baseClassCapacity; idx < updatedIndices.Count; idx++) {
                        var candidate = raw[updatedIndices[idx]];
                        if (string.IsNullOrEmpty(candidate.Element) && !candidate.IsFeatBound) {
                            targetFlat = updatedIndices[idx];
                            break;
                        }
                    }
                    if (targetFlat == -1) {
                        var more = EnsureSourceSlots(state, slotGroup, source, updatedIndices.Count + 1, null, env);
                        targetFlat = more.Last();
                    }
                    SetSlotAt(raw, targetFlat, new SubsystemSlot(element, GetDefaultState(slotGroup), source, grantSlot, minimumPrerequisiteCount: minimumPrerequisiteCount));
                }
            } else {
                SubsystemSlot? existingSlot = null;
                for (int idx = 0; idx < raw.Count; idx++) {
                    var s = raw[idx];
                    if (s != null && grantSlot != null && s.GrantSlot != null && s.GrantSlot.Equals(grantSlot)) {
                        existingSlot = s;
                        break;
                    }
                }
                if (existingSlot != null) {
                    existingSlot.Element = element;
                    existingSlot.MinimumPrerequisiteCount = minimumPrerequisiteCount;
                } else {
                    int targetIdx = -1;
                    for (int idx = 0; idx < raw.Count; idx++) {
                        var s = raw[idx];
                        if (s == null || (string.IsNullOrEmpty(s.Element) && !s.IsFeatBound)) {
                            targetIdx = idx;
                            break;
                        }
                    }
                    if (targetIdx == -1) {
                        targetIdx = raw.Count;
                    }
                    SetSlotAt(raw, targetIdx, new SubsystemSlot(element, GetDefaultState(slotGroup), source, grantSlot, minimumPrerequisiteCount: minimumPrerequisiteCount));
                }
            }
        }

        public void PruneStaleGrantedSlots(SubsystemState state, IEnumerable<(string SlotGroup, string Source, ProgressionSlotKey GrantSlot)> activeGrants) {
            if (state == null) return;
            bool hasAnyGrantSlots = state.Slots.Values.Any(raw => raw != null && raw.Any(s => s != null && s.GrantSlot != null));
            if (!hasAnyGrantSlots) return;

            var activeSet = new HashSet<(string SlotGroup, string Source, ProgressionSlotKey GrantSlot)>(
                activeGrants.Select(g => (g.SlotGroup.ToLowerInvariant(), g.Source.ToLowerInvariant(), g.GrantSlot))
            );

            foreach (var kvp in state.Slots) {
                var groupKey = kvp.Key;
                var raw = kvp.Value;
                if (raw == null) continue;
                var kept = new List<SubsystemSlot>();
                bool removedAny = false;
                for (int i = 0; i < raw.Count; i++) {
                    var s = raw[i];
                    if (s == null) continue;
                    if (s.GrantSlot != null) {
                        var key = (groupKey.ToLowerInvariant(), (s.Source ?? "").ToLowerInvariant(), s.GrantSlot);
                        if (!activeSet.Contains(key)) {
                            state.ActiveSlotOrder.Remove(s);
                            removedAny = true;
                            continue;
                        }
                    }
                    if (!string.IsNullOrEmpty(s.Element) || !string.IsNullOrEmpty(s.Source)) {
                        kept.Add(s);
                    }
                }
                if (removedAny) {
                    raw.Clear();
                    raw.AddRange(kept);
                }
            }
        }

        public void ContributeEffects(SubsystemState? state, EffectPool pool, SubsystemEnvironment env = default, Timeline? timeline = null) {
            if (pool == null) return;

            var activeEnv = new SubsystemEnvironment(pool, env.EquippedItems, env.Character, env.Catalog, env.GrantMinimumPrerequisiteResolver, env.Session, env.ChoiceBindings);
            var activeSources = GetActiveSources(activeEnv);

            if ((activeSources.Count > 0 || IsActive(state, activeEnv)) && Definition.ElementStatistics != null && Definition.Elements != null) {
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
                foreach (var kvp in Definition.SlotGroups) {
                    string groupKey = kvp.Key;
                    var groupDef = kvp.Value;
                    if (!string.IsNullOrEmpty(groupDef.OccupiedStat) || groupDef.StateStats.Count > 0) {
                        List<SubsystemSlot>? rawSlots = null;
                        state?.Slots.TryGetValue(groupKey, out rawSlots);
                        if (!string.IsNullOrEmpty(groupDef.OccupiedStat)) {
                            int occupied = rawSlots == null
                                ? 0
                                : rawSlots.Count(s => !string.IsNullOrEmpty(s.Element) &&
                                    !string.Equals(s.State, groupDef.DefaultState, StringComparison.OrdinalIgnoreCase));
                            pool.AddStat(new Statistic(groupDef.OccupiedStat!));
                            pool.AddEffect(new Effect($"{groupDef.OccupiedStat} Base")
                                .AddModifier(groupDef.OccupiedStat!, new Modifier(occupied, ModifierTypes.BASE)));
                        }
                        foreach (var stateStat in groupDef.StateStats) {
                            int stateCount = rawSlots == null
                                ? 0
                                : rawSlots.Count(s => !string.IsNullOrEmpty(s.Element) &&
                                    string.Equals(s.State, stateStat.Key, StringComparison.OrdinalIgnoreCase));
                            pool.AddStat(new Statistic(stateStat.Value));
                            pool.AddEffect(new Effect($"{stateStat.Value} Base")
                                .AddModifier(stateStat.Value, new Modifier(stateCount, ModifierTypes.BASE)));
                        }
                    }

                    if (groupDef.MaxLevel != null && !string.IsNullOrEmpty(groupDef.MaxLevel.Stat)) {
                        var levelsToRegister = groupDef.MaxLevel.Stat.Contains("{level}") && groupDef.Levels.Count > 0
                            ? groupDef.Levels.Select(l => (int?)l)
                            : new int?[] { null };
                        var sourcesToRegister = groupDef.MaxLevel.Stat.Contains("{source}")
                            ? activeSources.Select(s => (string?)s.Trim().ToLowerInvariant())
                            : new string?[] { null };
                        foreach (var normSrc in sourcesToRegister) {
                            foreach (var lvl in levelsToRegister) {
                                string statName = ExpandTokens(groupDef.MaxLevel.Stat, normSrc, lvl);
                                pool.AddStat(new Statistic(statName));
                                pool.AddEffect(new Effect($"{statName} Base")
                                    .AddModifier(statName, new Modifier(groupDef.MaxLevel.Base, ModifierTypes.BASE)));
                            }
                            var effectsToAdd = normSrc != null ? groupDef.GetEffectsForSource(normSrc) : groupDef.Effects;
                            if (effectsToAdd != null) {
                                foreach (var effect in effectsToAdd) {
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

            if (state != null && Definition.Projections != null) {
                foreach (var rule in Definition.Projections) {
                    if (string.IsNullOrEmpty(rule.SlotGroup)) continue;
                    if (!state.Slots.TryGetValue(rule.SlotGroup, out var raw) || raw == null) continue;

                    for (int i = 0; i < raw.Count; i++) {
                        var slot = raw[i];
                        if (string.IsNullOrEmpty(slot.Element)) continue;
                        if (!string.Equals(slot.State, rule.State, StringComparison.OrdinalIgnoreCase)) continue;

                        var elem = GetElement(slot.Element, env.Catalog);
                        if (elem == null) continue;

                        if (elem.Flags != null) {
                            foreach (var flag in elem.Flags) {
                                pool.AddFlag(flag);
                            }
                        }
                        if (elem.Parameters != null) {
                            foreach (var param in elem.Parameters) {
                                pool.AddParameter(param);
                            }
                        }

                        string? normSource = !string.IsNullOrWhiteSpace(slot.Source)
                            ? slot.Source.Trim().ToLowerInvariant()
                            : null;

                        foreach (var effectKey in rule.Effects) {
                            var effects = Definition.GetElementEffects(elem, effectKey, normSource);
                            if (effects != null) {
                                foreach (var eff in effects) {
                                    pool.AddEffect(eff);
                                }
                            }
                        }
                    }
                }
            }

            if (state != null) {
                ContributeSystemEffects(state, pool, env.Catalog);
            }

            var activeTimeline = timeline ?? env.Character?.Timeline;
            if (activeTimeline != null) {
                foreach (var action in activeTimeline.ActiveActions) {
                    if (action == null) continue;
                    if (!string.IsNullOrEmpty(action.Subsystem) && !string.Equals(action.Subsystem, Id, StringComparison.OrdinalIgnoreCase)) {
                        continue;
                    }
                    string elemName = !string.IsNullOrEmpty(action.Element) ? action.Element : action.Name;
                    if (string.IsNullOrEmpty(elemName)) continue;
                    var elem = GetElement(elemName, env.Catalog);
                    if (elem != null) {
                        foreach (var eff in elem.GetEffects("benefits")) {
                            pool.AddEffect(eff);
                        }
                    }
                }
            }
        }

        private void ContributeSystemEffects(SubsystemState state, EffectPool pool, PlayMore35.Rules.IRulesCatalog? catalog) {
            if (Definition.SystemEffects == null || Definition.SystemEffects.Count == 0) return;

            foreach (var rule in Definition.SystemEffects) {
                if (string.IsNullOrEmpty(rule.SlotGroup)) continue;
                if (!state.Slots.TryGetValue(rule.SlotGroup, out var raw) || raw == null) continue;

                var groups = new Dictionary<string, List<SubsystemElement>>(StringComparer.OrdinalIgnoreCase);
                var groupOrder = new List<string>();

                for (int i = 0; i < raw.Count; i++) {
                    var slot = raw[i];
                    if (string.IsNullOrEmpty(slot.Element)) continue;
                    if (!string.Equals(slot.State, rule.State, StringComparison.OrdinalIgnoreCase)) continue;

                    var elem = GetElement(slot.Element, catalog);
                    if (elem == null || !MatchesSystemEffectFilter(elem, rule.Filter)) continue;

                    string actionType = !string.IsNullOrEmpty(rule.ActionTypeProperty)
                        ? elem.GetProperty<string>(rule.ActionTypeProperty, "").Trim()
                        : "";

                    if (!groups.TryGetValue(actionType, out var list)) {
                        list = new List<SubsystemElement>();
                        groups[actionType] = list;
                        groupOrder.Add(actionType);
                    }
                    list.Add(elem);
                }

                foreach (var groupKey in groupOrder) {
                    var elements = groups[groupKey];
                    if (elements.Count == 0) continue;

                    string elementNames = string.Join(", ", elements.Select(e => e.Name));
                    string effectName = ExpandSystemEffectTemplate(rule.Name, elements.Count, groupKey, elementNames);
                    string effectText = ExpandSystemEffectTemplate(rule.Text, elements.Count, groupKey, elementNames);

                    var effect = new Effect(effectName);
                    effect.Text.Add(new Text {
                        Category = rule.Category,
                        Description = effectText,
                        ActionType = string.IsNullOrWhiteSpace(groupKey) ? null : groupKey
                    });
                    pool.AddEffect(effect);
                }
            }
        }

        private static bool MatchesSystemEffectFilter(SubsystemElement elem, Dictionary<string, List<string>>? filter) {
            if (filter == null || filter.Count == 0) return true;
            foreach (var kvp in filter) {
                if (kvp.Value == null || kvp.Value.Count == 0) continue;
                string actual = elem.GetProperty<string>(kvp.Key, "");
                if (!kvp.Value.Any(v => string.Equals(v, actual, StringComparison.OrdinalIgnoreCase))) {
                    return false;
                }
            }
            return true;
        }

        private static string ExpandSystemEffectTemplate(string template, int count, string actionType, string elements) {
            if (string.IsNullOrEmpty(template)) return "";
            return template
                .Replace("{count}", count.ToString())
                .Replace("{actionType}", actionType ?? "")
                .Replace("{elements}", elements ?? "");
        }

        private bool MatchesFilter(SubsystemElement elem, string? filter) {
            if (string.IsNullOrEmpty(filter)) return true;
            if (elem == null) return false;
            if (string.Equals(Id, filter, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Name, filter, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            return elem.MatchesFilter(filter!, Definition);
        }

        private int? GetMaxAllowedElementLevel(string? targetSource, string? slotGroup, int? slotLevel, SubsystemEnvironment env) {
            if (!Definition.LevelGating.IsEnabled) return null;
            if (!string.IsNullOrEmpty(slotGroup) &&
                Definition.SlotGroups.TryGetValue(slotGroup!, out var targetGroup) &&
                targetGroup.MaxLevel != null &&
                !string.IsNullOrEmpty(targetGroup.MaxLevel.Stat)) {
                return ResolveMaxLevel(targetGroup, targetSource, slotLevel, env);
            }
            var gatedSlotGroups = Definition.SlotGroups.Values
                .Where(g => g.MaxLevel != null && !string.IsNullOrEmpty(g.MaxLevel.Stat))
                .ToList();
            if (gatedSlotGroups.Count == 0) return null;

            return gatedSlotGroups.Select(g => ResolveMaxLevel(g, targetSource, slotLevel, env)).Max();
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
            SubsystemState? state,
            string? propertyName,
            string? propertyValue,
            string? excludeElementName = null,
            ProgressionSlotKey? excludeSlot = null,
            string? excludeSlotGroup = null,
            int? excludeSlotIndex = null,
            SubsystemEnvironment env = default) {
            if (state == null) return 0;
            var candidates = new List<(SubsystemElement Elem, int PrereqCount)>();
            foreach (var groupKey in Definition.SlotGroups.Keys) {
                int grantMatchIndex = 0;
                foreach (var s in GetPaddedSlots(state, groupKey, env)) {
                    if (IsExcludedSlot(s, groupKey, ref grantMatchIndex, excludeSlot, excludeSlotGroup, excludeSlotIndex)) {
                        continue;
                    }
                    if (string.IsNullOrEmpty(s.Element)) continue;
                    if (!string.IsNullOrEmpty(excludeElementName) && string.Equals(s.Element, excludeElementName, StringComparison.OrdinalIgnoreCase)) {
                        continue;
                    }

                    var elem = GetElement(s.Element, env.Catalog);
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
                            ? env.GetGrantMinimumPrerequisite(s.GrantSlot)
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

        public IReadOnlyList<ValidationWarning> ValidateChoice(
            SubsystemState? state,
            ChoiceDescriptor? descriptor,
            string choiceValue,
            string? targetSource = null,
            ProgressionSlotKey? excludeSlot = null,
            int? excludeSlotIndex = null,
            int? slotLevel = null,
            SubsystemEnvironment env = default,
            bool enforceSourceAccess = true) {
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
                    if (GetElement(choiceValue, env.Catalog) == null) {
                        return Array.Empty<ValidationWarning>();
                    }
                }
            }
            string? filter = descriptor?.Filter;
            var chosenElem = GetElement(choiceValue, env.Catalog);
            if (chosenElem == null || !MatchesFilter(chosenElem, filter)) {
                string typeLabel = (!string.IsNullOrEmpty(filter) &&
                                    !string.Equals(filter, Id, StringComparison.OrdinalIgnoreCase) &&
                                    !string.Equals(filter, Name, StringComparison.OrdinalIgnoreCase))
                    ? filter!
                    : "element";
                return new List<ValidationWarning> {
                    new ValidationWarning($"'{choiceValue}' is not a valid {typeLabel} in subsystem '{Name}'.", ValidationCategory.Invalid)
                };
            }

            string? effectiveSource = targetSource;
            if (string.IsNullOrWhiteSpace(effectiveSource) && excludeSlot != null) {
                effectiveSource = ResolveFeatTargetSource(excludeSlot, env);
            }
            if (!string.IsNullOrEmpty(effectiveSource) && (string.Equals(effectiveSource, Id, StringComparison.OrdinalIgnoreCase) || string.Equals(effectiveSource, Name, StringComparison.OrdinalIgnoreCase))) {
                effectiveSource = GetActiveSources(env).FirstOrDefault();
            }

            int? effectiveSlotLevel = slotLevel;
            if (!effectiveSlotLevel.HasValue && state != null && !string.IsNullOrEmpty(descriptor?.SlotGroup) && excludeSlotIndex.HasValue) {
                effectiveSlotLevel = GetSlot(state, descriptor!.SlotGroup!, excludeSlotIndex.Value, effectiveSource, null, env)?.Level;
            }

            var warnings = new List<ValidationWarning>();
            if (enforceSourceAccess &&
                !string.IsNullOrWhiteSpace(effectiveSource) &&
                env.Catalog != null &&
                env.Catalog.TryGetClass(effectiveSource!, out var sourceClass) &&
                sourceClass.Subsystems != null &&
                sourceClass.Subsystems.TryGetValue(Id, out var subFeature)) {
                if (subFeature.AllowedProperties.Count > 0) {
                    foreach (var kvp in subFeature.AllowedProperties) {
                        if (kvp.Value == null || kvp.Value.Count == 0) continue;
                        string? propVal = chosenElem.GetProperty<string>(kvp.Key);
                        if (string.IsNullOrWhiteSpace(propVal) ||
                            !kvp.Value.Contains(propVal!, StringComparer.OrdinalIgnoreCase)) {
                            warnings.Add(new ValidationWarning(
                                $"{effectiveSource} does not have access to {kvp.Key} '{propVal}'.",
                                ValidationCategory.Invalid));
                        }
                    }
                }
                if (subFeature.IncludeFilters.Count > 0 || subFeature.ExcludeFilters.Count > 0) {
                    EvaluatePullFilters(
                        chosenElem,
                        subFeature.IncludeFilters,
                        subFeature.ExcludeFilters,
                        effectiveSource,
                        effectiveSlotLevel,
                        env,
                        effectiveSource!,
                        warnings);
                }
            }

            if (!string.IsNullOrEmpty(descriptor?.SlotGroup) &&
                Definition.SlotGroups.TryGetValue(descriptor!.SlotGroup!, out var slotGroupForFilters) &&
                (slotGroupForFilters.IncludeFilters.Count > 0 || slotGroupForFilters.ExcludeFilters.Count > 0)) {
                string groupLabel = !string.IsNullOrEmpty(slotGroupForFilters.Name)
                    ? slotGroupForFilters.Name
                    : descriptor!.SlotGroup!;
                EvaluatePullFilters(
                    chosenElem,
                    slotGroupForFilters.IncludeFilters,
                    slotGroupForFilters.ExcludeFilters,
                    effectiveSource,
                    effectiveSlotLevel,
                    env,
                    groupLabel,
                    warnings);
            }

            int? maxAllowed = GetMaxAllowedElementLevel(effectiveSource, descriptor?.SlotGroup, effectiveSlotLevel, env);
            if (Definition.LevelGating.IsEnabled && (maxAllowed.HasValue || effectiveSlotLevel.HasValue)) {
                int elemLevel = chosenElem.GetStatistic(Definition.LevelGating.ElementStatistic, env.Effects, env.EquippedItems).Value;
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
                    int known = CountBuildableSamePropertyKnown(state, prereqProp, propVal, excludeElementName: chosenElem.Name, excludeSlot: excludeSlot, excludeSlotGroup: descriptor?.SlotGroup, excludeSlotIndex: excludeSlotIndex, env: env);
                    if (known < prereqCount) {
                        string targetDesc = FormatPrerequisiteDescription(prereqCount, propVal);
                        warnings.Add(new ValidationWarning($"Requires {prereqCount} {targetDesc}, but only {known} known.", ValidationCategory.Prerequisite));
                    }
                }
            }

            if (state != null) {
                foreach (var kvp in state.Slots) {
                    if (Definition.SlotGroups.TryGetValue(kvp.Key, out var slotGroupDef) && slotGroupDef.AllowDuplicates) {
                        continue;
                    }
                    if (kvp.Value == null) continue;
                    foreach (var s in kvp.Value) {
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
            }

            if (!string.IsNullOrEmpty(descriptor?.SlotGroup) &&
                Definition.SlotGroups.TryGetValue(descriptor!.SlotGroup!, out var groupDef) &&
                !string.IsNullOrEmpty(groupDef.CapacityStat)) {
                int maxCapacity = ResolveCapacity(groupDef, effectiveSource, effectiveSlotLevel, env);
                int currentAssignedCount = 0;
                if (state != null) {
                    currentAssignedCount = GetPaddedSlots(state, descriptor.SlotGroup!, env).Count(s =>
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

        private void EvaluatePullFilters(
            SubsystemElement chosenElem,
            IReadOnlyList<SubsystemPullFilter> includeFilters,
            IReadOnlyList<SubsystemPullFilter> excludeFilters,
            string? effectiveSource,
            int? effectiveSlotLevel,
            SubsystemEnvironment env,
            string contextLabel,
            List<ValidationWarning> warnings) {
            var bindings = env.ChoiceBindings;

            for (int i = 0; i < includeFilters.Count; i++) {
                var filter = includeFilters[i];
                string? expression = ExpandPullFilterExpression(filter.Choice, chosenElem, effectiveSlotLevel, env);
                IReadOnlyList<string> allowedValues = ResolvePullFilterValues(bindings, filter.Scope, effectiveSource, expression);
                var elemValues = ExtractElementPropertyValues(chosenElem, filter.Property);

                bool matched = allowedValues.Count > 0 && HasAnyMatch(elemValues, allowedValues, out _);
                if (!matched) {
                    string displayExpr = expression ?? filter.Choice;
                    warnings.Add(new ValidationWarning(
                        $"{contextLabel} does not permit '{chosenElem.Name}' (requires {filter.Property} matching '{displayExpr}').",
                        ValidationCategory.Invalid));
                }
            }

            for (int i = 0; i < excludeFilters.Count; i++) {
                var filter = excludeFilters[i];
                string? expression = ExpandPullFilterExpression(filter.Choice, chosenElem, effectiveSlotLevel, env);
                IReadOnlyList<string> excludedValues = ResolvePullFilterValues(bindings, filter.Scope, effectiveSource, expression);
                if (excludedValues.Count == 0) {
                    continue;
                }

                var elemValues = ExtractElementPropertyValues(chosenElem, filter.Property);
                if (HasAnyMatch(elemValues, excludedValues, out string? matchedValue)) {
                    warnings.Add(new ValidationWarning(
                        $"{contextLabel} excludes {filter.Property} '{matchedValue}'.",
                        ValidationCategory.Invalid));
                }
            }
        }

        private string? ExpandPullFilterExpression(
            string choiceExpression,
            SubsystemElement chosenElem,
            int? effectiveSlotLevel,
            SubsystemEnvironment env) {
            const string levelToken = "{level}";
            int idx = choiceExpression.IndexOf(levelToken, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) {
                return choiceExpression;
            }

            int? level = effectiveSlotLevel;
            if (!level.HasValue && Definition.LevelGating.IsEnabled) {
                level = chosenElem.GetStatistic(Definition.LevelGating.ElementStatistic, env.Effects, env.EquippedItems).Value;
            }
            if (!level.HasValue) {
                return null;
            }

            string levelStr = level.Value.ToString(CultureInfo.InvariantCulture);
            string result = choiceExpression;
            while (idx >= 0) {
                result = result.Substring(0, idx) + levelStr + result.Substring(idx + levelToken.Length);
                idx = result.IndexOf(levelToken, idx + levelStr.Length, StringComparison.OrdinalIgnoreCase);
            }
            return result;
        }

        private static IReadOnlyList<string> ResolvePullFilterValues(
            ChoiceBindingIndex bindings,
            PullFilterScope scope,
            string? effectiveSource,
            string? expression) {
            if (string.IsNullOrWhiteSpace(expression)) {
                return Array.Empty<string>();
            }
            if (scope == PullFilterScope.Source) {
                if (string.IsNullOrWhiteSpace(effectiveSource)) {
                    return Array.Empty<string>();
                }
                return bindings.Resolve(expression!, ChoiceBindingScope.ForSource(effectiveSource!));
            }
            return bindings.Resolve(expression!, ChoiceBindingScope.Character());
        }

        private static List<string> ExtractElementPropertyValues(SubsystemElement elem, string propertyName) {
            var values = new List<string>();
            if (elem.Properties != null && elem.Properties.TryGetValue(propertyName, out var raw) && raw != null) {
                if (raw is string s) {
                    if (!string.IsNullOrWhiteSpace(s)) {
                        values.Add(s);
                    }
                } else if (raw is IPropertyProvider provider) {
                    string? str = provider.ToString();
                    if (!string.IsNullOrWhiteSpace(str)) {
                        values.Add(str!);
                    }
                } else if (raw is IEnumerable enumerable) {
                    foreach (var item in enumerable) {
                        string? itemStr = item?.ToString();
                        if (!string.IsNullOrWhiteSpace(itemStr)) {
                            values.Add(itemStr!);
                        }
                    }
                } else {
                    string? str = raw.ToString();
                    if (!string.IsNullOrWhiteSpace(str)) {
                        values.Add(str!);
                    }
                }
            }

            if (values.Count == 0) {
                if (string.Equals(propertyName, "name", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(elem.Name)) {
                    values.Add(elem.Name);
                } else if (string.Equals(propertyName, "type", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(elem.Type)) {
                    values.Add(elem.Type);
                }
            }
            return values;
        }

        private static bool HasAnyMatch(IReadOnlyList<string> elemValues, IReadOnlyList<string> targetValues, out string? matchedValue) {
            for (int i = 0; i < elemValues.Count; i++) {
                string ev = elemValues[i];
                for (int j = 0; j < targetValues.Count; j++) {
                    if (string.Equals(ev, targetValues[j], StringComparison.OrdinalIgnoreCase)) {
                        matchedValue = ev;
                        return true;
                    }
                }
            }
            matchedValue = null;
            return false;
        }
    }
}
